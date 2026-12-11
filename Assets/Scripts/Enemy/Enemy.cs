using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private EnemyData enemyData;

    private float moveSpeed;
    private float damage;
    private GameObject destroyEffect;
    private bool isSpriteFacingRight;

    private Vector2 moveDirection;
    private readonly Dictionary<Object, float> movementSlowMultipliers =
        new Dictionary<Object, float>();
    private readonly Dictionary<Object, Vector2> externalMovementVelocities =
        new Dictionary<Object, Vector2>();

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (enemyData == null)
        {
            Debug.LogError("Enemy is missing EnemyData.", this);
            return;
        }

        moveSpeed = enemyData.moveSpeed;
        damage = enemyData.contactDamage;
        destroyEffect = enemyData.destroyEffect;
        isSpriteFacingRight = enemyData.isSpriteFacingRight;
    }

    public void ApplyDifficultyScaling(float damageMultiplier, float moveSpeedMultiplier)
    {
        if (enemyData == null)
            return;

        damage = enemyData.contactDamage * Mathf.Max(0f, damageMultiplier);
        moveSpeed = enemyData.moveSpeed * Mathf.Max(0f, moveSpeedMultiplier);
    }

    private void Update()
    {
        if (Player.Instance == null) return;

        bool isPlayerToRight = Player.Instance.transform.position.x > transform.position.x;

        if (isSpriteFacingRight)
        {
            spriteRenderer.flipX = !isPlayerToRight;
        }
        else
        {
            spriteRenderer.flipX = isPlayerToRight;
        }
    }

    private void FixedUpdate()
    {
        if (Player.Instance == null) return;

        PlayerHealth playerHealth = Player.Instance.GetComponent<PlayerHealth>();

        if (playerHealth != null && playerHealth.IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        moveDirection = ((Vector2)Player.Instance.transform.position
                        - (Vector2)transform.position).normalized;

        rb.linearVelocity = moveDirection * moveSpeed * GetMovementSpeedMultiplier()
                            + GetExternalMovementVelocity();
    }

    public void SetExternalMovementVelocity(Object source, Vector2 velocity)
    {
        if (source != null)
            externalMovementVelocities[source] = velocity;
    }

    public void RemoveExternalMovementVelocity(Object source)
    {
        if (source != null)
            externalMovementVelocities.Remove(source);
    }

    public void AddMovementSlow(Object source, float slowPercent)
    {
        if (source == null)
            return;

        float slow = Mathf.Clamp(slowPercent, 0f, 0.8f);
        movementSlowMultipliers[source] = 1f - slow;
    }

    public void RemoveMovementSlow(Object source)
    {
        if (source != null)
            movementSlowMultipliers.Remove(source);
    }

    private float GetMovementSpeedMultiplier()
    {
        float multiplier = 1f;

        // Overlapping slows use the strongest one, rather than multiplying
        // into an unintended stop. Each effect removes its own entry on exit.
        foreach (KeyValuePair<Object, float> entry in movementSlowMultipliers)
            multiplier = Mathf.Min(multiplier, entry.Value);

        return multiplier;
    }

    private Vector2 GetExternalMovementVelocity()
    {
        Vector2 velocity = Vector2.zero;
        foreach (KeyValuePair<Object, Vector2> entry in externalMovementVelocities)
            velocity += entry.Value;

        return Vector2.ClampMagnitude(velocity, 8f);
    }

    private void OnDestroy()
    {
        movementSlowMultipliers.Clear();
        externalMovementVelocities.Clear();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        PlayerHealth playerHealth =
            collision.gameObject.GetComponent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
        }

        EnemyHealth enemyHealth = GetComponent<EnemyHealth>();

        if (enemyHealth != null)
        {
            enemyHealth.Kill();
        }
        else
        {
            if (destroyEffect != null)
            {
                Instantiate(
                    destroyEffect,
                    transform.position,
                    Quaternion.identity
                );
            }

            Destroy(gameObject);
        }
    }
}
