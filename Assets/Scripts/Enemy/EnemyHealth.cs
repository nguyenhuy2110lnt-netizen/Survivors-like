using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemyHealth : MonoBehaviour
{
    private const float EnemyDropLifetimeSeconds = 60f;

    [SerializeField] private EnemyData enemyData;

    [Header("Damage Text")]
    [SerializeField] private GameObject damageTextPrefab;

    private float maxHealth;
    private float healthMultiplier = 1f;
    private GameObject destroyEffect;
    private float experienceReward;
    private bool isDead;
    private bool isHealthInitialized;
    private Canvas damageCanvas;

    public float CurrentHealth { get; private set; }

    private void Start()
    {
        if (enemyData == null)
        {
            Debug.LogError("EnemyHealth is missing EnemyData.", this);
            return;
        }

        maxHealth = enemyData.maxHealth * healthMultiplier;
        destroyEffect = enemyData.destroyEffect;
        experienceReward = enemyData.experienceReward;
        CurrentHealth = maxHealth;
        isHealthInitialized = true;

        damageCanvas = FindFirstObjectByType<Canvas>();
    }

    public void ApplyHealthMultiplier(float multiplier)
    {
        healthMultiplier = Mathf.Max(0f, multiplier);

        if (!isHealthInitialized || enemyData == null)
            return;

        float healthRatio = maxHealth > 0f ? CurrentHealth / maxHealth : 1f;
        maxHealth = enemyData.maxHealth * healthMultiplier;
        CurrentHealth = maxHealth * Mathf.Clamp01(healthRatio);
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
    return;
        CurrentHealth -= damage;

        ShowDamage(damage);

        Debug.Log("Enemy HP: " + CurrentHealth);

       if (CurrentHealth <= 0f)
{
    Kill();
}
    }

    private void ShowDamage(float damage)
    {
        if (damageCanvas == null)
            return;

        GameObject damageObject = Instantiate(
            damageTextPrefab,
            damageCanvas.transform
        );

        Vector3 screenPosition = Camera.main.WorldToScreenPoint(
            transform.position + Vector3.up
        );

        damageObject.transform.position = screenPosition;

        DamageText damageText = damageObject.GetComponent<DamageText>();

        if (damageText != null)
        {
            damageText.Setup(damage);
        }
    }

    private void Die()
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
    public void Kill()
    {
        if (isDead)
            return;

        isDead = true;
        GameSfxPlayer.PlayEnemyDeath();
        DropItems();

        if (Player.Instance != null)
        {
            PlayerExperience playerExperience = Player.Instance.GetComponent<PlayerExperience>();
            if (playerExperience != null)
                playerExperience.AddExperience(experienceReward);
        }

        Die();
    }

    private void DropItems()
    {
        if (SceneManager.GetActiveScene().name != "GamePlay" || enemyData == null ||
            enemyData.dropItemTypes == null || enemyData.dropItemTypes.Length == 0)
            return;

        int validCount = 0;
        for (int i = 0; i < enemyData.dropItemTypes.Length; i++)
        {
            ToolData item = enemyData.dropItemTypes[i];
            if (IsValidEnemyDrop(item))
                validCount++;
        }

        if (validCount == 0)
            return;

        float dropChance = Mathf.Clamp(enemyData.dropChance, 0f, 100f);
        if (dropChance <= 0f ||
            (dropChance < 100f && Random.Range(0f, 100f) >= dropChance))
            return;

        int selectedIndex = Random.Range(0, validCount);
        ToolData selectedItem = null;
        for (int i = 0; i < enemyData.dropItemTypes.Length; i++)
        {
            ToolData item = enemyData.dropItemTypes[i];
            if (!IsValidEnemyDrop(item))
                continue;

            if (selectedIndex-- == 0)
            {
                selectedItem = item;
                break;
            }
        }

        if (selectedItem == null)
            return;

        int minimum = Mathf.Max(1, enemyData.minimumDropCount);
        int maximum = Mathf.Max(minimum, enemyData.maximumDropCount);
        int dropCount = Random.Range(minimum, maximum + 1);
        for (int i = 0; i < dropCount; i++)
            SpawnItemDrop(selectedItem, i, dropCount);
    }

    private static bool IsValidEnemyDrop(ToolData item)
    {
        // EnemyData is the drop allowlist. Materials, consumables, and farming
        // seeds can all use the shared WorldItem flow.
        return item != null &&
               (item.Category == ToolCategory.Material || item.Category == ToolCategory.Consumable ||
                item.Category == ToolCategory.Seed) &&
               !string.IsNullOrWhiteSpace(item.ItemId) &&
               !string.IsNullOrWhiteSpace(item.ItemName) &&
               item.WorldSprite != null &&
               item.WorldDropPrefab != null;
    }

    private void SpawnItemDrop(ToolData item, int index, int totalCount)
    {
        Vector2 origin = transform.position;
        Vector2 landingPosition = FindDropPosition(origin, index, totalCount);
        GameObject drop = Instantiate(item.WorldDropPrefab, landingPosition, Quaternion.identity);
        if (drop == null || !drop.TryGetComponent(out WorldItem worldItem) ||
            !worldItem.Initialize(item, 0.25f, EnemyDropLifetimeSeconds))
        {
            if (drop != null)
                Destroy(drop);
            Debug.LogWarning($"Could not create the enemy drop for '{item.ItemName}'.", this);
            return;
        }

        worldItem.PlayDropAnimation(origin + Vector2.up * 0.12f, 0.18f, 0.08f, 1, 0.04f, 0.08f);
        Player player = Player.Instance;
        if (player != null)
        {
            ItemPickupController pickup = player.GetComponent<ItemPickupController>();
            float pickupRadius = pickup != null ? pickup.PickupDetectionRadius : 1f;
            worldItem.RequireCollectorToLeaveBeforePickup(player.transform, pickupRadius);
        }
    }

    private Vector2 FindDropPosition(Vector2 origin, int itemIndex, int totalCount)
    {
        const float checkRadius = 0.16f;
        int startDirection = (itemIndex * 3) % 8;
        float radius = 0.48f + (itemIndex / 8) * 0.18f;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            int directionIndex = (startDirection + attempt) % 8;
            float angle = directionIndex * 45f * Mathf.Deg2Rad;
            Vector2 candidate = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(candidate, checkRadius);
            bool blocked = false;
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D overlap = overlaps[i];
                if (overlap == null || !overlap.enabled || overlap.isTrigger ||
                    overlap.transform.root == transform.root ||
                    overlap.GetComponentInParent<WorldItem>() != null)
                    continue;

                blocked = true;
                break;
            }

            if (!blocked)
                return candidate;
        }

        // The death position is still a better fallback than losing a configured drop.
        float fallbackAngle = (itemIndex % Mathf.Max(1, totalCount)) * 2.39996323f;
        return origin + new Vector2(Mathf.Cos(fallbackAngle), Mathf.Sin(fallbackAngle)) * radius;
    }
}
