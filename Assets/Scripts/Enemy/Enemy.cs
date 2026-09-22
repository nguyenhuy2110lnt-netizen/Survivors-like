using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float moveSpeed;
    [SerializeField] private float damage;

    [SerializeField] private GameObject destroyEffect;

    [Header("Sprite Config")]
    [SerializeField] private bool isSpriteFacingRight = false;

    private Vector2 moveDirection;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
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

        rb.linearVelocity = moveDirection * moveSpeed;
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