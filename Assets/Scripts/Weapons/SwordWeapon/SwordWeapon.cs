using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class SwordWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [Header("Sword Setup")]
    [SerializeField] private SwordWeaponData swordWeaponData;
    [SerializeField] private GameObject slashPrefab;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private bool fireImmediately = true;
    [SerializeField, Min(0.05f)] private float acquireRetryInterval = 0.2f;

    public SwordWeaponData Data => swordWeaponData;
    public GameObject SlashPrefab => slashPrefab;
    public LayerMask EnemyLayer => enemyLayer;
    public float Damage => GetDamage();
    public float AttackRange => GetAttackRange();
    public float ComboCooldown => GetComboCooldown();
    public float SlashInterval => GetSlashInterval();
    public float SlashArc => GetSlashArc();
    public float KnockbackStrength => GetKnockbackStrength();
    public float FinalSlashDamageMultiplier => GetFinalSlashDamageMultiplier();
    public float AnimationSpeed => GetAnimationSpeed();

    private readonly List<Collider2D> colliderBuffer = new List<Collider2D>(64);
    private ContactFilter2D enemyContactFilter;

    private PlayerUpgradeStats upgradeStats;
    private PlayerHealth playerHealth;
    private SwordSlashGroup slashGroup;
    private Coroutine comboCoroutine;
    private float cooldownTimer;
    private float nextAcquireTime;
    private bool comboRunning;
#if UNITY_EDITOR
    private Vector2 activeAttackDirection = Vector2.right;
#endif

    private void Awake()
    {
        ConfigureEnemyFilter();
        ResolvePlayerReferences();
    }

    private void Start()
    {
        ConfigureEnemyFilter();
        ResolvePlayerReferences();

        if (swordWeaponData == null)
        {
            Debug.LogError("SwordWeapon is missing SwordWeaponData.", this);
            enabled = false;
            return;
        }

        if (slashPrefab == null || slashPrefab.GetComponent<SwordSlashGroup>() == null)
        {
            Debug.LogError("SwordWeapon needs a slash prefab with SwordSlashGroup on its root.", this);
            enabled = false;
            return;
        }

        if (enemyLayer.value == 0)
            Debug.LogWarning("SwordWeapon has no Enemy LayerMask assigned.", this);

        GameObject slashObject = Instantiate(slashPrefab, transform);
        slashGroup = slashObject.GetComponent<SwordSlashGroup>();
        slashObject.SetActive(false);

        if (fireImmediately)
            cooldownTimer = GetComboCooldown();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "GamePlay")
        {
            if (comboRunning || (slashGroup != null && slashGroup.gameObject.activeSelf))
                StopCombo();
            return;
        }

        if (Time.timeScale <= 0f)
        {
            StopCombo();
            return;
        }

        if (upgradeStats == null || playerHealth == null)
            ResolvePlayerReferences();

        if (!IsPlayerAlive())
        {
            StopCombo();
            return;
        }

        if (!comboRunning)
        {
            cooldownTimer = Mathf.Min(
                GetComboCooldown(),
                cooldownTimer + Time.deltaTime);
        }

        // The cooldown starts after the current four-hit combo completes.
        if (comboRunning || cooldownTimer < GetComboCooldown() || Time.time < nextAcquireTime)
            return;

        nextAcquireTime = Time.time + Mathf.Max(0.05f, acquireRetryInterval);
        EnemyHealth firstTarget = FindNearestEnemy(transform.position);
        if (firstTarget == null)
            return;

        cooldownTimer = 0f;
        comboRunning = true;
        comboCoroutine = StartCoroutine(RunCombo(firstTarget));
        if (!comboRunning)
            comboCoroutine = null;
    }

    private IEnumerator RunCombo(EnemyHealth firstTarget)
    {
        if (!IsPlayerAlive() || Time.timeScale <= 0f ||
            !IsTargetInRange(firstTarget) || slashGroup == null)
        {
            yield return null;
            FinishAttack();
            yield break;
        }

        Vector2 playerPosition = transform.position;
        Vector2 lockedDirection = (Vector2)firstTarget.transform.position - playerPosition;
        if (lockedDirection.sqrMagnitude < 0.0001f)
            lockedDirection = Vector2.right;
        else
            lockedDirection.Normalize();

#if UNITY_EDITOR
        activeAttackDirection = lockedDirection;
#endif

        slashGroup.gameObject.SetActive(true);

        for (int stage = 0; stage < 4; stage++)
        {
            if (!IsPlayerAlive() || Time.timeScale <= 0f)
                break;

            bool isFinisher = stage == 3;
            bool started = slashGroup.BeginSlash(
                this,
                stage,
                lockedDirection,
                GetDamage(),
                GetAttackRange(),
                GetSlashArc(),
                GetAnimationSpeed(),
                isFinisher ? GetFinalSlashDamageMultiplier() : 1f,
                isFinisher ? GetKnockbackStrength() : 0f,
                swordWeaponData.slashForwardOffset,
                swordWeaponData.spriteAngleOffset);

            if (!started)
                continue;

            while (!slashGroup.IsSlashComplete)
            {
                if (!IsPlayerAlive() || Time.timeScale <= 0f)
                {
                    slashGroup.Cancel();
                    break;
                }

                yield return null;
            }

            if (!IsPlayerAlive() || Time.timeScale <= 0f)
                break;

            // If an animation is interrupted, the group reports completion
            // as unsuccessful so the combo can safely advance instead of
            // becoming permanently stuck on that stage.

            if (stage < 3)
            {
                float interval = GetSlashInterval();
                float elapsed = 0f;
                while (elapsed < interval && IsPlayerAlive() && Time.timeScale > 0f)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
        }

        slashGroup.gameObject.SetActive(false);
        FinishAttack();
    }

    private void FinishAttack()
    {
        comboRunning = false;
        comboCoroutine = null;
        cooldownTimer = 0f;
    }

    private EnemyHealth FindNearestEnemy(Vector2 origin)
    {
        float range = GetAttackRange();
        colliderBuffer.Clear();

        int count = Physics2D.OverlapCircle(
            origin,
            range,
            enemyContactFilter,
            colliderBuffer);

        EnemyHealth nearest = null;
        float nearestDistanceSqr = float.MaxValue;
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
            if (distanceSqr > rangeSqr || distanceSqr >= nearestDistanceSqr)
                continue;

            nearest = enemy;
            nearestDistanceSqr = distanceSqr;
        }

        return nearest;
    }

    private bool IsTargetInRange(EnemyHealth target)
    {
        if (!IsValidEnemy(target))
            return false;

        float range = GetAttackRange();
        return ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude <=
               range * range;
    }

    private void ConfigureEnemyFilter()
    {
        enemyContactFilter.SetLayerMask(enemyLayer);
        enemyContactFilter.useTriggers = true;
    }

    private void ResolvePlayerReferences()
    {
        Player player = Player.Instance;
        if (player == null)
            return;

        upgradeStats = player.GetComponent<PlayerUpgradeStats>();
        playerHealth = player.GetComponent<PlayerHealth>();
    }

    internal bool IsPlayerAlive()
    {
        return playerHealth == null || !playerHealth.IsDead;
    }

    private static bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null &&
               enemy.isActiveAndEnabled &&
               enemy.CurrentHealth > 0f;
    }

    private float GetDamage()
    {
        if (swordWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Max(0f, swordWeaponData.damage)
            : upgradeStats.GetSwordDamage(swordWeaponData.damage);
    }

    private float GetAttackRange()
    {
        if (swordWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, swordWeaponData.attackRange)
            : upgradeStats.GetSwordRange(swordWeaponData.attackRange);
    }

    private float GetComboCooldown()
    {
        if (swordWeaponData == null)
            return 0.05f;

        return upgradeStats == null
            ? Mathf.Max(0.05f, swordWeaponData.comboCooldown)
            : upgradeStats.GetSwordCooldown(swordWeaponData.comboCooldown);
    }

    private float GetSlashInterval()
    {
        return swordWeaponData == null
            ? 0f
            : Mathf.Max(0f, swordWeaponData.slashInterval);
    }

    private float GetSlashArc()
    {
        if (swordWeaponData == null)
            return 1f;

        return upgradeStats == null
            ? Mathf.Clamp(swordWeaponData.slashArc, 1f, 360f)
            : upgradeStats.GetSwordArc(swordWeaponData.slashArc);
    }

    private float GetKnockbackStrength()
    {
        if (swordWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Max(0f, swordWeaponData.knockbackStrength)
            : upgradeStats.GetSwordKnockback(swordWeaponData.knockbackStrength);
    }

    private float GetFinalSlashDamageMultiplier()
    {
        if (swordWeaponData == null)
            return 1f;

        return upgradeStats == null
            ? Mathf.Max(1f, swordWeaponData.finalSlashDamageMultiplier)
            : upgradeStats.GetSwordFinisherMultiplier(
                swordWeaponData.finalSlashDamageMultiplier);
    }

    private float GetAnimationSpeed()
    {
        if (swordWeaponData == null)
            return 1f;

        return upgradeStats == null
            ? Mathf.Max(0.1f, swordWeaponData.animationSpeed)
            : upgradeStats.GetSwordAnimationSpeed(swordWeaponData.animationSpeed);
    }

    private void StopCombo()
    {
        if (comboCoroutine != null)
            StopCoroutine(comboCoroutine);

        comboCoroutine = null;
        comboRunning = false;

        if (slashGroup != null)
        {
            slashGroup.Cancel();
            slashGroup.gameObject.SetActive(false);
        }
    }

    public void StopForPlayerDeath()
    {
        StopCombo();
    }

    private void OnDisable()
    {
        StopCombo();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        bool activeAttack = Application.isPlaying &&
                            slashGroup != null &&
                            slashGroup.IsSlashActive;
        Vector3 origin = transform.position;
        float range = activeAttack ? slashGroup.ActiveAttackRange : GetAttackRange();
        float arc = activeAttack ? slashGroup.ActiveSlashArc : GetSlashArc();
        Vector2 direction = activeAttack
            ? activeAttackDirection
            : transform.right;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;
        else
            direction.Normalize();

        Vector3 direction3D = new Vector3(direction.x, direction.y, 0f);
        Vector3 arcStart = Quaternion.AngleAxis(-arc * 0.5f, Vector3.forward) * direction3D;
        Vector3 arcEnd = Quaternion.AngleAxis(arc * 0.5f, Vector3.forward) * direction3D;

        Color previousGizmosColor = Gizmos.color;
        Color previousHandlesColor = Handles.color;

        try
        {
            Handles.color = new Color(0.15f, 0.75f, 1f, 0.9f);
            Handles.DrawWireDisc(origin, Vector3.forward, range);

            Handles.color = new Color(1f, 0.45f, 0.1f, 0.2f);
            Handles.DrawSolidArc(origin, Vector3.forward, arcStart, arc, range);
            Handles.color = new Color(1f, 0.45f, 0.1f, 0.95f);
            Handles.DrawWireArc(origin, Vector3.forward, arcStart, arc, range);
            Gizmos.color = Handles.color;
            Gizmos.DrawLine(origin, origin + arcStart * range);
            Gizmos.DrawLine(origin, origin + arcEnd * range);

            Gizmos.color = activeAttack
                ? new Color(0.25f, 1f, 0.3f, 1f)
                : new Color(0.8f, 0.9f, 1f, 0.75f);

            Vector3 directionEnd = origin + direction3D * range;
            Gizmos.DrawLine(origin, directionEnd);

            float arrowSize = Mathf.Clamp(range * 0.08f, 0.08f, 0.25f);
            Vector3 backward = -direction3D;
            Vector3 arrowLeft = Quaternion.AngleAxis(25f, Vector3.forward) * backward;
            Vector3 arrowRight = Quaternion.AngleAxis(-25f, Vector3.forward) * backward;
            Gizmos.DrawLine(directionEnd, directionEnd + arrowLeft * arrowSize);
            Gizmos.DrawLine(directionEnd, directionEnd + arrowRight * arrowSize);
        }
        finally
        {
            Gizmos.color = previousGizmosColor;
            Handles.color = previousHandlesColor;
        }
    }
#endif
}
