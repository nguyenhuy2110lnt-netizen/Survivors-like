using UnityEngine;

public class BloodProjectile : MonoBehaviour
{
    [SerializeField] private BloodWeaponData bloodWeaponData;
    [SerializeField] private Rigidbody2D projectileBody;
    [SerializeField] private CircleCollider2D projectileCollider;
    [SerializeField, Min(0.01f)] private float arrivalDistance = 0.1f;
    [SerializeField, Min(0.1f)] private float maxLifetime = 8f;

    private BloodWeapon owner;
    private EnemyHealth target;
    private Vector2 lastTargetPosition;
    private float projectileSpeed;
    private float lifetime;
    private int targetInstanceId;
    private bool initialized;
    private bool impacted;

    private void Awake()
    {
        if (projectileBody == null)
            projectileBody = GetComponent<Rigidbody2D>();

        if (projectileCollider == null)
            projectileCollider = GetComponent<CircleCollider2D>();

        if (projectileCollider != null)
            projectileCollider.isTrigger = true;
    }

    public void Initialize(
        EnemyHealth newTarget,
        Vector2 fallbackPosition,
        BloodWeapon bloodWeapon)
    {
        owner = bloodWeapon;
        target = newTarget;
        targetInstanceId = target == null ? 0 : target.GetInstanceID();
        lastTargetPosition = fallbackPosition;

        if (target != null)
            lastTargetPosition = target.transform.position;

        if (owner != null)
            bloodWeaponData = owner.Data;

        projectileSpeed = owner == null
            ? (bloodWeaponData == null ? 0.01f : bloodWeaponData.projectileSpeed)
            : owner.ProjectileSpeed;
        projectileSpeed = Mathf.Max(0.01f, projectileSpeed);

        lifetime = 0f;
        initialized = true;
        impacted = false;
    }

    private void FixedUpdate()
    {
        if (!initialized || impacted)
            return;

        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        lifetime += Time.fixedDeltaTime;

        Vector2 currentPosition = projectileBody == null
            ? (Vector2)transform.position
            : projectileBody.position;

        if (lifetime >= Mathf.Max(0.1f, maxLifetime))
        {
            Impact(currentPosition);
            return;
        }

        bool targetStillValid = target != null &&
                                target.isActiveAndEnabled &&
                                target.CurrentHealth > 0f;

        if (targetStillValid)
            lastTargetPosition = target.transform.position;

        Vector2 destination = targetStillValid
            ? (Vector2)target.transform.position
            : lastTargetPosition;

        if (Vector2.Distance(currentPosition, destination) <= arrivalDistance)
        {
            Impact(destination);
            return;
        }

        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            destination,
            projectileSpeed * Time.fixedDeltaTime);

        if (projectileBody == null)
            transform.position = nextPosition;
        else
            projectileBody.MovePosition(nextPosition);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || impacted)
            return;

        if (Time.timeScale <= 0f)
            return;

        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        EnemyHealth enemy = other == null
            ? null
            : other.GetComponentInParent<EnemyHealth>();

        if (enemy == null ||
            (!other.CompareTag("Enemy") && !enemy.CompareTag("Enemy")) ||
            !enemy.isActiveAndEnabled ||
            enemy.CurrentHealth <= 0f)
        {
            return;
        }

        // The weapon selects one target before firing. Ignore other enemies
        // crossed by the projectile so the impact remains deterministic.
        if (targetInstanceId != 0 && enemy.GetInstanceID() != targetInstanceId)
            return;

        Impact(transform.position);
    }

    private void Impact(Vector2 impactPosition)
    {
        if (impacted)
            return;

        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        impacted = true;

        if (projectileBody != null)
            projectileBody.position = impactPosition;
        else
            transform.position = impactPosition;

        if (owner == null || owner.BloodAttackPrefab == null)
        {
            Debug.LogError("BloodProjectile cannot spawn a Blood vortex without its BloodWeapon owner.", this);
            Destroy(gameObject);
            return;
        }

        GameObject vortexObject = Instantiate(
            owner.BloodAttackPrefab,
            impactPosition,
            Quaternion.identity);

        BloodAttack vortex = vortexObject.GetComponent<BloodAttack>();
        if (vortex == null)
        {
            Debug.LogError("Blood vortex prefab is missing BloodAttack.", vortexObject);
            Destroy(vortexObject);
        }
        else
        {
            vortex.Initialize(owner);
            owner.RegisterAttack(vortexObject);
        }

        Destroy(gameObject);
    }

    private void StopImmediately()
    {
        initialized = false;
        impacted = true;
        if (projectileBody != null)
            projectileBody.linearVelocity = Vector2.zero;

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (owner != null)
            owner.UnregisterAttack(gameObject);
    }
}
