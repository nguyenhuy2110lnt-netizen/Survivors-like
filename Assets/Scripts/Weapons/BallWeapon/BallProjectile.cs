using System.Collections.Generic;
using UnityEngine;

public class BallProjectile : MonoBehaviour
{
    [SerializeField] private BallProjectileData projectileData;

    public BallProjectileData Data => projectileData;

    private Rigidbody2D rb;
    private Vector2 direction = Vector2.right;
    private int hitCount;

    private readonly HashSet<EnemyHealth> hitEnemies = new();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (projectileData == null)
        {
            Debug.LogError("BallProjectile is missing BallProjectileData.", this);
            enabled = false;
        }
    }

    public void Initialize(Vector2 initialDirection)
    {
        direction = initialDirection.sqrMagnitude > 0.01f
            ? initialDirection.normalized
            : Vector2.right;

        rb.linearVelocity = direction * projectileData.speed;
        FaceDirection();
    }

    private void Start()
    {
        Destroy(gameObject, projectileData.lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy"))
            return;

        EnemyHealth enemyHealth =
            other.GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null ||
            !hitEnemies.Add(enemyHealth))
        {
            return;
        }

        enemyHealth.TakeDamage(projectileData.damage);
        hitCount++;

        if (hitCount >= projectileData.maxHits)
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

        rb.linearVelocity = direction * projectileData.speed;
        FaceDirection();

        transform.position +=
            (Vector3)(normal * 0.05f);
    }

    private void FaceDirection()
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.right = direction;
        }
    }
}
