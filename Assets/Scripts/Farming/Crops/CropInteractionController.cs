using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class CropInteractionController : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    [Header("Scene References")]
    [SerializeField] private Player player;
    [SerializeField] private ToolHotbarManager hotbar;
    [SerializeField] private FarmSoilManager soilManager;
    [SerializeField] private CropManager cropManager;
    [SerializeField] private ItemDropController itemDropController;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private ToolData wateringCanTool;
    [SerializeField] private CropData[] cropTypes = System.Array.Empty<CropData>();

    [Header("Interaction")]
    [SerializeField, Min(0f)] private float plantingRange = 1.5f;
    [SerializeField, Min(0f)] private float harvestRange = 1.5f;
    [SerializeField, Min(0f)] private float wateringRange = 1.5f;
    [SerializeField] private bool debugLogging;

    private readonly List<WorldItem> pendingRewards = new List<WorldItem>(4);

    private void Awake()
    {
        ResolvePlayerReference();
    }

    private void OnDisable()
    {
        soilManager?.SetPlantingPreviewVisible(false);
        soilManager?.ClearHoverPreview();
    }

    private void Update()
    {
        if (player == null || player != Player.Instance)
            ResolvePlayerReference();

        if (SceneManager.GetActiveScene().name != FarmSceneName || player == null || hotbar == null ||
            soilManager == null || cropManager == null)
        {
            soilManager?.SetPlantingPreviewVisible(false);
            return;
        }

        CropData selectedCrop = FindCropForSeed(hotbar.SelectedTool);
        bool canShowPlantPreview = selectedCrop != null && !hotbar.IsDragging && !hotbar.InteractionLocked;
        soilManager.SetPlantingPreviewVisible(canShowPlantPreview);

        Mouse mouse = Mouse.current;
        PlayerState currentState = player.StateMachine != null ? player.StateMachine.CurrentState : null;
        bool toolActionActive = currentState == player.HoeState || currentState == player.AxeState ||
                                currentState == player.WaterState;
        if (mouse == null || hotbar.IsDragging || hotbar.InteractionLocked || toolActionActive ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) ||
            !TryGetMouseCell(mouse.position.ReadValue(), out Vector3Int cell))
        {
            if (selectedCrop != null)
                soilManager.ClearHoverPreview();
            return;
        }

        bool canPlant = selectedCrop != null && IsWithinRange(cell, plantingRange) && cropManager.CanPlant(selectedCrop, cell);
        if (selectedCrop != null)
            soilManager.ShowPlantHoverPreview(cell, canPlant);

        if (!mouse.leftButton.wasPressedThisFrame)
            return;

        // Resolve the occupied cell first. Immature crops reject harvesting and
        // remain occupied, so the same click cannot plant over them.
        if (cropManager.TryGetCrop(cell, out CropInstance crop))
        {
            if (wateringCanTool != null && hotbar.SelectedTool == wateringCanTool)
            {
                if (crop.NeedsWater && IsWithinRange(cell, wateringRange))
                    TryStartWatering(crop);
                return;
            }

            if (IsWithinRange(cell, harvestRange))
                TryHarvest(crop);
            return;
        }

        if (wateringCanTool != null && hotbar.SelectedTool == wateringCanTool)
            return;
        if (selectedCrop == null)
            return;
        if (!FarmSkillAccess.RequireLearned(FarmSkillIds.Farming))
            return;
        if (canPlant)
            TryPlant(selectedCrop, cell);
    }

    private void TryPlant(CropData cropData, Vector3Int cell)
    {
        ToolData seed = hotbar.SelectedTool;
        int selectedSlot = hotbar.SelectedSlotIndex;
        if (seed == null || cropData == null || cropData.SeedItemData != seed ||
            !cropManager.TryPlant(cropData, cell, out CropInstance crop))
            return;

        // The item is consumed only after the crop prefab initialized and was
        // registered successfully. Main-thread execution keeps this operation atomic.
        if (!hotbar.TryRemoveAt(selectedSlot, out ToolData removed) || removed != seed)
        {
            cropManager.CancelPlant(crop);
            return;
        }

        GameSfxPlayer.PlaySeedPlant();

        if (debugLogging)
            Debug.Log($"Planted {cropData.CropName} at {crop.PlantedCell}.", crop);
        soilManager.ClearHoverPreview();
    }

    private void ResolvePlayerReference()
    {
        Player currentPlayer = Player.Instance;
        if (currentPlayer != null)
        {
            player = currentPlayer;
            return;
        }

        if (player == null)
            player = GetComponent<Player>();
    }

    private void TryHarvest(CropInstance crop)
    {
        if (crop == null || !crop.IsReadyToHarvest || crop.IsHarvested ||
            crop.Data == null || crop.Data.HarvestItemData == null || itemDropController == null)
            return;

        pendingRewards.Clear();
        string cropName = crop.Data.CropName;
        int quantity = crop.Data.HarvestQuantity;
        Vector2 origin = crop.transform.position;
        for (int i = 0; i < quantity; i++)
        {
            Vector2 offset = quantity == 1 ? Vector2.zero : new Vector2((i % 3 - 1) * 0.12f, (i / 3) * 0.12f);
            if (!itemDropController.TryCreateRewardAt(crop.Data.HarvestItemData, origin + offset, out WorldItem reward))
            {
                DiscardPendingRewards();
                if (debugLogging)
                    Debug.LogWarning($"Could not create the {cropName} harvest reward; the crop remains available.", this);
                return;
            }

            pendingRewards.Add(reward);
        }

        if (!cropManager.TryCompleteHarvest(crop))
        {
            DiscardPendingRewards();
            return;
        }

        pendingRewards.Clear();
        GameSfxPlayer.PlayHarvest();

        if (debugLogging)
            Debug.Log($"Harvested {cropName} x{quantity}.", this);
    }

    private void TryStartWatering(CropInstance crop)
    {
        if (crop == null || !crop.NeedsWater || wateringCanTool == null ||
            hotbar == null || hotbar.SelectedTool != wateringCanTool || player == null)
            return;

        hotbar.SetInteractionLocked(true);
        if (!player.TryStartWater(crop, hotbar, wateringCanTool))
            hotbar.SetInteractionLocked(false);
    }

    private void DiscardPendingRewards()
    {
        for (int i = 0; i < pendingRewards.Count; i++)
        {
            if (pendingRewards[i] != null)
                pendingRewards[i].Discard();
        }
        pendingRewards.Clear();
    }

    private CropData FindCropForSeed(ToolData selectedItem)
    {
        if (selectedItem == null || cropTypes == null)
            return null;

        for (int i = 0; i < cropTypes.Length; i++)
        {
            CropData crop = cropTypes[i];
            if (crop != null && crop.IsValid && crop.SeedItemData == selectedItem)
                return crop;
        }

        return null;
    }

    private bool IsWithinRange(Vector3Int cell, float range)
    {
        return Vector2.Distance(player.transform.position, soilManager.GetCellCenterWorld(cell)) <= range;
    }

    private bool TryGetMouseCell(Vector2 screenPosition, out Vector3Int cell)
    {
        if (gameplayCamera != null && soilManager.GroundObjects != null)
        {
            Ray ray = gameplayCamera.ScreenPointToRay(screenPosition);
            float groundZ = soilManager.GroundObjects.transform.position.z;
            Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, groundZ));
            if (plane.Raycast(ray, out float distance))
            {
                cell = soilManager.WorldToCell(ray.GetPoint(distance));
                return true;
            }
        }

        cell = default;
        return false;
    }
}
