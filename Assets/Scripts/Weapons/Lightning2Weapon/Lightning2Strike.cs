using System.Collections.Generic;
using UnityEngine;

public class Lightning2Strike : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Transform impactRoot;
    [SerializeField] private string animationState = "Base Layer.Lightning2Strike";
    [SerializeField, Min(0.1f)] private float failSafeLifetime = 1f;

    private readonly List<Collider2D> colliderBuffer =
        new List<Collider2D>(64);
    private readonly HashSet<EnemyHealth> damagedEnemies =
        new HashSet<EnemyHealth>();

    private Lightning2Weapon owner;
    private ContactFilter2D enemyContactFilter;
    private float damage;
    private float impactRadius;
    private float elapsed;
    private bool initialized;
    private bool impactApplied;

    internal GameObject PooledRoot => impactRoot == null
        ? transform.root.gameObject
        : impactRoot.gameObject;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (visual == null)
            visual = GetComponent<SpriteRenderer>();

        if (impactRoot == null)
            impactRoot = transform.parent;

        if (impactRoot == null)
            impactRoot = transform;
    }

    public void Initialize(
        Lightning2Weapon weapon,
        Vector2 lockedImpactPosition,
        float strikeDamage,
        float radius,
        LayerMask targetLayer)
    {
        owner = weapon;
        damage = Mathf.Max(0f, strikeDamage);
        impactRadius = Mathf.Max(0.01f, radius);
        enemyContactFilter.SetLayerMask(targetLayer);
        enemyContactFilter.useTriggers = true;
        elapsed = 0f;
        impactApplied = false;
        initialized = true;
        impactRoot.position = lockedImpactPosition;

        if (animator != null)
        {
            animator.Play(Animator.StringToHash(animationState), 0, 0f);
            animator.Update(0f);
        }
    }

    // Called by the Animation Event on Sprite-sheet_2. The guard also makes
    // duplicate events or manual calls harmless.
    public void ApplyImpactDamage()
    {
        if (!initialized || impactApplied || Time.timeScale <= 0f ||
            (owner != null && !owner.IsOwnerAlive))
            return;

        impactApplied = true;
        colliderBuffer.Clear();
        damagedEnemies.Clear();

        int count = Physics2D.OverlapCircle(
            impactRoot.position,
            impactRadius,
            enemyContactFilter,
            colliderBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hitCollider = colliderBuffer[i];
            if (hitCollider == null)
                continue;

            EnemyHealth enemy = hitCollider.GetComponentInParent<EnemyHealth>();
            if (enemy == null ||
                !enemy.isActiveAndEnabled ||
                enemy.CurrentHealth <= 0f ||
                (!hitCollider.CompareTag("Enemy") && !enemy.CompareTag("Enemy")) ||
                !damagedEnemies.Add(enemy))
            {
                continue;
            }

            enemy.TakeDamage(damage);
        }
    }

    private void Update()
    {
        if (!initialized)
            return;

        elapsed += Time.deltaTime;

        bool animationFinished = false;
        if (animator != null && animator.isActiveAndEnabled && animator.gameObject.activeInHierarchy)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            animationFinished = !animator.IsInTransition(0) && state.normalizedTime >= 1f;
        }

        if (animationFinished || elapsed >= Mathf.Max(0.1f, failSafeLifetime))
            ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (!initialized)
            return;

        initialized = false;
        Lightning2Weapon currentOwner = owner;
        owner = null;

        if (currentOwner != null)
            currentOwner.RecycleStrike(this);
        else
            PooledRoot.SetActive(false);
    }

    private void OnDisable()
    {
        initialized = false;
        impactApplied = false;
        owner = null;
        damagedEnemies.Clear();
    }
}
