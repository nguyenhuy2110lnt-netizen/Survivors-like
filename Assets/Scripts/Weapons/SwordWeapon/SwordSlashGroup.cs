using System.Collections.Generic;
using UnityEngine;

public class SwordSlashGroup : MonoBehaviour
{
    private const int RequiredSlashCount = 4;

    [Header("Reusable Slash Effects")]
    [SerializeField] private SwordSlash[] slashEffects = new SwordSlash[RequiredSlashCount];

    private readonly List<Collider2D> colliderBuffer = new List<Collider2D>(64);
    private readonly HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();
    private readonly bool[] stageIndicesFound = new bool[RequiredSlashCount];
    private ContactFilter2D enemyContactFilter;

    private SwordWeapon owner;
    private SwordSlash activeSlash;
    private Vector2 lockedDirection;
    private float damage;
    private float attackRange;
    private float slashArc;
    private float damageMultiplier;
    private float knockbackStrength;
    private float forwardOffset;
    private bool slashActive;

    public bool IsSlashComplete { get; private set; } = true;
    public bool IsSlashActive => slashActive;
    public float ActiveAttackRange => owner == null ? attackRange : owner.AttackRange;
    public float ActiveSlashArc => owner == null ? slashArc : owner.SlashArc;
    public bool CompletedNormally { get; private set; }

    private void Awake()
    {
        CacheSlashEffects();
        enemyContactFilter.useTriggers = true;
    }

    public bool BeginSlash(
        SwordWeapon weapon,
        int stageIndex,
        Vector2 direction,
        float slashDamage,
        float range,
        float arc,
        float playbackSpeed,
        float stageDamageMultiplier,
        float knockback,
        float slashForwardOffset,
        float spriteAngleOffset)
    {
        if (slashActive || weapon == null || !isActiveAndEnabled ||
            stageIndex < 0 || stageIndex >= RequiredSlashCount || !HasFourSlashEffects())
        {
            return false;
        }

        SwordSlash selectedSlash = FindSlashForStage(stageIndex);
        if (selectedSlash == null)
            return false;

        DeactivateSlashEffects();

        owner = weapon;
        activeSlash = selectedSlash;
        lockedDirection = direction.sqrMagnitude < 0.0001f
            ? Vector2.right
            : direction.normalized;
        damage = Mathf.Max(0f, slashDamage);
        attackRange = Mathf.Max(0.01f, range);
        slashArc = Mathf.Clamp(arc, 1f, 360f);
        damageMultiplier = Mathf.Max(0f, stageDamageMultiplier);
        knockbackStrength = Mathf.Max(0f, knockback);
        forwardOffset = Mathf.Clamp(slashForwardOffset, 0f, attackRange);

        enemyContactFilter.SetLayerMask(weapon.EnemyLayer);
        enemyContactFilter.useTriggers = true;
        damagedEnemies.Clear();
        CompletedNormally = false;
        IsSlashComplete = false;
        slashActive = true;

        Vector2 slashPosition = (Vector2)weapon.transform.position + lockedDirection * forwardOffset;
        float rotationAngle = Mathf.Atan2(lockedDirection.y, lockedDirection.x) * Mathf.Rad2Deg +
                              spriteAngleOffset;
        transform.SetPositionAndRotation(
            slashPosition,
            Quaternion.Euler(0f, 0f, rotationAngle));

        selectedSlash.gameObject.SetActive(true);
        if (selectedSlash.BeginSlash(this, playbackSpeed))
            return true;

        // BeginSlash may already have notified us if it failed after starting;
        // this fallback also handles missing Animator references safely.
        HandleSlashFinished(selectedSlash, false);
        return false;
    }

    // Called by the active clip's Animation Event. The hit set is cleared at
    // the start of every stage, so one enemy can take at most one hit per slash.
    public void ApplyImpact(SwordSlash source)
    {
        if (!slashActive || source == null || source != activeSlash || owner == null ||
            !owner.isActiveAndEnabled || !owner.IsPlayerAlive() || Time.timeScale <= 0f)
        {
            return;
        }

        Vector2 origin = owner.transform.position;
        float impactRange = owner.AttackRange;
        float impactArc = owner.SlashArc;
        float rangeSqr = impactRange * impactRange;
        float minimumDot = impactArc >= 360f
            ? -1f
            : Mathf.Cos(impactArc * 0.5f * Mathf.Deg2Rad);

        colliderBuffer.Clear();
        int count = Physics2D.OverlapCircle(
            origin,
            impactRange,
            enemyContactFilter,
            colliderBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hitCollider = colliderBuffer[i];
            if (hitCollider == null)
                continue;

            EnemyHealth enemy = hitCollider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(enemy) ||
                (!hitCollider.CompareTag("Enemy") && !enemy.CompareTag("Enemy")) ||
                damagedEnemies.Contains(enemy))
            {
                continue;
            }

            Vector2 toEnemy = (Vector2)enemy.transform.position - origin;
            float distanceSqr = toEnemy.sqrMagnitude;
            if (distanceSqr > rangeSqr)
                continue;

            if (distanceSqr > 0.0001f &&
                Vector2.Dot(lockedDirection, toEnemy / Mathf.Sqrt(distanceSqr)) < minimumDot)
            {
                continue;
            }

            if (!damagedEnemies.Add(enemy))
                continue;

            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            enemy.TakeDamage(damage * damageMultiplier);

            if (knockbackStrength > 0f && enemy != null && body != null &&
                body.bodyType == RigidbodyType2D.Dynamic)
            {
                body.AddForce(lockedDirection * knockbackStrength, ForceMode2D.Impulse);
            }
        }
    }

    public void HandleSlashFinished(SwordSlash slash, bool completedNormally)
    {
        if (!slashActive || slash == null || slash != activeSlash)
            return;

        slashActive = false;
        activeSlash = null;
        owner = null;
        IsSlashComplete = true;
        CompletedNormally = completedNormally;

        if (slash.gameObject.activeSelf)
            slash.gameObject.SetActive(false);
    }

    public void Cancel()
    {
        slashActive = false;
        IsSlashComplete = true;
        CompletedNormally = false;
        owner = null;

        SwordSlash slashToCancel = activeSlash;
        activeSlash = null;
        if (slashToCancel != null)
            slashToCancel.Cancel();

        DeactivateSlashEffects();
    }

    private SwordSlash FindSlashForStage(int stageIndex)
    {
        for (int i = 0; i < slashEffects.Length; i++)
        {
            if (slashEffects[i] != null && slashEffects[i].StageIndex == stageIndex)
                return slashEffects[i];
        }

        return null;
    }

    private void DeactivateSlashEffects()
    {
        if (slashEffects == null)
            return;

        for (int i = 0; i < slashEffects.Length; i++)
        {
            if (slashEffects[i] != null && slashEffects[i].gameObject.activeSelf)
                slashEffects[i].gameObject.SetActive(false);
        }
    }

    private void CacheSlashEffects()
    {
        if (slashEffects != null && slashEffects.Length == RequiredSlashCount)
        {
            bool allAssigned = true;
            for (int i = 0; i < slashEffects.Length; i++)
                allAssigned &= slashEffects[i] != null;

            if (allAssigned)
                return;
        }

        SwordSlash[] discovered = GetComponentsInChildren<SwordSlash>(true);
        if (discovered.Length == RequiredSlashCount)
            slashEffects = discovered;
    }

    private bool HasFourSlashEffects()
    {
        CacheSlashEffects();
        if (slashEffects == null || slashEffects.Length != RequiredSlashCount)
        {
            Debug.LogError("SwordSlashGroup requires exactly four SwordSlash children.", this);
            return false;
        }

        for (int i = 0; i < stageIndicesFound.Length; i++)
            stageIndicesFound[i] = false;

        for (int i = 0; i < slashEffects.Length; i++)
        {
            SwordSlash slash = slashEffects[i];
            if (slash == null || slash.StageIndex < 0 || slash.StageIndex >= RequiredSlashCount ||
                stageIndicesFound[slash.StageIndex])
            {
                Debug.LogError("Assign one SwordSlash child for each Stage Index (0 through 3).", this);
                return false;
            }

            stageIndicesFound[slash.StageIndex] = true;
        }

        return true;
    }

    private static bool IsValidEnemy(EnemyHealth enemy)
    {
        return enemy != null && enemy.isActiveAndEnabled && enemy.CurrentHealth > 0f;
    }

    private void OnDisable()
    {
        Cancel();
    }
}
