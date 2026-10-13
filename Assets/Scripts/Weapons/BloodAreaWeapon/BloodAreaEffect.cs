using System.Collections.Generic;
using UnityEngine;

public class BloodAreaEffect : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private bool debugLogging = true;

    private static readonly int BloodAreaLoopState =
        Animator.StringToHash("Base Layer.BloodAreaLoop");

    private readonly List<Collider2D> overlapBuffer = new List<Collider2D>(32);
    private readonly HashSet<EnemyHealth> overlappingEnemies = new HashSet<EnemyHealth>(32);
    private readonly Dictionary<EnemyHealth, float> nextDamageTime =
        new Dictionary<EnemyHealth, float>(32);
    private readonly List<EnemyHealth> enemiesToRemove = new List<EnemyHealth>(16);

    private ContactFilter2D enemyFilter;
    private float damage;
    private float damageInterval;
    private float duration;
    private float radius;
    private float slowPercent;
    private float overlapCheckInterval;
    private float elapsed;
    private float overlapTimer;
    private bool initialized;
    private bool ended;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    public void Initialize(
        Vector2 worldPosition,
        float areaRadius,
        float tickDamage,
        float tickInterval,
        float activeDuration,
        float movementSlowPercent,
        LayerMask enemyLayers,
        float overlapInterval)
    {
        transform.position = worldPosition;
        // Physics uses this value directly as a world-space radius. Transform scale
        // only determines the effect's visual size and never changes hit detection.
        radius = Mathf.Max(0.01f, areaRadius);
        damage = Mathf.Max(0f, tickDamage);
        damageInterval = Mathf.Max(0.01f, tickInterval);
        duration = Mathf.Max(0.01f, activeDuration);
        slowPercent = Mathf.Clamp(movementSlowPercent, 0f, 0.8f);
        overlapCheckInterval = Mathf.Max(0.02f, overlapInterval);
        transform.localScale = Vector3.one * radius * 2f;

        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayers);
        enemyFilter.useLayerMask = true;
        enemyFilter.useTriggers = true;

        elapsed = 0f;
        overlapTimer = 0f;
        initialized = true;
        ended = false;

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (debugLogging)
        {
            string spriteName = spriteRenderer == null || spriteRenderer.sprite == null
                ? "missing"
                : spriteRenderer.sprite.name;
            string controllerName = animator == null || animator.runtimeAnimatorController == null
                ? "missing"
                : animator.runtimeAnimatorController.name;

            Debug.Log(
                $"[BloodAreaEffect] Initialized at {transform.position}; " +
                $"radius={radius:0.##} world units, duration={duration:0.##}, " +
                $"damage={damage:0.##} every {damageInterval:0.##}s, " +
                $"enemyMask={enemyLayers.value}, active={gameObject.activeInHierarchy}, " +
                $"SpriteRenderer={(spriteRenderer != null && spriteRenderer.enabled ? "enabled" : "missing/disabled")}, " +
                $"sprite='{spriteName}', Animator Controller='{controllerName}'.",
                this);
        }

        if (enemyLayers.value == 0)
            Debug.LogWarning("BloodAreaEffect received an empty Enemy LayerMask; overlap detection will find no enemies.", this);

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("BloodAreaEffect cannot play BloodAreaLoop because its Animator or Controller is missing.", this);
        }
        else if (!animator.HasState(0, BloodAreaLoopState))
        {
            Debug.LogWarning("BloodAreaEffect Animator Controller does not contain the BloodAreaLoop state.", this);
        }
        else
        {
            animator.Play(BloodAreaLoopState, 0, 0f);
        }
    }

    private void Update()
    {
        if (!initialized || ended)
            return;

        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            LogDebug($"Duration expired after {elapsed:0.##}s; cleaning up effect and slow modifiers.");
            EndImmediately();
            return;
        }

        overlapTimer -= Time.deltaTime;
        if (overlapTimer <= 0f)
        {
            overlapTimer = overlapCheckInterval;
            UpdateOverlapsAndDamage();
        }
    }

    private void UpdateOverlapsAndDamage()
    {
        overlapBuffer.Clear();
        Physics2D.OverlapCircle(
            transform.position,
            radius,
            enemyFilter,
            overlapBuffer);
        overlappingEnemies.Clear();

        float now = Time.time;
        for (int i = 0; i < overlapBuffer.Count; i++)
        {
            Collider2D collider = overlapBuffer[i];
            if (collider == null)
                continue;

            EnemyHealth enemy = collider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(enemy) || !overlappingEnemies.Add(enemy))
                continue;

            if (!nextDamageTime.TryGetValue(enemy, out float nextTick))
            {
                ApplySlow(enemy);
                LogDebug($"Detected enemy '{enemy.name}' inside radius {radius:0.##} at {enemy.transform.position}.");
                ApplyDamage(enemy);
                nextDamageTime.Add(enemy, now + damageInterval);
            }
            else if (now >= nextTick)
            {
                ApplyDamage(enemy);
                nextDamageTime[enemy] = now + damageInterval;
            }
        }

        enemiesToRemove.Clear();
        foreach (KeyValuePair<EnemyHealth, float> entry in nextDamageTime)
        {
            if (entry.Key == null || !overlappingEnemies.Contains(entry.Key))
                enemiesToRemove.Add(entry.Key);
        }

        for (int i = 0; i < enemiesToRemove.Count; i++)
        {
            EnemyHealth enemy = enemiesToRemove[i];
            RemoveSlow(enemy);
            nextDamageTime.Remove(enemy);
        }
    }

    private static bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null && enemy.isActiveAndEnabled && enemy.CurrentHealth > 0f;
    }

    private void ApplySlow(EnemyHealth enemy)
    {
        if (slowPercent <= 0f || enemy == null)
            return;

        Enemy movement = enemy.GetComponent<Enemy>();
        if (movement == null)
            movement = enemy.GetComponentInParent<Enemy>();

        if (movement != null)
            movement.AddMovementSlow(this, slowPercent);
    }

    private void RemoveSlow(EnemyHealth enemy)
    {
        if (enemy == null)
            return;

        Enemy movement = enemy.GetComponent<Enemy>();
        if (movement == null)
            movement = enemy.GetComponentInParent<Enemy>();

        if (movement != null)
            movement.RemoveMovementSlow(this);
    }

    private void ApplyDamage(EnemyHealth enemy)
    {
        if (enemy == null)
            return;

        LogDebug($"Applying {damage:0.##} damage to '{enemy.name}' (health before hit: {enemy.CurrentHealth:0.##}).");
        enemy.TakeDamage(damage);
    }

    private void LogDebug(string message)
    {
        if (debugLogging)
            Debug.Log($"[BloodAreaEffect] {message}", this);
    }

    public void EndImmediately()
    {
        if (ended)
            return;

        ended = true;
        ClearTrackedEnemies();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void ClearTrackedEnemies()
    {
        foreach (KeyValuePair<EnemyHealth, float> entry in nextDamageTime)
            RemoveSlow(entry.Key);

        nextDamageTime.Clear();
        overlappingEnemies.Clear();
        enemiesToRemove.Clear();
    }

    private void OnDisable()
    {
        ended = true;
        ClearTrackedEnemies();
    }
}
