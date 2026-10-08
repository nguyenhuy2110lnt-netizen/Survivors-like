using UnityEngine;

public class LightningEffect : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField, Min(0.01f)] private float segmentThickness = 0.38f;

    private LightningWeapon owner;
    private Transform startTarget;
    private Transform endTarget;
    private Vector2 startFallback;
    private Vector2 endFallback;
    private float remainingDuration;
    private bool initialized;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer != null)
        {
            spriteRenderer.drawMode = SpriteDrawMode.Tiled;
            spriteRenderer.tileMode = SpriteTileMode.Continuous;
        }
    }

    public void Initialize(
        LightningWeapon lightningWeapon,
        Transform start,
        Transform end,
        Vector2 startPosition,
        Vector2 endPosition,
        float duration)
    {
        owner = lightningWeapon;
        startTarget = start;
        endTarget = end;
        startFallback = startPosition;
        endFallback = endPosition;
        remainingDuration = Mathf.Max(0.01f, duration);
        initialized = true;

        if (animator != null)
            animator.Play("LightningAttack", 0, 0f);

        UpdateSegment();
    }

    private void LateUpdate()
    {
        if (!initialized)
            return;

        UpdateSegment();
        remainingDuration -= Time.deltaTime;

        if (remainingDuration <= 0f)
        {
            initialized = false;
            if (owner == null)
                gameObject.SetActive(false);
            else
                owner.RecycleEffect(this);
        }
    }

    private void UpdateSegment()
    {
        if (startTarget != null)
            startFallback = startTarget.position;
        else
            startTarget = null;

        if (endTarget != null)
            endFallback = endTarget.position;
        else
            endTarget = null;

        Vector2 delta = endFallback - startFallback;
        float distance = delta.magnitude;
        float angle = distance > 0.001f
            ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg
            : 0f;

        transform.SetPositionAndRotation(
            (startFallback + endFallback) * 0.5f,
            Quaternion.Euler(0f, 0f, angle));

        if (spriteRenderer != null)
        {
            spriteRenderer.size = new Vector2(
                Mathf.Max(0.05f, distance),
                Mathf.Max(0.01f, segmentThickness));
        }
    }

    private void OnDisable()
    {
        initialized = false;
        startTarget = null;
        endTarget = null;
        owner = null;
    }
}
