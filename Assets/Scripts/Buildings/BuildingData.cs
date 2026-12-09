using System;
using UnityEngine;

public enum BuildingPartKind
{
    Wall = 0,
    Window = 1,
    Floor = 2,
    Door = 3,
    Roof = 4,
    Other = 5
}

internal static class BuildingPartRules
{
    public static bool IsStructural(BuildingPartKind kind)
    {
        return kind == BuildingPartKind.Wall ||
               kind == BuildingPartKind.Window ||
               kind == BuildingPartKind.Door;
    }

    public static bool IsWallOrWindow(BuildingPartKind kind)
    {
        return kind == BuildingPartKind.Wall || kind == BuildingPartKind.Window;
    }

    public static bool IsReplaceableStructure(BuildingPartKind kind)
    {
        // A placed Door is an active interactive object and is not replaced by
        // another structure. Wall and Window variants may replace one another.
        return IsWallOrWindow(kind);
    }
}

[CreateAssetMenu(fileName = "BuildingData", menuName = "Building/Building Data")]
public sealed class BuildingData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string buildingId;
    [SerializeField] private string buildingName;
    [TextArea(2, 5)]
    [SerializeField] private string description;
    [SerializeField] private Sprite buildingIcon;
    [SerializeField] private GameObject buildingPrefab;

    [Header("Roof Visibility")]
    [Tooltip("Fade this piece with an adjacent connected roof. Enable for roof accessories such as Building 26's chimney.")]
    [SerializeField] private bool fadeWithConnectedRoof;

    [Header("Modular Part")]
    [SerializeField] private BuildingPartKind partKind;
    [Tooltip("Wall and roof variants are cycled with the mouse wheel while placing. The order is explicit and never randomized.")]
    [SerializeField] private Sprite[] spriteVariants = Array.Empty<Sprite>();
    [Tooltip("Door frames in visual order, starting closed and ending open. Closing plays the frames in reverse.")]
    [SerializeField] private Sprite[] doorAnimationFrames = Array.Empty<Sprite>();
    [SerializeField, Min(0.01f)] private float doorFrameDuration = 0.11f;
    [SerializeField, Min(0f)] private float doorInteractionRange = 1.5f;
    [SerializeField] private DoorInteractionPrompt doorInteractionPromptPrefab;

    [Header("Placement")]
    [SerializeField] private Vector2Int placementSize = Vector2Int.one;
    [SerializeField] private bool requireWalkableGround = true;
    [SerializeField] private bool requireWallSurface;
    [SerializeField] private bool allowOnFarmCells;
    [SerializeField] private bool avoidBlockingColliders = true;
    [Tooltip("Enable a solid collider for placed furniture that should block the player.")]
    [SerializeField] private bool blocksMovement;
    [Tooltip("Render this decoration on the ground, underneath the player.")]
    [SerializeField] private bool renderOnGround;

    [Header("Crafting Requirements")]
    [SerializeField] private BuildingMaterialRequirement[] craftingRequirements =
        Array.Empty<BuildingMaterialRequirement>();

    public string BuildingId => buildingId;
    public string BuildingName => buildingName;
    public string Description => description;
    public Sprite BuildingIcon => buildingIcon;
    public GameObject BuildingPrefab => buildingPrefab;
    public bool FadeWithConnectedRoof => fadeWithConnectedRoof;
    public BuildingPartKind PartKind => partKind;
    public Sprite[] SpriteVariants => spriteVariants ?? Array.Empty<Sprite>();
    public Sprite[] DoorAnimationFrames => doorAnimationFrames ?? Array.Empty<Sprite>();
    public float DoorFrameDuration => Mathf.Max(0.01f, doorFrameDuration);
    public float DoorInteractionRange => Mathf.Max(0f, doorInteractionRange);
    public DoorInteractionPrompt DoorInteractionPromptPrefab => doorInteractionPromptPrefab;
    public Vector2Int PlacementSize => new Vector2Int(Mathf.Max(1, placementSize.x), Mathf.Max(1, placementSize.y));
    public bool RequireWalkableGround => requireWalkableGround;
    public bool RequireWallSurface => requireWallSurface;
    public bool AllowOnFarmCells => allowOnFarmCells;
    public bool AvoidBlockingColliders => avoidBlockingColliders;
    public bool BlocksMovement => blocksMovement;
    public bool RenderOnGround => renderOnGround;
    public BuildingMaterialRequirement[] CraftingRequirements => craftingRequirements ?? Array.Empty<BuildingMaterialRequirement>();
    public int VariantCount => SpriteVariants.Length > 0 ? SpriteVariants.Length : 1;

    public Sprite GetPlacementSprite(int variantIndex)
    {
        Sprite[] variants = SpriteVariants;
        if (variants.Length == 0)
            return buildingIcon;

        int index = ((variantIndex % variants.Length) + variants.Length) % variants.Length;
        return variants[index];
    }

    public bool IsValid => !string.IsNullOrWhiteSpace(buildingId) &&
                           !string.IsNullOrWhiteSpace(buildingName) &&
                           buildingIcon != null && buildingPrefab != null &&
                           GetPlacementSprite(0) != null &&
                           placementSize.x > 0 && placementSize.y > 0 &&
                           (partKind != BuildingPartKind.Door || HasValidDoorFrames());

    private bool HasValidDoorFrames()
    {
        Sprite[] frames = DoorAnimationFrames;
        return frames.Length == 3 && frames[0] != null && frames[1] != null && frames[2] != null &&
               GetPlacementSprite(0) == frames[0];
    }

    private void OnValidate()
    {
        placementSize.x = Mathf.Max(1, placementSize.x);
        placementSize.y = Mathf.Max(1, placementSize.y);
        doorFrameDuration = Mathf.Max(0.01f, doorFrameDuration);
        doorInteractionRange = Mathf.Max(0f, doorInteractionRange);
        if (craftingRequirements == null)
            craftingRequirements = Array.Empty<BuildingMaterialRequirement>();
        if (spriteVariants == null)
            spriteVariants = Array.Empty<Sprite>();
        if (doorAnimationFrames == null)
            doorAnimationFrames = Array.Empty<Sprite>();
    }
}

[Serializable]
public struct BuildingMaterialRequirement
{
    [Tooltip("Preferred item reference. MaterialName remains for existing assets that still use the legacy name field.")]
    [SerializeField] private ToolData materialData;
    [SerializeField] private string materialName;
    [SerializeField, Min(0)] private int requiredAmount;

    public ToolData MaterialData => materialData;
    public string MaterialName => materialName;
    public string DisplayName => !string.IsNullOrWhiteSpace(materialName)
        ? materialName
        : materialData != null ? materialData.ItemName : string.Empty;
    public int RequiredAmount => Mathf.Max(0, requiredAmount);

    public BuildingMaterialRequirement(ToolData data, int amount)
    {
        materialData = data;
        materialName = data != null ? data.ItemName : string.Empty;
        requiredAmount = Mathf.Max(0, amount);
    }

    public BuildingMaterialRequirement(string name, int amount)
    {
        materialData = null;
        materialName = name;
        requiredAmount = Mathf.Max(0, amount);
    }
}
