using System.Collections.Generic;
using UnityEngine;

// The pixel animation is a Unity port of the supplied Pixelfx Implosion code.
public class ImplosionEffect : MonoBehaviour
{
    private readonly List<Collider2D> overlapResults = new List<Collider2D>(32);
    private readonly HashSet<EnemyHealth> pulledEnemies = new HashSet<EnemyHealth>();
    private readonly HashSet<EnemyHealth> currentPullTargets = new HashSet<EnemyHealth>();
    private readonly HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();
    private readonly List<EnemyHealth> enemiesToRelease = new List<EnemyHealth>(16);

    private ImplosionWeapon owner;
    private ImplosionPixelRenderer pixelRenderer;
    private ContactFilter2D enemyFilter;
    private float radius;
    private float damage;
    private float pullStrength;
    private float suctionDuration;
    private float stillDuration;
    private float burstDuration;
    private float elapsed;
    private bool initialized;
    private bool burstStarted;
    private bool ended;

    private float ImpactTime => suctionDuration + stillDuration;

    private void Awake()
    {
        pixelRenderer = new ImplosionPixelRenderer(transform);
    }

    public void Initialize(
        ImplosionWeapon weapon,
        float effectRadius,
        float impactDamage,
        float inwardPullStrength,
        float pullDuration,
        float pauseBeforeBurst,
        float outwardBurstDuration,
        LayerMask enemyLayers)
    {
        owner = weapon;
        radius = Mathf.Max(0.1f, effectRadius);
        damage = Mathf.Max(0f, impactDamage);
        pullStrength = Mathf.Max(0f, inwardPullStrength);
        suctionDuration = Mathf.Max(0.1f, pullDuration);
        stillDuration = Mathf.Max(0.05f, pauseBeforeBurst);
        burstDuration = Mathf.Max(0.05f, outwardBurstDuration);

        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayers);
        enemyFilter.useLayerMask = true;
        enemyFilter.useTriggers = true;

        elapsed = 0f;
        initialized = true;
        burstStarted = false;
        ended = false;
        pixelRenderer.Initialize(radius, suctionDuration, stillDuration, burstDuration);
    }

    private void Update()
    {
        if (!initialized || ended)
            return;

        if (owner != null && !owner.IsOwnerAlive)
        {
            EndImmediately();
            return;
        }

        float deltaTime = Time.deltaTime;
        elapsed += deltaTime;
        pixelRenderer.Advance(deltaTime);

        if (!burstStarted && elapsed >= ImpactTime)
        {
            burstStarted = true;
            ApplyImpactDamage();
        }

        pixelRenderer.Render();

        // The source effect is 1.65s long; its visible release pulse lasts 0.5s.
        if (elapsed >= Mathf.Max(1.65f, ImpactTime + burstDuration))
            EndImmediately();
    }

    private void FixedUpdate()
    {
        if (!initialized || ended || elapsed >= suctionDuration || pullStrength <= 0f)
        {
            ReleaseAllPulls();
            return;
        }

        overlapResults.Clear();
        currentPullTargets.Clear();
        Physics2D.OverlapCircle(transform.position, radius, enemyFilter, overlapResults);

        Vector2 center = transform.position;
        for (int i = 0; i < overlapResults.Count; i++)
        {
            Collider2D collider = overlapResults[i];
            if (collider == null)
                continue;

            EnemyHealth enemy = collider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(enemy))
                continue;

            Enemy enemyController = enemy.GetComponent<Enemy>();
            if (enemyController == null)
                continue;

            currentPullTargets.Add(enemy);
            pulledEnemies.Add(enemy);

            Vector2 offset = center - (Vector2)enemy.transform.position;
            float distance = offset.magnitude;
            if (distance <= 0.001f)
            {
                enemyController.SetExternalMovementVelocity(this, Vector2.zero);
                continue;
            }

            float falloff = Mathf.Clamp01(1f - distance / radius);
            Vector2 pullVelocity =
                offset / distance * pullStrength * Mathf.Lerp(0.3f, 1f, falloff);
            enemyController.SetExternalMovementVelocity(this, pullVelocity);
        }

        enemiesToRelease.Clear();
        foreach (EnemyHealth enemy in pulledEnemies)
        {
            if (enemy == null || !currentPullTargets.Contains(enemy))
                enemiesToRelease.Add(enemy);
        }

        for (int i = 0; i < enemiesToRelease.Count; i++)
        {
            EnemyHealth enemy = enemiesToRelease[i];
            if (enemy != null)
            {
                Enemy enemyController = enemy.GetComponent<Enemy>();
                if (enemyController != null)
                    enemyController.RemoveExternalMovementVelocity(this);
            }

            pulledEnemies.Remove(enemy);
        }
    }

    private void ApplyImpactDamage()
    {
        overlapResults.Clear();
        damagedEnemies.Clear();
        Physics2D.OverlapCircle(transform.position, radius, enemyFilter, overlapResults);

        for (int i = 0; i < overlapResults.Count; i++)
        {
            Collider2D collider = overlapResults[i];
            if (collider == null)
                continue;

            EnemyHealth enemy = collider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(enemy) || !damagedEnemies.Add(enemy))
                continue;

            enemy.TakeDamage(damage);
        }

        GameSfxPlayer.PlayLightning2Impact();
    }

    private void ReleaseAllPulls()
    {
        foreach (EnemyHealth enemy in pulledEnemies)
        {
            if (enemy == null)
                continue;

            Enemy enemyController = enemy.GetComponent<Enemy>();
            if (enemyController != null)
                enemyController.RemoveExternalMovementVelocity(this);
        }

        pulledEnemies.Clear();
        currentPullTargets.Clear();
    }

    public void EndImmediately()
    {
        if (ended)
            return;

        ended = true;
        ReleaseAllPulls();
        pixelRenderer?.Dispose();
        if (owner != null)
            owner.UnregisterEffect(this);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        ReleaseAllPulls();
        pixelRenderer?.Dispose();
        if (owner != null)
            owner.UnregisterEffect(this);
    }

    private static bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null && enemy.isActiveAndEnabled && enemy.CurrentHealth > 0f;
    }
}
