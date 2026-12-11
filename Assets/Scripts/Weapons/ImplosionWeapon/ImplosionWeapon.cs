using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ImplosionWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private ImplosionWeaponData implosionWeaponData;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private bool fireImmediately = true;
    [SerializeField, Min(0.05f)] private float noTargetRetryInterval = 0.2f;

    private readonly List<Collider2D> overlapResults = new List<Collider2D>(32);
    private readonly HashSet<EnemyHealth> checkedEnemies = new HashSet<EnemyHealth>();
    private readonly List<EnemyHealth> targetResults = new List<EnemyHealth>(16);
    private readonly List<ImplosionEffect> activeEffects = new List<ImplosionEffect>(4);

    private ContactFilter2D enemyFilter;
    private PlayerUpgradeStats upgradeStats;
    private PlayerHealth playerHealth;
    private float nextAttackTime;

    public ImplosionWeaponData Data => implosionWeaponData;
    public float Damage => GetDamage();
    public float Cooldown => GetCooldown();
    public float TargetRange => GetTargetRange();
    public float AreaRadius => GetAreaRadius();
    public float PullStrength => GetPullStrength();
    public int ImplosionsPerCast => GetImplosionsPerCast();
    public Sprite Icon => implosionWeaponData == null ? null : implosionWeaponData.Icon;
    internal bool IsOwnerAlive => playerHealth == null || !playerHealth.IsDead;

    private void Awake()
    {
        ConfigureEnemyFilter();
        ResolvePlayerReferences();
    }

    private void Start()
    {
        if (implosionWeaponData == null)
        {
            Debug.LogError("ImplosionWeapon is missing ImplosionWeaponData.", this);
            enabled = false;
            return;
        }

        nextAttackTime = fireImmediately ? Time.time : Time.time + GetCooldown();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "GamePlay" || Time.timeScale <= 0f)
            return;

        ResolvePlayerReferences();
        if (!IsOwnerAlive)
            return;

        RemoveFinishedEffects();
        if (Time.time < nextAttackTime)
            return;

        FindTargets();
        if (targetResults.Count == 0)
        {
            nextAttackTime = Time.time + GetRetryInterval();
            return;
        }

        int targetCount = Mathf.Min(GetImplosionsPerCast(), targetResults.Count);
        for (int i = 0; i < targetCount; i++)
        {
            EnemyHealth target = targetResults[i];
            if (IsValidEnemy(target))
                SpawnImplosion(target.transform.position);
        }

        nextAttackTime = Time.time + GetCooldown();
    }

    private void FindTargets()
    {
        overlapResults.Clear();
        Physics2D.OverlapCircle(transform.position, GetTargetRange(), enemyFilter, overlapResults);

        checkedEnemies.Clear();
        targetResults.Clear();

        for (int i = 0; i < overlapResults.Count; i++)
        {
            Collider2D collider = overlapResults[i];
            if (collider == null)
                continue;

            EnemyHealth candidate = collider.GetComponentInParent<EnemyHealth>();
            if (!IsValidEnemy(candidate) || !checkedEnemies.Add(candidate))
                continue;

            targetResults.Add(candidate);
        }

        Vector2 origin = transform.position;
        targetResults.Sort((left, right) =>
        {
            float leftDistance = ((Vector2)left.transform.position - origin).sqrMagnitude;
            float rightDistance = ((Vector2)right.transform.position - origin).sqrMagnitude;
            return leftDistance.CompareTo(rightDistance);
        });
    }

    private void SpawnImplosion(Vector2 worldPosition)
    {
        GameObject effectObject = new GameObject("Implosion Effect");
        effectObject.transform.position = worldPosition;
        ImplosionEffect effect = effectObject.AddComponent<ImplosionEffect>();
        effect.Initialize(
            this,
            GetAreaRadius(),
            GetDamage(),
            GetPullStrength(),
            GetSuctionDuration(),
            implosionWeaponData.stillDuration,
            implosionWeaponData.burstDuration,
            enemyLayer);

        activeEffects.Add(effect);
        GameSfxPlayer.PlayBloodAreaCast();
    }

    internal void UnregisterEffect(ImplosionEffect effect)
    {
        if (effect != null)
            activeEffects.Remove(effect);
    }

    private void RemoveFinishedEffects()
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            if (activeEffects[i] == null)
                activeEffects.RemoveAt(i);
        }
    }

    private static bool IsValidEnemy(EnemyHealth enemy)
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
        if (implosionWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? implosionWeaponData.damage
            : upgradeStats.GetImplosionDamage(implosionWeaponData.damage);
    }

    private float GetCooldown()
    {
        if (implosionWeaponData == null)
            return 0.05f;

        return upgradeStats == null
            ? Mathf.Max(0.05f, implosionWeaponData.cooldown)
            : upgradeStats.GetImplosionCooldown(implosionWeaponData.cooldown);
    }

    private float GetTargetRange()
    {
        if (implosionWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, implosionWeaponData.targetRange)
            : upgradeStats.GetImplosionRange(implosionWeaponData.targetRange);
    }

    private float GetAreaRadius()
    {
        if (implosionWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, implosionWeaponData.areaRadius)
            : upgradeStats.GetImplosionRadius(implosionWeaponData.areaRadius);
    }

    private float GetPullStrength()
    {
        if (implosionWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Max(0f, implosionWeaponData.pullStrength)
            : upgradeStats.GetImplosionPullStrength(implosionWeaponData.pullStrength);
    }

    private float GetSuctionDuration()
    {
        return implosionWeaponData == null
            ? 0.1f
            : Mathf.Max(0.1f, implosionWeaponData.suctionDuration);
    }

    private int GetImplosionsPerCast()
    {
        if (implosionWeaponData == null)
            return 1;

        return upgradeStats == null
            ? Mathf.Max(1, implosionWeaponData.implosionsPerCast)
            : upgradeStats.GetImplosionCount(implosionWeaponData.implosionsPerCast);
    }

    private float GetRetryInterval()
    {
        return Mathf.Max(0.05f, noTargetRetryInterval);
    }

    private void OnDisable()
    {
        StopActiveEffects();
    }

    public void StopForPlayerDeath()
    {
        nextAttackTime = Time.time + GetCooldown();
        StopActiveEffects();
    }

    private void StopActiveEffects()
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            if (activeEffects[i] != null)
                activeEffects[i].EndImmediately();
        }

        activeEffects.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.65f, 0.42f, 1f, 1f);
        Gizmos.DrawWireSphere(transform.position, GetTargetRange());
    }
}
