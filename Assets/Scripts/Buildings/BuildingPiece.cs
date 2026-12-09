using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BuildingInstance))]
public sealed class BuildingPiece : MonoBehaviour
{
    private const float SolidColliderWidthScale = 0.88f;
    private const float SolidColliderHeightScale = 0.78f;

    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private BoxCollider2D solidCollider;

    private BuildingData sourceData;
    private BuildingPartKind partKind;
    private Vector3Int cell;
    private int variantIndex;
    private bool manualVariant;
    private bool demolitionClaimed;
    private bool consumedMaterialsClaimedForRefund;
    private BuildingMaterialRequirement[] consumedMaterials = System.Array.Empty<BuildingMaterialRequirement>();

    public BuildingData SourceData => sourceData;
    public BuildingPartKind PartKind => partKind;
    public Vector3Int Cell => cell;
    public SpriteRenderer Visual => visual;
    public int VariantIndex => variantIndex;
    public bool HasManualVariant => manualVariant;

    public void RecordConsumedMaterials(IReadOnlyList<ToolData> materials, IReadOnlyList<int> amounts)
    {
        if (materials == null || amounts == null || materials.Count != amounts.Count)
        {
            Debug.LogError("BuildingPiece could not record consumed materials because the item and amount lists do not match.", this);
            return;
        }

        List<BuildingMaterialRequirement> records = new List<BuildingMaterialRequirement>(materials.Count);
        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i] != null && amounts[i] > 0)
                records.Add(new BuildingMaterialRequirement(materials[i], amounts[i]));
        }

        consumedMaterials = records.ToArray();
        consumedMaterialsClaimedForRefund = false;
    }

    public bool TryClaimConsumedMaterialsForRefund(out BuildingMaterialRequirement[] materials)
    {
        materials = System.Array.Empty<BuildingMaterialRequirement>();
        if (consumedMaterialsClaimedForRefund || consumedMaterials == null || consumedMaterials.Length == 0)
            return false;

        consumedMaterialsClaimedForRefund = true;
        materials = consumedMaterials;
        return true;
    }

    public bool TryClaimDemolition()
    {
        if (demolitionClaimed || !gameObject.activeInHierarchy)
            return false;

        demolitionClaimed = true;
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                colliders[i].enabled = false;
        }

        HouseDoorController door = GetComponentInChildren<HouseDoorController>(true);
        if (door != null)
            door.PrepareForRemoval();

        return true;
    }

    public void SetCell(Vector3Int mapCell)
    {
        cell = mapCell;
    }

    public void SetVariantSelection(int index, bool manuallySelected)
    {
        variantIndex = sourceData != null ? Mathf.Clamp(index, 0, sourceData.VariantCount - 1) : 0;
        manualVariant = manuallySelected;
        SetPlacementSprite(sourceData != null ? sourceData.GetPlacementSprite(variantIndex) : null);
    }

    public void DeactivateForReplacement()
    {
        gameObject.SetActive(false);
    }

    public void Configure(BuildingData data, Sprite sprite, Vector3Int mapCell, Vector2 cellSize, bool preview)
    {
        sourceData = data;
        partKind = data != null ? data.PartKind : BuildingPartKind.Wall;
        cell = mapCell;
        CacheReferences();

        if (visual != null)
        {
            visual.sprite = sprite;
            visual.color = Color.white;
            visual.enabled = sprite != null;
            bool renderOnGround = data != null && data.RenderOnGround;
            visual.sortingOrder = renderOnGround ? 3 : GetSortingOrder(partKind);
            visual.sortingLayerName = renderOnGround
                ? "Background"
                : (partKind == BuildingPartKind.Roof || partKind == BuildingPartKind.Other)
                ? "Objects"
                : "Background";
        }

        Vector2Int footprint = data != null && data.BlocksMovement
            ? GetColliderFootprint(data, sprite, cellSize)
            : Vector2Int.one;
        Vector2 colliderSize = new Vector2(
            Mathf.Max(0.05f, Mathf.Abs(cellSize.x) * footprint.x * SolidColliderWidthScale),
            Mathf.Max(0.05f, Mathf.Abs(cellSize.y) * footprint.y * SolidColliderHeightScale));

        // A window is a complete wall segment with a window drawn into it,
        // not a non-solid decoration layered over a separate wall.
        bool solid = BuildingPartRules.IsStructural(partKind) || (data != null && data.BlocksMovement);
        if (solidCollider != null)
        {
            solidCollider.isTrigger = false;
            solidCollider.size = colliderSize;
            solidCollider.offset = Vector2.zero;
            solidCollider.enabled = solid && !preview;
        }

        if (partKind == BuildingPartKind.Door && data != null)
        {
            BoxCollider2D doorwaySensor = GetOrAddSensorCollider();
            doorwaySensor.size = new Vector2(Mathf.Abs(cellSize.x) * 0.96f, Mathf.Abs(cellSize.y) * 0.68f);
            doorwaySensor.offset = new Vector2(0f, -Mathf.Abs(cellSize.y) * 0.16f);
            doorwaySensor.isTrigger = true;
            doorwaySensor.enabled = !preview;

            HouseDoorController door = GetComponent<HouseDoorController>();
            if (door == null)
                door = gameObject.AddComponent<HouseDoorController>();
            door.Configure(visual, solidCollider, doorwaySensor, data.DoorAnimationFrames,
                data.DoorFrameDuration, data.DoorInteractionRange, data.DoorInteractionPromptPrefab, preview);
            door.enabled = !preview;
        }
        else if (partKind == BuildingPartKind.Roof)
        {
            BoxCollider2D interiorSensor = GetOrAddSensorCollider();
            interiorSensor.size = new Vector2(Mathf.Abs(cellSize.x), Mathf.Abs(cellSize.y));
            interiorSensor.offset = Vector2.zero;
            interiorSensor.isTrigger = true;
            interiorSensor.enabled = !preview;

            HouseRoofController roof = GetComponent<HouseRoofController>();
            if (roof == null)
                roof = gameObject.AddComponent<HouseRoofController>();
            roof.Configure(cell, visual, interiorSensor);
            roof.enabled = !preview;
        }
        else
        {
            BoxCollider2D sensor = GetComponent<BoxCollider2D>();
            if (sensor != solidCollider && sensor != null)
                sensor.enabled = false;
        }

        BuildingInstance instance = GetComponent<BuildingInstance>();
        instance.RefreshPreviewComponents();
        if (preview)
            instance.PreparePlacementPreview();
    }

    public void SetPlacementSprite(Sprite sprite)
    {
        CacheReferences();
        if (visual != null)
            visual.sprite = sprite;
    }

    private void CacheReferences()
    {
        if (visual == null)
            visual = GetComponent<SpriteRenderer>();
        if (solidCollider == null)
        {
            BoxCollider2D[] colliders = GetComponents<BoxCollider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && !colliders[i].isTrigger)
                {
                    solidCollider = colliders[i];
                    break;
                }
            }
        }
    }

    private BoxCollider2D GetOrAddSensorCollider()
    {
        BoxCollider2D[] colliders = GetComponents<BoxCollider2D>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null && colliders[i] != solidCollider && colliders[i].isTrigger)
                return colliders[i];
        }

        return gameObject.AddComponent<BoxCollider2D>();
    }

    private static int GetSortingOrder(BuildingPartKind kind)
    {
        switch (kind)
        {
            case BuildingPartKind.Wall: return 4;
            case BuildingPartKind.Window: return 4;
            case BuildingPartKind.Door: return 5;
            case BuildingPartKind.Roof: return 1;
            case BuildingPartKind.Other: return 2;
            default: return 0;
        }
    }

    private static Vector2Int GetColliderFootprint(BuildingData data, Sprite sprite, Vector2 cellSize)
    {
        Vector2Int footprint = data != null ? data.PlacementSize : Vector2Int.one;
        if (data == null || sprite == null)
            return footprint;

        Vector3 prefabScale = data.BuildingPrefab != null
            ? data.BuildingPrefab.transform.localScale
            : Vector3.one;
        float cellWidth = Mathf.Max(0.0001f, Mathf.Abs(cellSize.x));
        float cellHeight = Mathf.Max(0.0001f, Mathf.Abs(cellSize.y));
        int spriteWidth = Mathf.Max(1, Mathf.CeilToInt(
            sprite.bounds.size.x * Mathf.Abs(prefabScale.x) / cellWidth - 0.001f));
        int spriteHeight = Mathf.Max(1, Mathf.CeilToInt(
            sprite.bounds.size.y * Mathf.Abs(prefabScale.y) / cellHeight - 0.001f));
        return new Vector2Int(Mathf.Max(footprint.x, spriteWidth), Mathf.Max(footprint.y, spriteHeight));
    }

}
