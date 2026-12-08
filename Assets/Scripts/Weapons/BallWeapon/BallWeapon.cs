using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BallWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float cooldown = 3f;
    [SerializeField] private float targetRange = 15f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Multiple Projectiles")]
    [SerializeField, Min(1)] private int projectileCount = 3;
    [SerializeField] private float spreadAngle = 15f;

    [SerializeField] private bool fireImmediately = true;

    public GameObject ProjectilePrefab => projectilePrefab;
    public float Cooldown => EffectiveCooldown;
    public float TargetRange => targetRange;
    public int ProjectileCount => EffectiveProjectileCount;
    public float SpreadAngle => spreadAngle;

    private readonly HashSet<BallProjectile> activeProjectiles = new HashSet<BallProjectile>();
    private float spawnCounter;
    private PlayerHealth playerHealth;

    private void Awake()
    {
        playerHealth = GetComponentInParent<PlayerHealth>();
    }

    private float EffectiveCooldown
    {
        get
        {
            PlayerUpgradeStats upgrades = Player.Instance == null
                ? null
                : Player.Instance.GetComponent<PlayerUpgradeStats>();

            return upgrades == null
                ? Mathf.Max(0.05f, cooldown)
                : upgrades.GetBallCooldown(cooldown);
        }
    }

    private int EffectiveProjectileCount
    {
        get
        {
            PlayerUpgradeStats upgrades = Player.Instance == null
                ? null
                : Player.Instance.GetComponent<PlayerUpgradeStats>();

            return upgrades == null
                ? Mathf.Max(1, projectileCount)
                : upgrades.GetBallCount(projectileCount);
        }
    }

    private void Start()
    {
        if (fireImmediately)
            spawnCounter = EffectiveCooldown;
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != "GamePlay" || Time.timeScale <= 0f ||
            !IsPlayerAlive())
            return;

        spawnCounter += Time.deltaTime;

        float effectiveCooldown = EffectiveCooldown;

        if (spawnCounter >= effectiveCooldown)
        {
            spawnCounter -= effectiveCooldown;
            TrySpawnBalls();
        }
    }

    private void TrySpawnBalls()
    {
        if (!IsPlayerAlive() || projectilePrefab == null)
            return;

        EnemyHealth target = FindNearestEnemy();

        if (target == null)
            return;

        GameSfxPlayer.PlayBallWeaponShot();

        Vector2 direction =
            ((Vector2)target.transform.position -
             (Vector2)transform.position).normalized;

        int effectiveProjectileCount = EffectiveProjectileCount;
        float centerIndex = (effectiveProjectileCount - 1) * 0.5f;

        for (int i = 0; i < effectiveProjectileCount; i++)
        {
            float angle =
                (i - centerIndex) * spreadAngle;

            Vector2 shotDirection =
                Quaternion.Euler(0f, 0f, angle) * direction;

            GameObject projectile = Instantiate(
                projectilePrefab,
                transform.position,
                Quaternion.identity
            );

            BallProjectile ball =
                projectile.GetComponent<BallProjectile>();

            if (ball != null)
            {
                ball.Initialize(shotDirection, this);
            }
        }
    }

    internal bool IsOwnerAlive => playerHealth == null || !playerHealth.IsDead;

    internal void RegisterProjectile(BallProjectile projectile)
    {
        if (projectile != null)
            activeProjectiles.Add(projectile);
    }

    internal void UnregisterProjectile(BallProjectile projectile)
    {
        if (projectile != null)
            activeProjectiles.Remove(projectile);
    }

    public void StopForPlayerDeath()
    {
        spawnCounter = 0f;
        BallProjectile[] projectiles = new BallProjectile[activeProjectiles.Count];
        activeProjectiles.CopyTo(projectiles);
        activeProjectiles.Clear();

        for (int i = 0; i < projectiles.Length; i++)
        {
            if (projectiles[i] != null)
                projectiles[i].StopImmediately();
        }
    }

    private bool IsPlayerAlive()
    {
        return IsOwnerAlive;
    }

    private EnemyHealth FindNearestEnemy()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position,
            targetRange,
            enemyLayer
        );

        EnemyHealth nearestEnemy = null;
        float closestDistanceSqr = float.MaxValue;

        HashSet<EnemyHealth> checkedEnemies = new();

        foreach (Collider2D collider in colliders)
        {
            EnemyHealth enemy =
                collider.GetComponentInParent<EnemyHealth>();

            if (enemy == null ||
                !enemy.isActiveAndEnabled ||
                enemy.CurrentHealth <= 0f ||
                !checkedEnemies.Add(enemy))
            {
                continue;
            }

            float distanceSqr =
                ((Vector2)enemy.transform.position -
                 (Vector2)transform.position).sqrMagnitude;

            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            targetRange
        );
    }
}
