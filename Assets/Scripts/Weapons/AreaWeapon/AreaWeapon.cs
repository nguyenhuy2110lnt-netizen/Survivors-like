using UnityEngine;
using System.Collections.Generic;

public class AreaWeapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private AreaWeaponData areaWeaponData;

    public AreaWeaponData Data => areaWeaponData;

    private Dictionary<EnemyHealth, float> enemyTimers = new Dictionary<EnemyHealth, float>();

    private Vector3 targetScale;
    private float timer;
    private PlayerUpgradeStats upgradeStats;
    private PlayerHealth playerHealth;

    private void Start()
    {
        if (areaWeaponData == null)
        {
            Debug.LogError("AreaWeapon is missing AreaWeaponData.", this);
            enabled = false;
            return;
        }

        upgradeStats = Player.Instance == null
            ? null
            : Player.Instance.GetComponent<PlayerUpgradeStats>();
        playerHealth = GetComponentInParent<PlayerHealth>();

        float sizeMultiplier = upgradeStats == null
            ? 1f
            : upgradeStats.AreaSizeMultiplier;

        targetScale = transform.localScale * sizeMultiplier;
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        if (playerHealth != null && playerHealth.IsDead)
        {
            StopForPlayerDeath();
            return;
        }

        float duration = upgradeStats == null
            ? Mathf.Max(0.01f, areaWeaponData.duration)
            : upgradeStats.GetAreaDuration(areaWeaponData.duration);
        float scaleInTime = Mathf.Max(0f, areaWeaponData.scaleInTime);
        float scaleOutTime = Mathf.Clamp(
            areaWeaponData.scaleOutTime,
            0f,
            duration
        );

        timer += Time.deltaTime;

        // Nhỏ → Lớn
        if (scaleInTime > 0f && timer < scaleInTime)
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
        else if (scaleOutTime > 0f)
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
        if (Time.timeScale <= 0f)
            return;

        if (playerHealth != null && playerHealth.IsDead)
        {
            StopForPlayerDeath();
            return;
        }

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
            float damage = upgradeStats == null
                ? areaWeaponData.damage
                : upgradeStats.GetAreaDamage(areaWeaponData.damage);

            enemyHealth.TakeDamage(damage);
            enemyTimers[enemyHealth] = upgradeStats == null
                ? Mathf.Max(0.01f, areaWeaponData.damageInterval)
                : upgradeStats.GetAreaDamageInterval(areaWeaponData.damageInterval);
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

    public void StopForPlayerDeath()
    {
        enemyTimers.Clear();
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
