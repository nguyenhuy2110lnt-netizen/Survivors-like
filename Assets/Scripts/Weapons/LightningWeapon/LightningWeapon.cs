using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LightningWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private LightningWeaponData lightningWeaponData;
    [SerializeField] private GameObject lightningEffectPrefab;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private bool fireImmediately = true;

    public LightningWeaponData Data => lightningWeaponData;
    public GameObject LightningEffectPrefab => lightningEffectPrefab;
    public float Damage => GetDamage();
    public float Cooldown => GetCooldown();
    public float TargetRange => GetTargetRange();
    public int MaxTargets => GetMaxTargets();
    public float ChainDelay => GetChainDelay();
    public float DamageReductionPerJump => GetDamageReductionPerJump();
    public float EffectDuration => GetEffectDuration();

    private readonly List<Collider2D> colliderBuffer =
        new List<Collider2D>(128);
    private readonly List<LightningEffect> effectPool =
        new List<LightningEffect>();

    private PlayerUpgradeStats upgradeStats;
    private PlayerHealth playerHealth;
    private ContactFilter2D enemyContactFilter;
    private float cooldownTimer;

    private void Awake()
    {
        enemyContactFilter.SetLayerMask(enemyLayer);
        enemyContactFilter.useTriggers = true;
        ResolvePlayerReferences();
    }

    private void Start()
    {
        ResolvePlayerReferences();

        if (lightningWeaponData == null)
        {
            Debug.LogError("LightningWeapon is missing LightningWeaponData.", this);
            enabled = false;
            return;
        }

        if (lightningEffectPrefab == null ||
            lightningEffectPrefab.GetComponent<LightningEffect>() == null)
        {
            Debug.LogError("LightningWeapon needs a prefab with LightningEffect.", this);
            enabled = false;
            return;
        }

        if (enemyLayer.value == 0)
            Debug.LogWarning("LightningWeapon has no Enemy LayerMask assigned.", this);

        if (fireImmediately)
            cooldownTimer = GetCooldown();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "GamePlay" || Time.timeScale <= 0f)
            return;

        if (upgradeStats == null || playerHealth == null)
            ResolvePlayerReferences();

        if (playerHealth != null && playerHealth.IsDead)
            return;

        cooldownTimer += Time.deltaTime;
        float cooldown = GetCooldown();
        if (cooldownTimer < cooldown)
            return;

        cooldownTimer -= cooldown;

        EnemyHealth firstTarget = FindNearestEnemy(
            transform.position,
            null);

        if (firstTarget != null)
            StartCoroutine(RunChain(firstTarget));
    }

    private IEnumerator RunChain(EnemyHealth firstTarget)
    {
        // Every attack gets its own hit set. The shared overlap buffer is only
        // read synchronously while selecting one jump at a time.
        HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();
        EnemyHealth sourceEnemy = null;
        Transform sourceTransform = transform;
        Vector2 sourceFallback = transform.position;
        EnemyHealth nextTarget = firstTarget;
        int targetsHit = 0;

        while (targetsHit < GetMaxTargets())
        {
            if (!IsPlayerAlive() || Time.timeScale <= 0f)
                yield break;

            Vector2 sourcePosition = GetSourcePosition(
                sourceEnemy,
                sourceTransform,
                sourceFallback);

            if (!IsValidEnemy(nextTarget) || hitEnemies.Contains(nextTarget))
            {
                nextTarget = FindNearestEnemy(sourcePosition, hitEnemies);
                if (nextTarget == null)
                    yield break;
            }

            Vector2 targetPosition = nextTarget.transform.position;
            LightningEffect effect = GetPooledEffect();
            if (effect != null)
            {
                effect.Initialize(
                    this,
                    sourceTransform,
                    nextTarget.transform,
                    sourcePosition,
                    targetPosition,
                    GetEffectDuration());
            }

            GameSfxPlayer.PlayLightningStrike();
            hitEnemies.Add(nextTarget);
            float damage = GetDamage() *
                           Mathf.Pow(1f - GetDamageReductionPerJump(), targetsHit);
            nextTarget.TakeDamage(Mathf.Max(0f, damage));

            targetsHit++;
            sourceEnemy = nextTarget;
            sourceTransform = nextTarget.transform;
            sourceFallback = targetPosition;

            if (targetsHit >= GetMaxTargets())
                yield break;

            float delayElapsed = 0f;
            while (delayElapsed < GetChainDelay())
            {
                if (!IsPlayerAlive() || Time.timeScale <= 0f)
                    yield break;

                delayElapsed += Time.deltaTime;
                yield return null;
            }

            sourcePosition = GetSourcePosition(
                sourceEnemy,
                sourceTransform,
                sourceFallback);
            nextTarget = FindNearestEnemy(sourcePosition, hitEnemies);
            if (nextTarget == null)
                yield break;
        }
    }

    private EnemyHealth FindNearestEnemy(
        Vector2 origin,
        HashSet<EnemyHealth> alreadyHit)
    {
        float range = GetTargetRange();
        colliderBuffer.Clear();
        int count = Physics2D.OverlapCircle(
            origin,
            range,
            enemyContactFilter,
            colliderBuffer);

        EnemyHealth nearestEnemy = null;
        float nearestDistanceSqr = float.MaxValue;
        float rangeSqr = range * range;

        for (int i = 0; i < count; i++)
        {
            Collider2D candidateCollider = colliderBuffer[i];
            if (candidateCollider == null)
                continue;

            EnemyHealth enemy = candidateCollider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(enemy) ||
                alreadyHit != null && alreadyHit.Contains(enemy) ||
                (!candidateCollider.CompareTag("Enemy") && !enemy.CompareTag("Enemy")))
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (distanceSqr > rangeSqr || distanceSqr >= nearestDistanceSqr)
                continue;

            nearestDistanceSqr = distanceSqr;
            nearestEnemy = enemy;
        }

        return nearestEnemy;
    }

    private LightningEffect GetPooledEffect()
    {
        for (int i = 0; i < effectPool.Count; i++)
        {
            LightningEffect pooledEffect = effectPool[i];
            if (pooledEffect == null || pooledEffect.gameObject.activeSelf)
                continue;

            pooledEffect.gameObject.SetActive(true);
            return pooledEffect;
        }

        GameObject effectObject = Instantiate(
            lightningEffectPrefab,
            transform);
        LightningEffect effect = effectObject.GetComponent<LightningEffect>();
        if (effect == null)
        {
            Debug.LogError("LightningEffectPrefab is missing LightningEffect.", effectObject);
            Destroy(effectObject);
            return null;
        }

        effectPool.Add(effect);
        return effect;
    }

    internal void RecycleEffect(LightningEffect effect)
    {
        if (effect != null)
            effect.gameObject.SetActive(false);
    }

    private void ResolvePlayerReferences()
    {
        Player player = Player.Instance;
        if (player == null)
            return;

        upgradeStats = player.GetComponent<PlayerUpgradeStats>();
        playerHealth = player.GetComponent<PlayerHealth>();
    }

    private bool IsPlayerAlive()
    {
        return playerHealth == null || !playerHealth.IsDead;
    }

    private static bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null &&
               enemy.isActiveAndEnabled &&
               enemy.CurrentHealth > 0f;
    }

    private static Vector2 GetSourcePosition(
        EnemyHealth sourceEnemy,
        Transform sourceTransform,
        Vector2 fallbackPosition)
    {
        if (IsValidEnemy(sourceEnemy))
            return sourceEnemy.transform.position;

        return sourceEnemy == null && sourceTransform != null
            ? (Vector2)sourceTransform.position
            : fallbackPosition;
    }

    private float GetDamage()
    {
        if (lightningWeaponData == null)
            return 0f;

        return Mathf.Max(
            0f,
            upgradeStats == null
                ? lightningWeaponData.damage
                : upgradeStats.GetLightningDamage(lightningWeaponData.damage));
    }

    private float GetCooldown()
    {
        if (lightningWeaponData == null)
            return 0.05f;

        return upgradeStats == null
            ? Mathf.Max(0.05f, lightningWeaponData.cooldown)
            : upgradeStats.GetLightningCooldown(lightningWeaponData.cooldown);
    }

    private float GetTargetRange()
    {
        if (lightningWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, lightningWeaponData.targetRange)
            : upgradeStats.GetLightningRange(lightningWeaponData.targetRange);
    }

    private int GetMaxTargets()
    {
        if (lightningWeaponData == null)
            return 1;

        return upgradeStats == null
            ? Mathf.Max(1, lightningWeaponData.maxTargets)
            : upgradeStats.GetLightningTargetCount(lightningWeaponData.maxTargets);
    }

    private float GetChainDelay()
    {
        if (lightningWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Max(0f, lightningWeaponData.chainDelay)
            : upgradeStats.GetLightningChainDelay(lightningWeaponData.chainDelay);
    }

    private float GetDamageReductionPerJump()
    {
        return lightningWeaponData == null
            ? 0f
            : Mathf.Clamp01(lightningWeaponData.damageReductionPerJump);
    }

    private float GetEffectDuration()
    {
        return lightningWeaponData == null
            ? 0.01f
            : Mathf.Max(0.01f, lightningWeaponData.effectDuration);
    }

    private void OnDisable()
    {
        StopForPlayerDeath();
    }

    public void StopForPlayerDeath()
    {
        cooldownTimer = 0f;
        StopAllCoroutines();

        for (int i = 0; i < effectPool.Count; i++)
        {
            if (effectPool[i] != null)
                effectPool[i].gameObject.SetActive(false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 1f);
        Gizmos.DrawWireSphere(transform.position, GetTargetRange());
    }
}
