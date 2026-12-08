using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Lightning2Weapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private Lightning2WeaponData lightning2WeaponData;
    [SerializeField] private GameObject strikePrefab;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private bool fireImmediately = true;

    public Lightning2WeaponData Data => lightning2WeaponData;
    public GameObject StrikePrefab => strikePrefab;
    public float Damage => GetDamage();
    public float Cooldown => GetCooldown();
    public float TargetRange => GetTargetRange();
    public float ImpactRadius => GetImpactRadius();
    public int StrikeCount => GetStrikeCount();
    public float StrikeInterval => GetStrikeInterval();

    private readonly List<Collider2D> colliderBuffer =
        new List<Collider2D>(128);
    private readonly List<Lightning2Strike> strikePool =
        new List<Lightning2Strike>();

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

        if (lightning2WeaponData == null)
        {
            Debug.LogError("Lightning2Weapon is missing Lightning2WeaponData.", this);
            enabled = false;
            return;
        }

        if (strikePrefab == null ||
            strikePrefab.GetComponentInChildren<Lightning2Strike>(true) == null)
        {
            Debug.LogError("Lightning2Weapon needs a prefab with Lightning2Strike.", this);
            enabled = false;
            return;
        }

        if (enemyLayer.value == 0)
            Debug.LogWarning("Lightning2Weapon has no Enemy LayerMask assigned.", this);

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
        StartCoroutine(RunStrikeBurst());
    }

    private IEnumerator RunStrikeBurst()
    {
        // Count and interval are stable for this burst. Each strike takes its
        // own damage/radius snapshot when it is spawned.
        int strikeCount = GetStrikeCount();
        float strikeInterval = GetStrikeInterval();
        HashSet<EnemyHealth> selectedTargets = new HashSet<EnemyHealth>();

        for (int i = 0; i < strikeCount; i++)
        {
            if (!IsPlayerAlive() || Time.timeScale <= 0f)
                yield break;

            EnemyHealth target = FindNearestEnemy(transform.position, selectedTargets);
            if (target == null)
                yield break;

            Vector2 lockedImpactPosition = target.transform.position;
            Lightning2Strike strike = GetPooledStrike();
            if (strike == null)
                yield break;

            selectedTargets.Add(target);
            strike.PooledRoot.SetActive(true);
            strike.Initialize(
                this,
                lockedImpactPosition,
                GetDamage(),
                GetImpactRadius(),
                enemyLayer);
            GameSfxPlayer.PlayLightning2Impact();

            if (i + 1 >= strikeCount || strikeInterval <= 0f)
                continue;

            float elapsed = 0f;
            while (elapsed < strikeInterval)
            {
                if (!IsPlayerAlive() || Time.timeScale <= 0f)
                    yield break;

                elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }

    private EnemyHealth FindNearestEnemy(
        Vector2 origin,
        HashSet<EnemyHealth> alreadySelected)
    {
        float range = GetTargetRange();
        colliderBuffer.Clear();
        int count = Physics2D.OverlapCircle(
            origin,
            range,
            enemyContactFilter,
            colliderBuffer);

        EnemyHealth nearestUnselected = null;
        float nearestUnselectedDistanceSqr = float.MaxValue;
        EnemyHealth nearestFallback = null;
        float nearestFallbackDistanceSqr = float.MaxValue;
        float rangeSqr = range * range;

        for (int i = 0; i < count; i++)
        {
            Collider2D candidateCollider = colliderBuffer[i];
            if (candidateCollider == null)
                continue;

            EnemyHealth enemy = candidateCollider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(enemy) ||
                (!candidateCollider.CompareTag("Enemy") && !enemy.CompareTag("Enemy")))
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (distanceSqr > rangeSqr)
                continue;

            if (distanceSqr < nearestFallbackDistanceSqr)
            {
                nearestFallbackDistanceSqr = distanceSqr;
                nearestFallback = enemy;
            }

            if (alreadySelected != null && alreadySelected.Contains(enemy))
                continue;

            if (distanceSqr < nearestUnselectedDistanceSqr)
            {
                nearestUnselectedDistanceSqr = distanceSqr;
                nearestUnselected = enemy;
            }
        }

        // Prefer a different enemy for each strike. If the burst has more
        // strikes than eligible enemies, reuse the nearest valid target.
        return nearestUnselected != null ? nearestUnselected : nearestFallback;
    }

    private Lightning2Strike GetPooledStrike()
    {
        for (int i = 0; i < strikePool.Count; i++)
        {
            Lightning2Strike pooledStrike = strikePool[i];
            if (pooledStrike != null && !pooledStrike.PooledRoot.activeSelf)
                return pooledStrike;
        }

        GameObject strikeObject = Instantiate(
            strikePrefab,
            Vector3.zero,
            Quaternion.identity);
        Lightning2Strike strike = strikeObject.GetComponentInChildren<Lightning2Strike>(true);
        if (strike == null)
        {
            Debug.LogError("Lightning2 strike prefab is missing Lightning2Strike.", strikeObject);
            Destroy(strikeObject);
            return null;
        }

        // Pool objects live in world space, not under the moving Player.
        strikeObject.SetActive(false);
        strikePool.Add(strike);
        return strike;
    }

    internal void RecycleStrike(Lightning2Strike strike)
    {
        if (strike != null)
            strike.PooledRoot.SetActive(false);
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

    internal bool IsOwnerAlive => IsPlayerAlive();

    private static bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null &&
               enemy.isActiveAndEnabled &&
               enemy.CurrentHealth > 0f;
    }

    private float GetDamage()
    {
        if (lightning2WeaponData == null)
            return 0f;

        return Mathf.Max(
            0f,
            upgradeStats == null
                ? lightning2WeaponData.damage
                : upgradeStats.GetLightning2Damage(lightning2WeaponData.damage));
    }

    private float GetCooldown()
    {
        if (lightning2WeaponData == null)
            return 0.05f;

        return upgradeStats == null
            ? Mathf.Max(0.05f, lightning2WeaponData.cooldown)
            : upgradeStats.GetLightning2Cooldown(lightning2WeaponData.cooldown);
    }

    private float GetTargetRange()
    {
        if (lightning2WeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, lightning2WeaponData.targetRange)
            : upgradeStats.GetLightning2Range(lightning2WeaponData.targetRange);
    }

    private float GetImpactRadius()
    {
        if (lightning2WeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, lightning2WeaponData.impactRadius)
            : upgradeStats.GetLightning2Radius(lightning2WeaponData.impactRadius);
    }

    private int GetStrikeCount()
    {
        if (lightning2WeaponData == null)
            return 1;

        return upgradeStats == null
            ? Mathf.Max(1, lightning2WeaponData.strikeCount)
            : upgradeStats.GetLightning2StrikeCount(lightning2WeaponData.strikeCount);
    }

    private float GetStrikeInterval()
    {
        if (lightning2WeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Max(0f, lightning2WeaponData.strikeInterval)
            : upgradeStats.GetLightning2StrikeInterval(lightning2WeaponData.strikeInterval);
    }

    private void OnDisable()
    {
        StopForPlayerDeath();
    }

    public void StopForPlayerDeath()
    {
        cooldownTimer = 0f;
        StopAllCoroutines();

        for (int i = 0; i < strikePool.Count; i++)
        {
            if (strikePool[i] != null)
                strikePool[i].PooledRoot.SetActive(false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.35f, 0.7f, 1f, 1f);
        Gizmos.DrawWireSphere(transform.position, GetTargetRange());
    }
}
