using System.Collections.Generic;
using UnityEngine;

public class BloodAttack : MonoBehaviour
{
    [SerializeField] private BloodWeaponData bloodWeaponData;
    [SerializeField] private Animator animator;
    [SerializeField] private CircleCollider2D attackCollider;
    [SerializeField] private LayerMask enemyLayer;

    private readonly Dictionary<EnemyHealth, float> damageTimers =
        new Dictionary<EnemyHealth, float>();
    private readonly HashSet<EnemyHealth> enemiesInArea =
        new HashSet<EnemyHealth>();

    private BloodWeapon owner;
    private float damage;
    private float damageInterval;
    private float duration;
    private float radius;
    private float pullStrength;
    private float minimumDistance;
    private float activeTimer;
    private float endTimer;
    private bool loopStarted;
    private bool ending;
    private bool startStateAvailable;
    private bool endStateAvailable;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (attackCollider == null)
            attackCollider = GetComponent<CircleCollider2D>();

        if (attackCollider != null)
            attackCollider.isTrigger = true;
    }

    public void Initialize(BloodWeapon bloodWeapon)
    {
        owner = bloodWeapon;

        if (owner != null)
            bloodWeaponData = owner.Data;

        if (bloodWeaponData == null)
        {
            Debug.LogError("BloodAttack is missing BloodWeaponData.", this);
            enabled = false;
            return;
        }

        damage = owner == null ? bloodWeaponData.damage : owner.Damage;
        damageInterval = owner == null
            ? Mathf.Max(0.01f, bloodWeaponData.damageInterval)
            : owner.DamageInterval;
        duration = owner == null
            ? Mathf.Max(0.01f, bloodWeaponData.duration)
            : owner.Duration;
        radius = owner == null
            ? Mathf.Max(0.01f, bloodWeaponData.radius)
            : owner.Radius;
        pullStrength = owner == null
            ? Mathf.Max(0f, bloodWeaponData.pullStrength)
            : owner.PullStrength;
        minimumDistance = owner == null
            ? Mathf.Max(0.01f, bloodWeaponData.minimumDistance)
            : owner.MinimumDistance;

        if (attackCollider != null)
        {
            attackCollider.isTrigger = true;
            attackCollider.radius = 0.5f;
        }

        // BloodCircle is authored as a one-world-unit sprite, so match its
        // diameter to the runtime attack radius.
        transform.localScale = Vector3.one * radius * 2f;

        activeTimer = 0f;
        endTimer = 0f;
        loopStarted = false;
        ending = false;
        startStateAvailable = HasState("BloodStart");
        endStateAvailable = false;

        PlayState("BloodStart");
    }

    private void Update()
    {
        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        if (ending)
        {
            endTimer += Time.deltaTime;
            bool endAnimationFinished = endStateAvailable &&
                                        animator != null &&
                                        animator.GetCurrentAnimatorStateInfo(0).IsName("BloodEnd") &&
                                        animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f;
            bool fallbackFinished = !endStateAvailable &&
                                     endTimer >= GetEndAnimationDuration();

            if (endAnimationFinished || fallbackFinished)
                Destroy(gameObject);

            return;
        }

        activeTimer += Time.deltaTime;

        bool startAnimationFinished = startStateAvailable &&
                                      animator != null &&
                                      animator.GetCurrentAnimatorStateInfo(0).IsName("BloodStart") &&
                                      animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f;
        bool fallbackStartFinished = !startStateAvailable &&
                                     activeTimer >= GetStartAnimationDuration();

        if (!loopStarted && (startAnimationFinished || fallbackStartFinished))
        {
            loopStarted = true;
            PlayState("BloodLoop");
        }

        if (activeTimer >= duration)
            BeginEnding();
    }

    private void FixedUpdate()
    {
        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        if (ending || pullStrength <= 0f || enemiesInArea.Count == 0)
            return;

        List<EnemyHealth> invalidEnemies = null;

        foreach (EnemyHealth enemy in enemiesInArea)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.CurrentHealth <= 0f)
            {
                invalidEnemies ??= new List<EnemyHealth>();
                invalidEnemies.Add(enemy);
                continue;
            }

            Vector2 toCenter = (Vector2)transform.position -
                               (Vector2)enemy.transform.position;
            float distance = toCenter.magnitude;

            if (distance <= minimumDistance)
                continue;

            Rigidbody2D enemyBody = enemy.GetComponent<Rigidbody2D>();
            if (enemyBody == null)
                enemyBody = enemy.GetComponentInParent<Rigidbody2D>();

            if (enemyBody != null)
            {
                Vector2 pullVelocity = toCenter.normalized * pullStrength;
                enemyBody.linearVelocity = Vector2.MoveTowards(
                    enemyBody.linearVelocity,
                    enemyBody.linearVelocity + pullVelocity,
                    pullStrength * Time.fixedDeltaTime);
            }
        }

        if (invalidEnemies == null)
            return;

        foreach (EnemyHealth enemy in invalidEnemies)
        {
            enemiesInArea.Remove(enemy);
            damageTimers.Remove(enemy);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        RegisterEnemy(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (Time.timeScale <= 0f)
            return;

        if (owner != null && !owner.IsOwnerAlive)
        {
            StopImmediately();
            return;
        }

        EnemyHealth enemy = RegisterEnemy(other);
        if (enemy == null || ending)
            return;

        float timer = damageTimers[enemy] - Time.deltaTime;
        if (timer > 0f)
        {
            damageTimers[enemy] = timer;
            return;
        }

        if (enemy.CurrentHealth > 0f && enemy.isActiveAndEnabled)
            enemy.TakeDamage(damage);

        damageTimers[enemy] = damageInterval;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        EnemyHealth enemy = GetEnemy(other);
        if (enemy == null)
            return;

        enemiesInArea.Remove(enemy);
        damageTimers.Remove(enemy);
    }

    private EnemyHealth RegisterEnemy(Collider2D other)
    {
        EnemyHealth enemy = GetEnemy(other);
        if (enemy == null)
            return null;

        enemiesInArea.Add(enemy);
        if (!damageTimers.ContainsKey(enemy))
            damageTimers.Add(enemy, 0f);

        return enemy;
    }

    private EnemyHealth GetEnemy(Collider2D other)
    {
        if (other == null)
            return null;

        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null ||
            (!other.CompareTag("Enemy") && !enemy.CompareTag("Enemy")))
            return null;

        int enemyLayerIndex = enemy.gameObject.layer;
        if (enemyLayer.value != 0 &&
            (enemyLayer.value & (1 << enemyLayerIndex)) == 0 &&
            (enemyLayer.value & (1 << other.gameObject.layer)) == 0)
        {
            return null;
        }

        return enemy == null || enemy.CurrentHealth <= 0f ? null : enemy;
    }

    private void StopImmediately()
    {
        damageTimers.Clear();
        enemiesInArea.Clear();
        if (attackCollider != null)
            attackCollider.enabled = false;

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (owner != null)
            owner.UnregisterAttack(gameObject);
    }

    private void BeginEnding()
    {
        if (ending)
            return;

        ending = true;
        endTimer = 0f;
        enemiesInArea.Clear();
        damageTimers.Clear();
        endStateAvailable = HasState("BloodEnd");
        PlayState("BloodEnd");
    }

    private void PlayState(string stateName)
    {
        if (!HasState(stateName))
            return;

        animator.Play(stateName, 0, 0f);
    }

    private bool HasState(string stateName)
    {
        return animator != null &&
               animator.HasState(0, Animator.StringToHash(stateName));
    }

    private float GetStartAnimationDuration()
    {
        return bloodWeaponData == null
            ? 0f
            : Mathf.Max(0f, bloodWeaponData.startAnimationDuration);
    }

    private float GetEndAnimationDuration()
    {
        return bloodWeaponData == null
            ? 0f
            : Mathf.Max(0f, bloodWeaponData.endAnimationDuration);
    }
}
