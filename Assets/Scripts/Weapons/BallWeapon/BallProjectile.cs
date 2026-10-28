using System.Collections.Generic;
using UnityEngine;

public class BallProjectile : MonoBehaviour
{
    [SerializeField] private BallProjectileData projectileData;

    public BallProjectileData Data => projectileData;

    private Rigidbody2D rb;
    private Vector2 direction = Vector2.right;
    private int hitCount;
    private PlayerUpgradeStats upgradeStats;
    private BallWeapon owner;

    private readonly HashSet<EnemyHealth> hitEnemies = new();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (projectileData == null)
        {
            Debug.LogError("BallProjectile is missing BallProjectileData.", this);
            enabled = false;
            return;
        }

        upgradeStats = Player.Instance == null
            ? null
            : Player.Instance.GetComponent<PlayerUpgradeStats>();

        if (upgradeStats != null)
            transform.localScale *= upgradeStats.BallSizeMultiplier;
    }

    public void Initialize(Vector2 initialDirection, BallWeapon weapon)
    {
        owner = weapon;
        owner?.RegisterProjectile(this);

        direction = initialDirection.sqrMagnitude > 0.01f
            ? initialDirection.normalized
            : Vector2.right;

        rb.linearVelocity = direction * GetSpeed();
        FaceDirection();
    }

    private void Start()
    {
        float lifetime = Mathf.Max(0.01f, projectileData.lifetime);
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.timeScale <= 0f)
            return;

        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        if (!other.CompareTag("Enemy"))
            return;

        EnemyHealth enemyHealth =
            other.GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null ||
            !hitEnemies.Add(enemyHealth))
        {
            return;
        }

        float damage = upgradeStats == null
            ? projectileData.damage
            : upgradeStats.GetBallDamage(projectileData.damage);

        enemyHealth.TakeDamage(damage);
        hitCount++;

        int maxHits = upgradeStats == null
            ? Mathf.Max(1, projectileData.maxHits)
            : upgradeStats.GetBallMaxHits(projectileData.maxHits);

        if (hitCount >= maxHits)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 normal =
            ((Vector2)transform.position -
             (Vector2)enemyHealth.transform.position).normalized;

        if (normal.sqrMagnitude < 0.01f)
        {
            normal = -direction;
        }

        direction =
            Vector2.Reflect(direction, normal).normalized;

        rb.linearVelocity = direction * GetSpeed();
        FaceDirection();

        transform.position +=
            (Vector3)(normal * 0.05f);
    }

    private float GetSpeed()
    {
        return upgradeStats == null
            ? projectileData.speed
            : upgradeStats.GetBallSpeed(projectileData.speed);
    }

    private void FaceDirection()
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.right = direction;
        }
    }

    internal void StopImmediately()
    {
        BallWeapon currentOwner = owner;
        owner = null;
        if (currentOwner != null)
            currentOwner.UnregisterProjectile(this);

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (owner != null)
            owner.UnregisterProjectile(this);
    }
}
