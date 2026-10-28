using UnityEngine;

public enum ToolCategory
{
    Tool,
    Material,
    Consumable,
    Miscellaneous,
    Seed
}

public enum TemporaryBuffStat
{
    None,
    AttackDamage,
    MovementSpeed
}

[CreateAssetMenu(fileName = "ItemData", menuName = "Farming/Item Data")]
public sealed class ToolData : ScriptableObject
{
    [SerializeField] private string itemId;
    [SerializeField] private string toolName;
    [TextArea(2, 5)]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private Sprite worldSprite;
    [SerializeField] private ToolCategory category = ToolCategory.Tool;
    [SerializeField] private bool isStackable;
    [SerializeField, Min(1)] private int maximumStackSize = 1;
    [SerializeField] private bool canBeDropped = true;
    [SerializeField] private GameObject worldDropPrefab;

    [Header("Consumable Effects")]
    [SerializeField, Min(0f)] private float healthRestoreAmount;

    [Header("Temporary Gameplay Buff")]
    [SerializeField] private TemporaryBuffStat temporaryBuffStat;
    [SerializeField, Min(0f)] private float temporaryBuffPercent;
    [SerializeField, Min(0.1f)] private float temporaryBuffDuration = 10f;

    public string ItemId => itemId;
    public string ToolName => toolName;
    public string ItemName => toolName;
    public string Description => description;
    public Sprite Icon => icon;
    public Sprite WorldSprite => worldSprite != null ? worldSprite : icon;
    public ToolCategory Category => category;
    public bool IsStackable => isStackable;
    public int MaximumStackSize => Mathf.Max(1, maximumStackSize);
    public bool CanBeDropped => canBeDropped;
    public GameObject WorldDropPrefab => worldDropPrefab;
    public float HealthRestoreAmount => Mathf.Max(0f, healthRestoreAmount);
    public TemporaryBuffStat TemporaryBuffStat => temporaryBuffStat;
    public float TemporaryBuffPercent => Mathf.Max(0f, temporaryBuffPercent);
    public float TemporaryBuffDuration => Mathf.Max(0.1f, temporaryBuffDuration);
    public bool HasTemporaryStatBuff => category == ToolCategory.Consumable &&
        temporaryBuffStat != TemporaryBuffStat.None && temporaryBuffPercent > 0f &&
        temporaryBuffDuration >= 0.1f;
    public bool HasConsumableEffect => category == ToolCategory.Consumable &&
        (HealthRestoreAmount > 0f || HasTemporaryStatBuff);
}
