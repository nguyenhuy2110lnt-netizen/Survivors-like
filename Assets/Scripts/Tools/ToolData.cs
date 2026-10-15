using UnityEngine;

public enum ToolCategory
{
    Tool,
    Material,
    Consumable,
    Miscellaneous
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
}
