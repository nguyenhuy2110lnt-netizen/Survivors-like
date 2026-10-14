using UnityEngine;

[CreateAssetMenu(fileName = "ToolData", menuName = "Farming/Tool Data")]
public sealed class ToolData : ScriptableObject
{
    [SerializeField] private string toolName;
    [TextArea(2, 5)]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;

    public string ToolName => toolName;
    public string Description => description;
    public Sprite Icon => icon;
}
