using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BloodWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private GameObject bloodProjectilePrefab;
    [SerializeField] private GameObject bloodAttackPrefab;
    [SerializeField] private BloodWeaponData bloodWeaponData;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private bool fireImmediately = true;

    public GameObject BloodProjectilePrefab => bloodProjectilePrefab;
    public GameObject BloodAttackPrefab => bloodAttackPrefab;
    public BloodWeaponData Data => bloodWeaponData;
    public float Cooldown => GetCooldown();
    public float Damage => GetDamage();
    public float DamageInterval => GetDamageInterval();
    public float Duration => GetDuration();
    public float Radius => GetRadius();
    public float PullStrength => GetPullStrength();
    public float MinimumDistance => GetMinimumDistance();
    public float ProjectileSpeed => GetProjectileSpeed();
    public float TargetRange => GetTargetRange();

    private readonly HashSet<GameObject> activeAttacks = new HashSet<GameObject>();
    private PlayerUpgradeStats upgradeStats;
    private PlayerHealth playerHealth;
    private float spawnCounter;

    private void Awake()
    {
        ResolveUpgradeStats();
    }

    private void Start()
    {
        ResolveUpgradeStats();

        if (bloodWeaponData == null)
        {
            Debug.LogError("BloodWeapon is missing BloodWeaponData.", this);
            enabled = false;
            return;
        }

        if (bloodProjectilePrefab == null)
        {
            Debug.LogError("BloodWeapon is missing its Blood Projectile prefab.", this);
            enabled = false;
            return;
        }

        if (bloodAttackPrefab == null)
        {
            Debug.LogError("BloodWeapon is missing its Blood Vortex prefab.", this);
            enabled = false;
            return;
        }

        if (fireImmediately)
            spawnCounter = GetCooldown();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "GamePlay" || Time.timeScale <= 0f)
            return;

        if (upgradeStats == null || playerHealth == null)
            ResolveUpgradeStats();

        if (!IsOwnerAlive)
            return;

        spawnCounter += Time.deltaTime;

        float cooldown = GetCooldown();
        if (spawnCounter < cooldown)
            return;

        spawnCounter -= cooldown;

        EnemyHealth target = FindNearestEnemy();
        if (target != null)
            SpawnBloodProjectile(target);
    }

    private void SpawnBloodProjectile(EnemyHealth target)
    {
        if (!IsOwnerAlive || target == null || !target.isActiveAndEnabled ||
            target.CurrentHealth <= 0f)
        {
            return;
        }

        GameObject projectileObject = Instantiate(
            bloodProjectilePrefab,
            transform.position,
            Quaternion.identity);
        RegisterAttack(projectileObject);

        BloodProjectile projectile = projectileObject.GetComponent<BloodProjectile>();
        if (projectile == null)
        {
            Debug.LogError("Blood Projectile prefab is missing BloodProjectile.", projectileObject);
            UnregisterAttack(projectileObject);
            Destroy(projectileObject);
            return;
        }

        GameSfxPlayer.PlayBloodWeaponShot();
        projectile.Initialize(target, target.transform.position, this);
    }

    private EnemyHealth FindNearestEnemy()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position,
            GetTargetRange(),
            enemyLayer);

        EnemyHealth nearestEnemy = null;
        float closestDistanceSqr = float.MaxValue;
        HashSet<EnemyHealth> checkedEnemies = new HashSet<EnemyHealth>();

        foreach (Collider2D collider in colliders)
        {
            EnemyHealth enemy = collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null ||
                (!collider.CompareTag("Enemy") && !enemy.CompareTag("Enemy")) ||
                !enemy.isActiveAndEnabled ||
                enemy.CurrentHealth <= 0f ||
                !checkedEnemies.Add(enemy))
            {
                continue;
            }

            float distanceSqr = ((Vector2)enemy.transform.position -
                                 (Vector2)transform.position).sqrMagnitude;
            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }

    private void ResolveUpgradeStats()
    {
        if (Player.Instance != null)
        {
            upgradeStats = Player.Instance.GetComponent<PlayerUpgradeStats>();
            playerHealth = Player.Instance.GetComponent<PlayerHealth>();
        }
    }

    internal bool IsOwnerAlive => playerHealth == null || !playerHealth.IsDead;

    internal void RegisterAttack(GameObject attack)
    {
        if (attack != null)
            activeAttacks.Add(attack);
    }

    internal void UnregisterAttack(GameObject attack)
    {
        if (attack != null)
            activeAttacks.Remove(attack);
    }

    public void StopForPlayerDeath()
    {
        spawnCounter = 0f;
        GameObject[] attacks = new GameObject[activeAttacks.Count];
        activeAttacks.CopyTo(attacks);
        activeAttacks.Clear();

        for (int i = 0; i < attacks.Length; i++)
        {
            GameObject attack = attacks[i];
            if (attack == null)
                continue;

            attack.SetActive(false);
            Destroy(attack);
        }
    }

    private float GetCooldown()
    {
        if (bloodWeaponData == null)
            return 0.05f;

        return upgradeStats == null
            ? Mathf.Max(0.05f, bloodWeaponData.cooldown)
            : upgradeStats.GetBloodCooldown(bloodWeaponData.cooldown);
    }

    private float GetDamage()
    {
        if (bloodWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? bloodWeaponData.damage
            : upgradeStats.GetBloodDamage(bloodWeaponData.damage);
    }

    private float GetDamageInterval()
    {
        if (bloodWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, bloodWeaponData.damageInterval)
            : upgradeStats.GetBloodDamageInterval(bloodWeaponData.damageInterval);
    }

    private float GetDuration()
    {
        if (bloodWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, bloodWeaponData.duration)
            : upgradeStats.GetBloodDuration(bloodWeaponData.duration);
    }

    private float GetRadius()
    {
        if (bloodWeaponData == null)
            return 0.01f;

        return upgradeStats == null
            ? Mathf.Max(0.01f, bloodWeaponData.radius)
            : upgradeStats.GetBloodRadius(bloodWeaponData.radius);
    }

    private float GetPullStrength()
    {
        if (bloodWeaponData == null)
            return 0f;

        return upgradeStats == null
            ? Mathf.Max(0f, bloodWeaponData.pullStrength)
            : upgradeStats.GetBloodPullStrength(bloodWeaponData.pullStrength);
    }

    private float GetMinimumDistance()
    {
        return bloodWeaponData == null
            ? 0.1f
            : Mathf.Max(0.01f, bloodWeaponData.minimumDistance);
    }

    private float GetProjectileSpeed()
    {
        return bloodWeaponData == null
            ? 0.01f
            : Mathf.Max(0.01f, bloodWeaponData.projectileSpeed);
    }

    private float GetTargetRange()
    {
        return bloodWeaponData == null
            ? 0.01f
            : Mathf.Max(0.01f, bloodWeaponData.targetRange);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, GetTargetRange());
    }
}
