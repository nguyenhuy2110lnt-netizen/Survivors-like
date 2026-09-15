using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float moveSpeed;
    [SerializeField] private GameObject destroyEffect;

    [Header("Sprite Config")]
    [Tooltip("Tích chọn nếu Sprite gốc trong file ảnh đang quay mặt sang PHẢI (VD: Pikachu)")]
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

        // Xử lý Flip linh hoạt dựa trên hướng của Sprite gốc
        bool isPlayerToRight = Player.Instance.transform.position.x > transform.position.x;

        if (isSpriteFacingRight)
        {
            // Nếu ảnh gốc nhìn sang PHẢI: Player bên phải -> không lật (false), bên trái -> lật (true)
            spriteRenderer.flipX = !isPlayerToRight;
        }
        else
        {
            // Nếu ảnh gốc nhìn sang TRÁI (các Pokemon khác): Player bên phải -> lật (true), bên trái -> không lật (false)
            spriteRenderer.flipX = isPlayerToRight;
        }
    }

    private void FixedUpdate()
    {
        if (Player.Instance == null) return;

        moveDirection = ((Vector2)Player.Instance.transform.position - (Vector2)transform.position).normalized;
        rb.linearVelocity = moveDirection * moveSpeed; 
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (destroyEffect != null)
            {
                Instantiate(destroyEffect, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }
    }
}