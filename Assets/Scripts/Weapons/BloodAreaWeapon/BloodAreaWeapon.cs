using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BloodAreaWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private BloodAreaWeaponData bloodAreaWeaponData;
    [SerializeField] private BloodAreaEffect bloodAreaEffectPrefab;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private bool fireImmediately = true;
    [SerializeField, Min(0.05f)] private float noTargetRetryInterval = 0.2f;
    [SerializeField] private bool debugLogging = true;

    private readonly List<Collider2D> overlapResults = new List<Collider2D>(32);
    private readonly HashSet<EnemyHealth> checkedEnemies = new HashSet<EnemyHealth>();
    private readonly List<BloodAreaEffect> activeAreas = new List<BloodAreaEffect>(4);

    private ContactFilter2D enemyFilter;
    private PlayerUpgradeStats upgradeStats;
    private PlayerHealth playerHealth;
    private float nextAttackTime;
    private bool hasLoggedNoTarget;
    private string lastLoggedSceneName;

    public BloodAreaWeaponData Data => bloodAreaWeaponData;
    public BloodAreaEffect EffectPrefab => bloodAreaEffectPrefab;
    public float Damage => GetDamage();
    public float Cooldown => GetCooldown();
    public float TargetRange => GetTargetRange();
    public float AreaRadius => GetAreaRadius();
    public float Duration => GetDuration();
    public float DamageInterval => GetDamageInterval();
    public float SlowPercent => GetSlowPercent();
    public int MaxActiveAreas => GetMaxActiveAreas();
    public Sprite Icon => bloodAreaEffectPrefab == null
        ? null
        : bloodAreaEffectPrefab.GetComponentInChildren<SpriteRenderer>(true)?.sprite;

    private void Awake()
    {
        ConfigureEnemyFilter();
        ResolvePlayerReferences();
    }

    private void Start()
    {
        if (bloodAreaWeaponData == null)
        {
            Debug.LogError("BloodAreaWeapon is missing BloodAreaWeaponData.", this);
            enabled = false;
            return;
        }

        if (bloodAreaEffectPrefab == null)
        {
            Debug.LogError("BloodAreaWeapon is missing its BloodAreaEffect prefab.", this);
            enabled = false;
            return;
        }

        nextAttackTime = fireImmediately
            ? Time.time
            : Time.time + GetCooldown();

        LogDebug(
            $"Ready on '{GetHierarchyPath(transform)}'. " +
            $"Damage={GetDamage():0.##}, cooldown={GetCooldown():0.##}, " +
            $"targetRange={GetTargetRange():0.##}, areaRadius={GetAreaRadius():0.##}, " +
            $"duration={GetDuration():0.##}, enemyMask={enemyLayer.value}.");

        if (enemyLayer.value == 0)
            Debug.LogError("BloodAreaWeapon Enemy LayerMask is empty; it cannot find or damage enemies.", this);

        LogEffectPrefabConfiguration();
    }

    private void Update()
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        if (activeSceneName != lastLoggedSceneName)
        {
            lastLoggedSceneName = activeSceneName;
            LogDebug(activeSceneName == "GamePlay"
                ? "Gameplay scene active; target scanning is enabled."
                : $"Active scene is '{activeSceneName}'; waiting for 'GamePlay' before attacking.");
        }

        if (activeSceneName != "GamePlay" || Time.timeScale <= 0f)
            return;

        ResolvePlayerReferences();
        if (playerHealth != null && playerHealth.IsDead)
            return;

        RemoveFinishedAreas();

        if (Time.time < nextAttackTime)
            return;

        if (activeAreas.Count >= GetMaxActiveAreas())
        {
            nextAttackTime = Time.time + GetRetryInterval();
            return;
        }

        EnemyHealth target = FindNearestEnemy();
        if (target == null)
        {
            if (!hasLoggedNoTarget)
            {
                LogDebug(
                    $"No eligible enemy collider within {GetTargetRange():0.##} world units " +
                    $"(overlaps={overlapResults.Count}, enemyMask={enemyLayer.value}). " +
                    "Will retry without logging every scan.");
                hasLoggedNoTarget = true;
            }

            nextAttackTime = Time.time + GetRetryInterval();
            return;
        }

        hasLoggedNoTarget = false;
        LogDebug(
            $"Target detected: '{target.name}' at {target.transform.position}; " +
            $"distance={Vector2.Distance(transform.position, target.transform.position):0.##}.");
        SpawnArea(target);
        nextAttackTime = Time.time + GetCooldown();
        LogDebug($"Next attack is eligible in {GetCooldown():0.##} seconds.");
    }

    private EnemyHealth FindNearestEnemy()
    {
        overlapResults.Clear();
        Physics2D.OverlapCircle(
            transform.position,
            GetTargetRange(),
            enemyFilter,
            overlapResults);

        checkedEnemies.Clear();
        EnemyHealth nearestEnemy = null;
        float closestDistanceSqr = float.MaxValue;

        for (int i = 0; i < overlapResults.Count; i++)
        {
            Collider2D collider = overlapResults[i];
            if (collider == null)
                continue;

            EnemyHealth candidate = collider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(candidate) || !checkedEnemies.Add(candidate))
                continue;

            float distanceSqr = ((Vector2)candidate.transform.position -
                                 (Vector2)transform.position).sqrMagnitude;
            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                nearestEnemy = candidate;
            }
        }

        return IsValidEnemy(nearestEnemy) ? nearestEnemy : null;
    }

    private void SpawnArea(EnemyHealth target)
    {
        if (!IsValidEnemy(target) || bloodAreaEffectPrefab == null)
            return;

        Vector3 spawnPosition = target.transform.position;
        LogDebug($"Instantiating BloodAreaEffectPrefab at target position {spawnPosition}.");

        // Instantiate without a parent so the ground zone stays where it was
        // cast instead of following the moving Player or target.
        BloodAreaEffect effect = Instantiate(
            bloodAreaEffectPrefab,
            spawnPosition,
            Quaternion.identity);

        if (effect == null)
        {
            Debug.LogError("BloodAreaWeapon failed to instantiate BloodAreaEffectPrefab.", this);
            return;
        }

        effect.Initialize(
            target.transform.position,
            GetAreaRadius(),
            GetDamage(),
            GetDamageInterval(),
            GetDuration(),
            GetSlowPercent(),
            enemyLayer,
            bloodAreaWeaponData.overlapCheckInterval);

        activeAreas.Add(effect);
        GameSfxPlayer.PlayBloodAreaCast();
        LogDebug($"Spawned and initialized '{effect.name}' at {effect.transform.position}; " +
                 $"active areas={activeAreas.Count}/{GetMaxActiveAreas()}.");
    }

    private void RemoveFinishedAreas()
    {
        for (int i = activeAreas.Count - 1; i >= 0; i--)
        {
            if (activeAreas[i] == null)
                activeAreas.RemoveAt(i);
        }
    }

    private bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null && enemy.isActiveAndEnabled && enemy.CurrentHealth > 0f;
    }

    private void ConfigureEnemyFilter()
    {
        enemyFilter = new ContactFilter2D();
        enemyFilter.SetLayerMask(enemyLayer);
        enemyFilter.useLayerMask = true;
        enemyFilter.useTriggers = true;
    }

    private void ResolvePlayerReferences()
    {
        if (Player.Instance == null)
            return;

        if (upgradeStats == null)
            upgradeStats = Player.Instance.GetComponent<PlayerUpgradeStats>();
        if (playerHealth == null)
            playerHealth = Player.Instance.GetComponent<PlayerHealth>();
    }

    private float GetDamage()
    {
        if (bloodAreaWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? bloodAreaWeaponData.damage
            : upgradeStats.GetBloodAreaDamage(bloodAreaWeaponData.damage);
    }

    private float GetCooldown()
    {
        if (bloodAreaWeaponData == null)
            return 0.05f;

        return upgradeStats == null
            ? Mathf.Max(0.05f, bloodAreaWeaponData.cooldown)
            : upgradeStats.GetBloodAreaCooldown(bloodAreaWeaponData.cooldown);
    }

    private float GetTargetRange()
    {
        return bloodAreaWeaponData == null
            ? 0.01f
            : Mathf.Max(0.01f, bloodAreaWeaponData.targetRange);
    }

    private float GetAreaRadius()
    {
        if (bloodAreaWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, bloodAreaWeaponData.areaRadius)
            : upgradeStats.GetBloodAreaRadius(bloodAreaWeaponData.areaRadius);
    }

    private float GetDuration()
    {
        if (bloodAreaWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, bloodAreaWeaponData.duration)
            : upgradeStats.GetBloodAreaDuration(bloodAreaWeaponData.duration);
    }

    private float GetDamageInterval()
    {
        if (bloodAreaWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, bloodAreaWeaponData.damageInterval)
            : upgradeStats.GetBloodAreaDamageInterval(bloodAreaWeaponData.damageInterval);
    }

    private float GetSlowPercent()
    {
        if (bloodAreaWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Clamp(bloodAreaWeaponData.slowPercent, 0f, 0.8f)
            : upgradeStats.GetBloodAreaSlowPercent(bloodAreaWeaponData.slowPercent);
    }

    private int GetMaxActiveAreas()
    {
        if (bloodAreaWeaponData == null)
            return 1;

        return upgradeStats == null
            ? Mathf.Max(1, bloodAreaWeaponData.maxActiveAreas)
            : upgradeStats.GetBloodAreaMaxAreas(bloodAreaWeaponData.maxActiveAreas);
    }

    private float GetRetryInterval()
    {
        return Mathf.Max(0.05f, noTargetRetryInterval);
    }

    private void LogEffectPrefabConfiguration()
    {
        if (!debugLogging || bloodAreaEffectPrefab == null)
            return;

        SpriteRenderer spriteRenderer = bloodAreaEffectPrefab.GetComponent<SpriteRenderer>();
        Animator effectAnimator = bloodAreaEffectPrefab.GetComponent<Animator>();

        if (spriteRenderer == null)
        {
            Debug.LogWarning("BloodAreaEffectPrefab has no SpriteRenderer on its root object.", bloodAreaEffectPrefab);
        }
        else if (!spriteRenderer.enabled || spriteRenderer.sprite == null)
        {
            Debug.LogWarning(
                $"BloodAreaEffectPrefab SpriteRenderer is enabled={spriteRenderer.enabled}, " +
                $"sprite={(spriteRenderer.sprite == null ? "missing" : spriteRenderer.sprite.name)}.",
                bloodAreaEffectPrefab);
        }
        else
        {
            LogDebug(
                $"Effect SpriteRenderer is enabled with sprite '{spriteRenderer.sprite.name}', " +
                $"sorting layer '{spriteRenderer.sortingLayerName}' " +
                $"(order {spriteRenderer.sortingOrder}).");
        }

        if (effectAnimator == null || effectAnimator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("BloodAreaEffectPrefab is missing its Animator or Animator Controller.", bloodAreaEffectPrefab);
        }
        else
        {
            LogDebug($"Effect Animator uses '{effectAnimator.runtimeAnimatorController.name}'.");
        }
    }

    private void LogDebug(string message)
    {
        if (debugLogging)
            Debug.Log($"[BloodAreaWeapon] {message}", this);
    }

    private static string GetHierarchyPath(Transform current)
    {
        string path = current.name;
        while (current.parent != null)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }

        return path;
    }

    private void OnDisable()
    {
        for (int i = 0; i < activeAreas.Count; i++)
        {
            if (activeAreas[i] != null)
                activeAreas[i].EndImmediately();
        }

        activeAreas.Clear();
    }

    public void StopForPlayerDeath()
    {
        nextAttackTime = Time.time + GetCooldown();
        for (int i = 0; i < activeAreas.Count; i++)
        {
            if (activeAreas[i] != null)
                activeAreas[i].EndImmediately();
        }

        activeAreas.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 0.1f, 0.2f, 1f);
        Gizmos.DrawWireSphere(transform.position, GetTargetRange());
    }
}
