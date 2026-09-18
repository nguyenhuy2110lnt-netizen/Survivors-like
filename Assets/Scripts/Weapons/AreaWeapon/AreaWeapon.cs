using UnityEngine;
using System.Collections.Generic;

public class AreaWeapon : MonoBehaviour
{
    [SerializeField] private float duration = 3f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float damageInterval = 0.5f;

    [Header("Scale Animation")]
    [SerializeField] private float scaleInTime = 0.3f;
    [SerializeField] private float scaleOutTime = 0.3f;

    private Dictionary<EnemyHealth, float> enemyTimers = new Dictionary<EnemyHealth, float>();

    private Vector3 targetScale;
    private float timer;

    private void Start()
    {
        targetScale = transform.localScale;
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        // Nhỏ → Lớn
        if (timer < scaleInTime)
        {
            float progress = timer / scaleInTime;

            transform.localScale = Vector3.Lerp(
                Vector3.zero,
                targetScale,
                progress
            );
        }
        // Giữ nguyên kích thước
        else if (timer < duration - scaleOutTime)
        {
            transform.localScale = targetScale;
        }
        // Lớn → Nhỏ
        else
        {
            float progress = (timer - (duration - scaleOutTime)) / scaleOutTime;

            transform.localScale = Vector3.Lerp(
                targetScale,
                Vector3.zero,
                progress
            );
        }

        // Hết thời gian
        if (timer >= duration)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy"))
            return;

        EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();

        if (enemyHealth == null)
            return;

        if (!enemyTimers.ContainsKey(enemyHealth))
        {
            enemyTimers.Add(enemyHealth, 0f);
        }

        enemyTimers[enemyHealth] -= Time.deltaTime;

        if (enemyTimers[enemyHealth] <= 0f)
        {
            enemyHealth.TakeDamage(damage);
            enemyTimers[enemyHealth] = damageInterval;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy"))
            return;

        EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();

        if (enemyHealth != null && enemyTimers.ContainsKey(enemyHealth))
        {
            enemyTimers.Remove(enemyHealth);
        }
    }
}