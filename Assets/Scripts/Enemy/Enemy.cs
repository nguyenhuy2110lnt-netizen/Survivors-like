using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    private Vector2 moveDirection;
    [SerializeField] private float moveSpeed;
    private void Awake()
    {
        // Tự động lấy Rigidbody2D nếu chưa kéo vào Inspector
        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }
    private void FixedUpdate()
    {
        // 1. Chống lỗi NullReference nếu Player chưa xuất hiện hoặc đã chết
        if (Player.Instance == null) return;

        // 2. Lật Sprite đúng hướng
        if (Player.Instance.transform.position.x > transform.position.x)
        {
            spriteRenderer.flipX = true; 
        }
        else
        {
            spriteRenderer.flipX = false;  
        }
        moveDirection = (Player.Instance.transform.position - transform.position).normalized;
        rb.linearVelocity = new Vector2(moveDirection.x * moveSpeed, moveDirection.y * moveSpeed); 
    }
}