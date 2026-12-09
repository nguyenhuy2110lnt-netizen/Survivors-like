using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public sealed class BuildingPlacementController : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    [Header("Scene References")]
    [SerializeField] private Player player;
    [SerializeField] private ToolHotbarManager hotbar;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private Grid mapGrid;
    [SerializeField] private Tilemap walkableGroundTilemap;
    [SerializeField] private Tilemap blockedTilemap;
    [SerializeField] private Tilemap protectedFarmTilemap;
    [SerializeField] private Tilemap tilledSoilTilemap;
    [SerializeField] private Tilemap buildingFloorTilemap;
    [SerializeField] private CropManager cropManager;
    [SerializeField, Range(0f, 100f)] private float demolitionRefundPercentage = 100f;

    [Header("Placement Preview")]
    [SerializeField] private LayerMask blockingLayers = -1;
    [SerializeField, Range(0f, 0.45f)] private float footprintInset = 0.08f;
    [SerializeField, Range(0f, 1f)] private float previewAlpha = 0.5f;
    [SerializeField] private Color validPreviewColor = new Color(0.62f, 1f, 0.62f, 1f);
    [SerializeField] private Color invalidPreviewColor = new Color(1f, 0.55f, 0.55f, 1f);
    [SerializeField] private Color insufficientMaterialsPreviewColor = Color.red;
    [SerializeField] private bool returnToNormalAfterPlacement;
    [SerializeField] private bool logPlacementDiagnostics;

    private BuildingData selectedBuilding;
    private GameObject previewObject;
    private BuildingInstance previewInstance;
    private BuildingPiece previewPart;
    private Vector3 previewPosition;
    private Vector3Int previewCell;
    private int selectedVariant;
    private bool manualVariantSelection;
    private bool hasPreviewCell;
    private bool suppressPreviewAtCommittedCell;
    private Vector3Int committedPlacementCell;
    private bool isPlacing;
    private bool previousHotbarLock;
    private Tile runtimeFloorTile;
    private bool hasLastDiagnostic;
    private Vector3Int lastDiagnosticCell;
    private bool lastDiagnosticValid;
    private string lastDiagnosticReason;
    private readonly HashSet<Vector3Int> consumedFloorCells = new HashSet<Vector3Int>();

    public static BuildingPlacementController Instance { get; private set; }
    public static bool PlacementModeActive => Instance != null && Instance.isPlacing;

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name != FarmSceneName)
        {
            enabled = false;
            return;
        }

        if (Instance != null && Instance != this)
        {
            Debug.LogError("A second BuildingPlacementController is active in the Famer scene.", this);
            enabled = false;
            return;
        }

        Instance = this;
        ResolvePlayerReference();
        ResolveBuildingFloorTilemap();
        EnsureRuntimeFloorTile();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != FarmSceneName)
        {
            if (isPlacing)
                CancelPlacement();
            return;
        }

        if (player == null || player != Player.Instance)
            ResolvePlayerReference();

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.middleButton.wasPressedThisFrame && !isPlacing && !PointerIsOverUI() &&
            (hotbar == null || !hotbar.IsDragging))
            TryDemolishAt(mouse.position.ReadValue());

        if (!isPlacing)
            return;

        // A destroyed or misconfigured preview used to be dereferenced below,
        // producing the reported Update NullReferenceException.
        if (previewObject == null || previewPart == null || previewInstance == null || selectedBuilding == null)
        {
            Debug.LogWarning("Building placement was cancelled because its preview or selected data is missing.", this);
            CancelPlacement();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
            (mouse != null && mouse.rightButton.wasPressedThisFrame))
        {
            CancelPlacement();
            return;
        }

        if (mouse == null)
        {
            SetPreviewActive(false);
            return;
        }

        if (PointerIsOverUI())
        {
            if (mouse.leftButton.wasPressedThisFrame)
                LogPlacementDiagnostic($"Left-click received at screen position {mouse.position.ReadValue()} but ignored because the pointer is over UI.");
            SetPreviewActive(false);
            return;
        }

        UpdateVariantFromScroll(mouse);

        if (!TryGetAnchor(mouse.position.ReadValue(), out Vector3Int anchorCell, out previewPosition))
        {
            if (mouse.leftButton.wasPressedThisFrame)
                LogPlacementDiagnostic($"Left-click received at screen position {mouse.position.ReadValue()}, but it could not be converted to a map cell (camera='{(gameplayCamera != null ? gameplayCamera.name : "<missing>")}', BackGround='{(walkableGroundTilemap != null ? walkableGroundTilemap.name : "<missing>")}').");
            suppressPreviewAtCommittedCell = false;
            SetPreviewActive(false);
            return;
        }

        if (suppressPreviewAtCommittedCell && anchorCell != committedPlacementCell)
            suppressPreviewAtCommittedCell = false;

        // In repeat-placement mode, keep the confirmed piece unobscured while
        // the cursor remains on its cell. The ghost returns as soon as the
        // cursor moves to another cell, with no Door-specific confirmation path.
        if (suppressPreviewAtCommittedCell)
        {
            previewCell = anchorCell;
            previewObject.transform.position = previewPosition;
            previewPart.SetCell(anchorCell);
            SetPreviewActive(false);
            return;
        }

        if (!hasPreviewCell || anchorCell != previewCell)
        {
            hasPreviewCell = true;
            manualVariantSelection = false;
            selectedVariant = BuildingPartRules.IsWallOrWindow(selectedBuilding.PartKind)
                ? GetConnectedWallVariant(anchorCell)
                : 0;
            previewPart.SetVariantSelection(selectedVariant, false);
        }

        previewCell = anchorCell;
        previewObject.transform.position = previewPosition;
        previewPart.SetCell(anchorCell);
        SetPreviewActive(true);

        bool positionValid = TryValidatePlacement(anchorCell, selectedBuilding, out string rejectionReason);
        bool materialsAvailable = TryGetBuildingMaterialCosts(selectedBuilding, out _, out _, false);
        bool valid = positionValid && materialsAvailable;
        Color previewTint = !materialsAvailable
            ? insufficientMaterialsPreviewColor
            : positionValid ? validPreviewColor : invalidPreviewColor;
        previewInstance.SetPlacementPreviewTint(previewTint, previewAlpha);
        string validationReason = !positionValid && !materialsAvailable
            ? $"{rejectionReason}; required materials are missing or invalid"
            : !positionValid ? rejectionReason
            : materialsAvailable ? string.Empty : "required materials are missing or invalid";
        ReportPlacementValidation(anchorCell, valid, validationReason, mouse.position.ReadValue());
        if (mouse.leftButton.wasPressedThisFrame)
        {
            LogPlacementDiagnostic(valid
                ? $"Left-click received at screen position {mouse.position.ReadValue()} for '{selectedBuilding.BuildingName}' at cell {anchorCell}; confirmation will run."
                : $"Left-click received at screen position {mouse.position.ReadValue()} for '{selectedBuilding.BuildingName}' at cell {anchorCell}, but validation rejected it: {validationReason}.");
            if (valid)
            {
                string confirmedBuildingName = selectedBuilding.BuildingName;
                bool placed = ConfirmPlacement();
                LogPlacementDiagnostic($"ConfirmPlacement returned {placed} for '{confirmedBuildingName}' at cell {anchorCell}.");
            }
            else if (positionValid && !materialsAvailable)
            {
                GameSfxPlayer.PlayInsufficientMaterials();
            }
        }
    }

    private void OnDisable()
    {
        CancelPlacement();
    }

    private void OnDestroy()
    {
        CancelPlacement();
        if (runtimeFloorTile != null)
            Destroy(runtimeFloorTile);
        if (Instance == this)
            Instance = null;
    }

    private void ResolvePlayerReference()
    {
        if (Player.Instance != null)
        {
            player = Player.Instance;
            return;
        }

        if (player == null)
            player = Object.FindFirstObjectByType<Player>();
    }

    public bool BeginPlacement(BuildingData data)
    {
        if (logPlacementDiagnostics)
        {
            string dataName = data != null ? data.BuildingName : "<null>";
            string category = data != null ? data.PartKind.ToString() : "<unknown>";
            Debug.Log($"[Building Placement] Request received for '{dataName}' ({category}).", this);
        }

        ResolvePlayerReference();

        if (!enabled)
            return RejectBeginPlacement("controller is disabled");
        if (isPlacing)
            return RejectBeginPlacement("another placement is already active");
        if (data == null)
            return RejectBeginPlacement("selected BuildingData is missing");
        if (!data.IsValid)
            return RejectBeginPlacement($"BuildingData '{data.name}' is invalid (prefab, sprite, footprint, or Door animation frames are missing)");
        if (SceneManager.GetActiveScene().name != FarmSceneName)
            return RejectBeginPlacement($"active scene is '{SceneManager.GetActiveScene().name}', expected '{FarmSceneName}'");
        if (player == null)
            return RejectBeginPlacement("Player reference is missing");
        if (hotbar == null)
            return RejectBeginPlacement("ToolHotbarManager reference is missing");
        if (hotbar.InteractionLocked)
            return RejectBeginPlacement("Hotbar interaction is already locked");
        if (player.InputHandler != null && player.InputHandler.IsMovementSuppressed)
            return RejectBeginPlacement("Player movement is already suppressed");
        if (player.StateMachine != null && player.StateMachine.CurrentState == player.HoeState)
            return RejectBeginPlacement("Player is performing a Hoe action");
        if (!FarmSkillAccess.RequireLearned(FarmSkillIds.Building))
            return false;

        if (logPlacementDiagnostics)
        {
            Sprite placementSprite = data.GetPlacementSprite(0);
            LogPlacementDiagnostic($"Selected BuildingData '{data.name}' (instance {data.GetInstanceID()}, name '{data.BuildingName}', kind {data.PartKind}, footprint {data.PlacementSize}, sprite '{(placementSprite != null ? placementSprite.name : "<none>")}', prefab '{(data.BuildingPrefab != null ? data.BuildingPrefab.name : "<missing>")}', walkableRequired={data.RequireWalkableGround}, avoidColliders={data.AvoidBlockingColliders}).");
        }

        if (data.PartKind == BuildingPartKind.Floor)
        {
            ResolveBuildingFloorTilemap();
            EnsureRuntimeFloorTile();
            if (buildingFloorTilemap == null || runtimeFloorTile == null)
            {
                Debug.LogWarning("Wooden floor placement needs the Famer scene's BuildingFloorTilemap reference.", this);
                return false;
            }
        }

        if (!TryCreatePreview(data, out GameObject createdPreview, out BuildingPiece part,
                out BuildingInstance instance))
            return false;

        previewObject = createdPreview;
        previewPart = part;
        previewInstance = instance;
        selectedBuilding = data;
        selectedVariant = 0;
        manualVariantSelection = false;
        hasPreviewCell = false;
        suppressPreviewAtCommittedCell = false;
        hasLastDiagnostic = false;
        previewObject.name = $"{data.BuildingName} (Placement Preview)";
        previewObject.SetActive(false);
        previousHotbarLock = hotbar.InteractionLocked;
        isPlacing = true;
        hotbar.SetInteractionLocked(true);

        LogPlacementDiagnostic($"Preview started for '{data.BuildingName}' ({data.PartKind}); sprite '{data.GetPlacementSprite(0).name}', prefab '{data.BuildingPrefab.name}'.");

        return true;
    }

    public void CancelPlacement()
    {
        if (previewObject != null)
        {
            previewObject.SetActive(false);
            Destroy(previewObject);
        }
        previewObject = null;
        previewInstance = null;
        previewPart = null;

        if (!isPlacing)
            return;

        isPlacing = false;
        selectedBuilding = null;
        selectedVariant = 0;
        manualVariantSelection = false;
        hasPreviewCell = false;
        suppressPreviewAtCommittedCell = false;
        hasLastDiagnostic = false;
        if (hotbar != null)
            hotbar.SetInteractionLocked(previousHotbarLock);
    }

    private bool TryCreatePreview(
        BuildingData data,
        out GameObject created,
        out BuildingPiece part,
        out BuildingInstance instance)
    {
        created = null;
        part = null;
        instance = null;

        if (!TryInstantiateBuildingObject(data, Vector3.zero, Quaternion.identity, out created))
            return false;

        part = created.GetComponent<BuildingPiece>();
        instance = created.GetComponent<BuildingInstance>();
        if (part == null || instance == null)
        {
            Debug.LogWarning($"Building prefab '{data.BuildingPrefab.name}' must contain BuildingPiece and BuildingInstance components.", data);
            Destroy(created);
            created = null;
            part = null;
            instance = null;
            return false;
        }

        // Keep the preview inactive while it is configured so its colliders and
        // any future gameplay components cannot run before preview mode disables them.
        created.SetActive(false);
        Vector2 cellSize = GetCellSize();
        part.Configure(data, data.GetPlacementSprite(0), default, cellSize, true);
        if (data.PartKind == BuildingPartKind.Floor)
            ConfigureFloorPreviewSorting(part);
        return true;
    }

    private bool TryInstantiateBuildingObject(
        BuildingData data,
        Vector3 position,
        Quaternion rotation,
        out GameObject instance)
    {
        instance = null;
        Object source = data != null ? data.BuildingPrefab as Object : null;
        GameObject prefab = source as GameObject;
        if (prefab == null)
        {
            string sourceType = source != null ? source.GetType().Name : "missing";
            Debug.LogWarning($"Building data '{(data != null ? data.name : "<null>")}' must reference a GameObject prefab (resolved type: {sourceType}).", this);
            return false;
        }

        // Validate the source prefab before cloning. Calling the generic
        // Instantiate<T> overload here previously threw InvalidCastException
        // when Unity still held an incompatible/stale serialized object wrapper.
        if (prefab.GetComponent<BuildingPiece>() == null || prefab.GetComponent<BuildingInstance>() == null)
        {
            Debug.LogWarning($"Building prefab '{prefab.name}' must contain BuildingPiece and BuildingInstance components.", prefab);
            return false;
        }

        Object clone = Object.Instantiate((Object)prefab, position, rotation);
        instance = clone as GameObject;
        if (instance == null)
        {
            if (clone != null)
                Destroy(clone);
            Debug.LogWarning($"Building prefab '{prefab.name}' did not instantiate as a GameObject.", this);
            return false;
        }

        if (instance.GetComponent<BuildingPiece>() == null || instance.GetComponent<BuildingInstance>() == null)
        {
            Destroy(instance);
            instance = null;
            Debug.LogWarning($"Building prefab '{prefab.name}' instance is missing its modular building components.", this);
            return false;
        }

        return true;
    }

    private bool ConfirmPlacement()
    {
        if (selectedBuilding == null || previewObject == null || previewPart == null)
        {
            LogPlacementDiagnostic($"ConfirmPlacement aborted: selectedDataMissing={selectedBuilding == null}, previewObjectMissing={previewObject == null}, previewPartMissing={previewPart == null}.");
            CancelPlacement();
            return false;
        }

        BuildingData dataBeingPlaced = selectedBuilding;
        Vector3Int cellBeingPlaced = previewCell;
        Sprite expectedSprite = dataBeingPlaced.GetPlacementSprite(selectedVariant);
        LogPlacementDiagnostic($"ConfirmPlacement started for '{dataBeingPlaced.BuildingName}' at cell {cellBeingPlaced}, world position {previewPosition}, variant {selectedVariant}, sprite '{(expectedSprite != null ? expectedSprite.name : "<none>")}', previewActive={previewObject.activeInHierarchy}.");

        if (!TryValidatePlacement(cellBeingPlaced, dataBeingPlaced, out string placementFailure))
        {
            LogPlacementDiagnostic($"ConfirmPlacement rejected '{dataBeingPlaced.BuildingName}' at cell {cellBeingPlaced}: {placementFailure}.");
            return false;
        }

        if (!TryGetBuildingMaterialCosts(dataBeingPlaced, out List<ToolData> materialItems,
                out List<int> materialAmounts))
            return false;

        if (selectedBuilding.PartKind == BuildingPartKind.Floor)
        {
            if (runtimeFloorTile == null || buildingFloorTilemap == null)
            {
                Debug.LogWarning("Floor placement was cancelled because the runtime floor tile or BuildingFloorTilemap is missing.", this);
                return false;
            }

            TileBase previousTile = buildingFloorTilemap.GetTile(previewCell);
            Sprite previousRuntimeFloorSprite = runtimeFloorTile.sprite;
            runtimeFloorTile.sprite = selectedBuilding.GetPlacementSprite(selectedVariant);
            buildingFloorTilemap.SetTile(previewCell, runtimeFloorTile);
            if (buildingFloorTilemap.GetTile(previewCell) != runtimeFloorTile)
            {
                RestoreFloorTile(previewCell, previousTile, previousRuntimeFloorSprite);
                Debug.LogWarning("Floor placement was cancelled because the BuildingFloorTilemap did not accept the tile.", this);
                return false;
            }

            if (!TryConsumeBuildingMaterials(materialItems, materialAmounts))
            {
                RestoreFloorTile(previewCell, previousTile, previousRuntimeFloorSprite);
                return false;
            }
            consumedFloorCells.Add(previewCell);
        }
        else
        {
            // Capture a replaceable Wall/Window before creating the new part.
            // Doors use this same structure placement path, but an existing Door
            // is never replaced because it owns interaction and collision state.
            BuildingPiece replacedStructure = BuildingPartRules.IsStructural(selectedBuilding.PartKind)
                ? FindReplaceableStructureAt(previewCell)
                : null;

            if (!TryInstantiateBuildingObject(selectedBuilding, previewPosition, Quaternion.identity, out GameObject placedObject))
            {
                LogPlacementDiagnostic($"Placement confirmation could not instantiate '{dataBeingPlaced.BuildingName}'. See the prefab validation warning above.");
                return false;
            }

            BuildingPiece placedPart = placedObject.GetComponent<BuildingPiece>();
            BuildingInstance placedInstance = placedObject.GetComponent<BuildingInstance>();
            if (placedPart == null || placedInstance == null)
            {
                if (placedObject != null)
                    Destroy(placedObject);
                Debug.LogWarning("The selected BuildingData prefab is missing its modular BuildingPiece components.", this);
                return false;
            }

            placedPart.Configure(selectedBuilding, selectedBuilding.GetPlacementSprite(selectedVariant),
                previewCell, GetCellSize(), false);
            placedPart.SetVariantSelection(selectedVariant, manualVariantSelection);
            placedObject.name = $"{selectedBuilding.BuildingName} [{previewCell.x},{previewCell.y}]";

            if (!TryConsumeBuildingMaterials(materialItems, materialAmounts))
            {
                placedObject.SetActive(false);
                Destroy(placedObject);
                return false;
            }
            placedPart.RecordConsumedMaterials(materialItems, materialAmounts);

            // Keep the old piece active until the replacement was configured
            // successfully; the captured reference cannot point at the new part.
            if (replacedStructure != null && replacedStructure != placedPart)
                replacedStructure.DeactivateForReplacement();

            if (BuildingPartRules.IsStructural(selectedBuilding.PartKind))
                RefreshAutomaticWallVariants();

            LogPlacementDiagnostic($"Spawned '{placedObject.name}' at world position {placedObject.transform.position}; active={placedObject.activeInHierarchy}, sprite='{(placedPart.Visual != null && placedPart.Visual.sprite != null ? placedPart.Visual.sprite.name : "<none>")}', rendererEnabled={(placedPart.Visual != null && placedPart.Visual.enabled)}, alpha={(placedPart.Visual != null ? placedPart.Visual.color.a : 0f):0.##}, sortingLayer='{(placedPart.Visual != null ? placedPart.Visual.sortingLayerName : "<none>")}', order={(placedPart.Visual != null ? placedPart.Visual.sortingOrder : 0)}.");
        }

        LogPlacementDiagnostic($"Placement completed for '{dataBeingPlaced.BuildingName}' at cell {cellBeingPlaced} using sprite '{(expectedSprite != null ? expectedSprite.name : "<none>")}'.");

        GameSfxPlayer.PlayBuildingPlace();

        // All placeable parts follow the same one-shot/repeat placement policy.
        if (returnToNormalAfterPlacement)
        {
            CancelPlacement();
            return true;
        }

        committedPlacementCell = cellBeingPlaced;
        suppressPreviewAtCommittedCell = true;
        previewObject.SetActive(false);
        return true;
    }

    private bool TryGetBuildingMaterialCosts(BuildingData data, out List<ToolData> materialItems,
        out List<int> materialAmounts, bool reportFailures = true)
    {
        materialItems = new List<ToolData>();
        materialAmounts = new List<int>();
        if (data == null)
        {
            if (reportFailures)
                Debug.LogError("Building placement was rejected because its BuildingData is missing.", this);
            return false;
        }

        Dictionary<string, int> itemIndexById = new Dictionary<string, int>();
        BuildingMaterialRequirement[] requirements = data.CraftingRequirements;
        for (int i = 0; i < requirements.Length; i++)
        {
            BuildingMaterialRequirement requirement = requirements[i];
            int requiredAmount = requirement.RequiredAmount;
            if (requiredAmount <= 0)
                continue;

            ToolData material = requirement.MaterialData;
            if (material == null || string.IsNullOrWhiteSpace(material.ItemId) ||
                material.Category != ToolCategory.Material)
            {
                if (reportFailures)
                    Debug.LogError($"Cannot place '{data.BuildingName}': requirement {i + 1} needs a valid ToolData categorized as Material with a non-empty ItemId.", data);
                return false;
            }

            if (itemIndexById.TryGetValue(material.ItemId, out int existingIndex))
            {
                long combinedAmount = (long)materialAmounts[existingIndex] + requiredAmount;
                if (combinedAmount > int.MaxValue)
                {
                    if (reportFailures)
                        Debug.LogError($"Cannot place '{data.BuildingName}': the combined requirement for '{material.ItemName}' is too large.", data);
                    return false;
                }
                materialAmounts[existingIndex] = (int)combinedAmount;
            }
            else
            {
                itemIndexById.Add(material.ItemId, materialItems.Count);
                materialItems.Add(material);
                materialAmounts.Add(requiredAmount);
            }
        }

        if (materialItems.Count == 0)
            return true;

        if (hotbar == null)
            hotbar = Object.FindFirstObjectByType<ToolHotbarManager>();
        if (hotbar == null)
        {
            if (reportFailures)
                Debug.LogError($"Cannot place '{data.BuildingName}': the player's ToolHotbarManager is unavailable.", data);
            return false;
        }

        for (int i = 0; i < materialItems.Count; i++)
        {
            int ownedAmount = hotbar.CountItems(materialItems[i]);
            if (ownedAmount < materialAmounts[i])
            {
                if (reportFailures)
                {
                    GameSfxPlayer.PlayInsufficientMaterials();
                    Debug.LogWarning($"Cannot place '{data.BuildingName}': not enough {materialItems[i].ItemName} ({ownedAmount}/{materialAmounts[i]}).", data);
                }
                return false;
            }
        }

        return true;
    }

    private bool TryConsumeBuildingMaterials(List<ToolData> materialItems, List<int> materialAmounts)
    {
        if (materialItems == null || materialAmounts == null || materialItems.Count == 0)
            return true;

        if (hotbar == null)
            hotbar = Object.FindFirstObjectByType<ToolHotbarManager>();
        if (hotbar != null && hotbar.TryConsumeItems(materialItems, materialAmounts))
            return true;

        GameSfxPlayer.PlayInsufficientMaterials();
        Debug.LogWarning("Building placement was cancelled because the required materials could not be consumed from the inventory.", this);
        return false;
    }

    private void RestoreFloorTile(Vector3Int cell, TileBase previousTile, Sprite previousRuntimeFloorSprite)
    {
        if (previousTile == runtimeFloorTile && runtimeFloorTile != null)
            runtimeFloorTile.sprite = previousRuntimeFloorSprite;
        buildingFloorTilemap?.SetTile(cell, previousTile);
    }

    private void UpdateVariantFromScroll(Mouse mouse)
    {
        if (selectedBuilding == null || selectedBuilding.VariantCount <= 1)
            return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) < 0.01f)
            return;

        int direction = scroll > 0f ? 1 : -1;
        selectedVariant = (selectedVariant + direction + selectedBuilding.VariantCount) % selectedBuilding.VariantCount;
        manualVariantSelection = true;
        previewPart.SetVariantSelection(selectedVariant, true);
    }

    private bool TryGetAnchor(Vector2 screenPosition, out Vector3Int anchorCell, out Vector3 worldPosition)
    {
        anchorCell = default;
        worldPosition = default;
        if (gameplayCamera == null || walkableGroundTilemap == null)
            return false;

        Ray ray = gameplayCamera.ScreenPointToRay(screenPosition);
        float groundZ = walkableGroundTilemap.transform.position.z;
        Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, groundZ));
        if (!plane.Raycast(ray, out float distance))
            return false;

        anchorCell = walkableGroundTilemap.WorldToCell(ray.GetPoint(distance));
        worldPosition = walkableGroundTilemap.GetCellCenterWorld(anchorCell);
        return true;
    }

    private bool TryValidatePlacement(Vector3Int anchorCell, BuildingData data, out string reason)
    {
        reason = string.Empty;
        if (data == null || walkableGroundTilemap == null)
        {
            reason = data == null ? "selected BuildingData is missing" : "BackGround walkable Tilemap is missing";
            return false;
        }

        Vector2Int size = GetFootprintSize(data, selectedVariant);
        int firstX = anchorCell.x - size.x / 2;
        int firstY = anchorCell.y - size.y / 2;
        Vector2 cellSize = GetCellSize();
        Vector2 overlapSize = new Vector2(
            Mathf.Max(0.05f, cellSize.x * (1f - footprintInset)),
            Mathf.Max(0.05f, cellSize.y * (1f - footprintInset)));

        Physics2D.SyncTransforms();
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector3Int cell = new Vector3Int(firstX + x, firstY + y, anchorCell.z);

                if (data.PartKind == BuildingPartKind.Floor &&
                    (buildingFloorTilemap == null || buildingFloorTilemap.HasTile(cell)))
                {
                    reason = buildingFloorTilemap == null ? "BuildingFloorTilemap is missing" : $"floor already occupies cell {cell}";
                    return false;
                }

                if (data.RequireWallSurface &&
                    !HasPartAt(cell, BuildingPartKind.Wall) &&
                    !HasPartAt(cell, BuildingPartKind.Window))
                {
                    reason = $"cell {cell} has no wall or window to attach this decoration to";
                    return false;
                }

                // A Door is a single interactive structure. It shares the
                // Wall/Window footprint checks, but never replaces another Door.
                if (BuildingPartRules.IsStructural(data.PartKind) &&
                    HasPartAt(cell, BuildingPartKind.Door))
                {
                    reason = $"a Door already occupies structure cell {cell}";
                    return false;
                }

                if ((data.PartKind == BuildingPartKind.Roof || data.PartKind == BuildingPartKind.Other) &&
                    HasPartAt(cell, data.PartKind))
                {
                    reason = $"a {data.PartKind} piece already occupies cell {cell}";
                    return false;
                }

                // Background is the scene's walkable land source. Water is an
                // all-map overlay and must never be used as a placement blocker.
                // Structural parts, including Doors, may use placed wooden
                // floor as their support surface when BackGround is absent.
                bool isWalkableSurface = walkableGroundTilemap.HasTile(cell) ||
                                         (BuildingPartRules.IsStructural(data.PartKind) &&
                                          buildingFloorTilemap != null && buildingFloorTilemap.HasTile(cell));
                if (data.RequireWalkableGround && !isWalkableSurface)
                {
                    reason = $"cell {cell} has no BackGround tile or structural wooden floor";
                    return false;
                }

                if (blockedTilemap != null && blockedTilemap.HasTile(cell))
                {
                    reason = $"Block Tilemap marks cell {cell} as an obstacle";
                    return false;
                }

                if (!data.AllowOnFarmCells &&
                    ((protectedFarmTilemap != null && protectedFarmTilemap.HasTile(cell)) ||
                     (tilledSoilTilemap != null && tilledSoilTilemap.HasTile(cell)) ||
                     (cropManager != null && cropManager.HasCrop(cell))))
                {
                    reason = $"cell {cell} contains protected farm soil, tilled soil, or a crop";
                    return false;
                }

                if (data.AvoidBlockingColliders && HasBlockingOverlap(
                        walkableGroundTilemap.GetCellCenterWorld(cell), overlapSize, data.PartKind, cell,
                        data.RequireWallSurface,
                        out string colliderReason))
                {
                    reason = colliderReason;
                    return false;
                }
            }
        }

        return true;
    }

    private bool HasBlockingOverlap(
        Vector2 center,
        Vector2 size,
        BuildingPartKind requestedKind,
        Vector3Int cell,
        bool mayOverlapWall,
        out string reason)
    {
        reason = string.Empty;
        Collider2D[] overlaps = Physics2D.OverlapBoxAll(center, size, 0f, blockingLayers.value);
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider2D collider = overlaps[i];
            // A preview is an editable visualization, never a world obstacle.
            // Ignore every collider under this exact preview root, including
            // Door sensors and colliders added by child components.
            if (collider != null && IsInActivePreviewHierarchy(collider.transform))
                continue;
            if (collider == null || collider.isTrigger)
                continue;

            if (player != null && collider.GetComponentInParent<Player>() == player)
            {
                reason = $"overlaps the Player's solid collider '{collider.name}' at cell {cell}";
                return true;
            }

            // Tilemap collision is already validated from the scene's Block
            // Tilemap; walkable and farm tilemap colliders should not block every
            // cell merely because their art fills the ground.
            if (collider.GetComponentInParent<Tilemap>() != null)
                continue;

            BuildingPiece piece = collider.GetComponentInParent<BuildingPiece>();
            if (piece != null)
            {
                if (IsPlacementPreviewPiece(piece))
                    continue;

                // Floors and roofs are independent layers and may overlap the
                // structure. Their own Tilemap/part occupancy checks still
                // prevent duplicates on the same layer.
                if (requestedKind == BuildingPartKind.Floor || requestedKind == BuildingPartKind.Roof)
                    continue;

                if (BuildingPartRules.IsStructural(requestedKind) &&
                    BuildingPartRules.IsReplaceableStructure(piece.PartKind) && piece.Cell == cell)
                    continue;
                if (mayOverlapWall && BuildingPartRules.IsWallOrWindow(piece.PartKind) && piece.Cell == cell)
                    continue;
                reason = $"overlaps '{piece.name}' ({piece.PartKind}) at cell {piece.Cell}";
                return true;
            }

            BuildingInstance buildingInstance = collider.GetComponentInParent<BuildingInstance>();
            if (buildingInstance != null)
            {
                if (IsInActivePreviewHierarchy(buildingInstance.transform))
                    continue;
                if (requestedKind == BuildingPartKind.Floor || requestedKind == BuildingPartKind.Roof)
                    continue;
                reason = $"overlaps BuildingInstance '{buildingInstance.name}'";
                return true;
            }

            reason = $"overlaps solid collider '{collider.name}' on layer '{LayerMask.LayerToName(collider.gameObject.layer)}'";
            return true;
        }
        return false;
    }

    private bool HasStructureAt(Vector3Int cell)
    {
        return FindStructureAt(cell) != null;
    }

    private BuildingPiece FindStructureAt(Vector3Int cell)
    {
        BuildingPiece[] pieces = Object.FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] != null && !IsPlacementPreviewPiece(pieces[i]) &&
                BuildingPartRules.IsStructural(pieces[i].PartKind) && pieces[i].Cell == cell)
                return pieces[i];
        }
        return null;
    }

    private BuildingPiece FindReplaceableStructureAt(Vector3Int cell)
    {
        BuildingPiece[] pieces = Object.FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] != null && !IsPlacementPreviewPiece(pieces[i]) &&
                BuildingPartRules.IsReplaceableStructure(pieces[i].PartKind) && pieces[i].Cell == cell)
                return pieces[i];
        }
        return null;
    }

    private bool TryDemolishAt(Vector2 screenPosition)
    {
        if (!TryGetAnchor(screenPosition, out Vector3Int clickedCell, out _))
            return false;

        BuildingPiece target = FindDemolitionPieceAt(clickedCell);
        if (target != null)
        {
            BuildingData data = target.SourceData;
            BuildingPartKind kind = target.PartKind;
            Vector3 refundPosition = target.transform.position;
            if (!target.TryClaimDemolition())
                return false;
            target.TryClaimConsumedMaterialsForRefund(out BuildingMaterialRequirement[] consumedMaterials);

            target.gameObject.SetActive(false);
            Destroy(target.gameObject);
            GameSfxPlayer.PlayBuildingDemolish();
            if (BuildingPartRules.IsStructural(kind))
                RefreshAutomaticWallVariants();
            RefundBuildingMaterials(data, consumedMaterials, refundPosition);
            return true;
        }

        // BuildingFloorTilemap is the only Tilemap demolition target. The
        // original farm, water, and ground Tilemaps are never modified here.
        if (buildingFloorTilemap != null && buildingFloorTilemap.HasTile(clickedCell))
        {
            Sprite floorSprite = buildingFloorTilemap.GetSprite(clickedCell);
            BuildingData floorData = FindFloorData(floorSprite);
            Vector3 refundPosition = buildingFloorTilemap.GetCellCenterWorld(clickedCell);
            bool materialsWereConsumed = consumedFloorCells.Remove(clickedCell);
            buildingFloorTilemap.SetTile(clickedCell, null);
            GameSfxPlayer.PlayBuildingDemolish();
            if (materialsWereConsumed)
                RefundBuildingMaterials(floorData,
                    floorData != null ? floorData.CraftingRequirements : null, refundPosition);
            return true;
        }

        return false;
    }

    private BuildingPiece FindDemolitionPieceAt(Vector3Int clickedCell)
    {
        BuildingPiece[] pieces = Object.FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        BuildingPiece best = null;
        int bestPriority = int.MaxValue;
        float bestDistance = float.PositiveInfinity;
        Vector3 clickedCenter = walkableGroundTilemap.GetCellCenterWorld(clickedCell);

        for (int i = 0; i < pieces.Length; i++)
        {
            BuildingPiece piece = pieces[i];
            if (piece == null || IsPlacementPreviewPiece(piece) || !piece.gameObject.activeInHierarchy ||
                piece.SourceData == null || !PieceFootprintContainsCell(piece, clickedCell))
                continue;

            int priority = GetDemolitionPriority(piece.PartKind);
            float distance = ((Vector2)piece.transform.position - (Vector2)clickedCenter).sqrMagnitude;
            if (priority < bestPriority || (priority == bestPriority && distance < bestDistance))
            {
                best = piece;
                bestPriority = priority;
                bestDistance = distance;
            }
        }

        return best;
    }

    private bool PieceFootprintContainsCell(BuildingPiece piece, Vector3Int candidateCell)
    {
        BuildingData data = piece.SourceData;
        Vector2Int size = GetFootprintSize(data, piece.VariantIndex);
        Vector3Int anchor = piece.Cell;
        int firstX = anchor.x - size.x / 2;
        int firstY = anchor.y - size.y / 2;
        return candidateCell.z == anchor.z &&
               candidateCell.x >= firstX && candidateCell.x < firstX + size.x &&
               candidateCell.y >= firstY && candidateCell.y < firstY + size.y;
    }

    private static int GetDemolitionPriority(BuildingPartKind kind)
    {
        switch (kind)
        {
            case BuildingPartKind.Roof: return 0;
            case BuildingPartKind.Door:
            case BuildingPartKind.Wall:
            case BuildingPartKind.Window: return 1;
            case BuildingPartKind.Floor: return 3;
            default: return 2;
        }
    }

    private BuildingData FindFloorData(Sprite sprite)
    {
        if (sprite == null)
            return null;

        BuildingData[] dataAssets = Resources.FindObjectsOfTypeAll<BuildingData>();
        for (int i = 0; i < dataAssets.Length; i++)
        {
            BuildingData data = dataAssets[i];
            if (data == null || data.PartKind != BuildingPartKind.Floor)
                continue;

            for (int variant = 0; variant < data.VariantCount; variant++)
            {
                if (data.GetPlacementSprite(variant) == sprite)
                    return data;
            }
        }

        return null;
    }

    private void RefundBuildingMaterials(BuildingData data, BuildingMaterialRequirement[] consumedRequirements,
        Vector3 worldPosition)
    {
        if (data == null || consumedRequirements == null || demolitionRefundPercentage <= 0f)
            return;

        ItemDropController dropController = Object.FindFirstObjectByType<ItemDropController>();
        int dropIndex = 0;
        for (int i = 0; i < consumedRequirements.Length; i++)
        {
            BuildingMaterialRequirement requirement = consumedRequirements[i];
            int amount = Mathf.FloorToInt(requirement.RequiredAmount * demolitionRefundPercentage / 100f);
            if (amount <= 0)
                continue;

            ToolData material = requirement.MaterialData;
            if (material == null)
            {
                Debug.LogWarning($"Demolition could not refund {amount} {requirement.DisplayName}: its consumed ToolData reference is missing.", data);
                continue;
            }

            if (material.Category != ToolCategory.Material)
            {
                Debug.LogWarning($"Demolition could not refund {amount} {material.ItemName}: the assigned ToolData is not categorized as Material.", data);
                continue;
            }

            for (int itemIndex = 0; itemIndex < amount; itemIndex++)
            {
                if (dropController == null ||
                    !dropController.TryCreateRewardNear(material, worldPosition, dropIndex++, out _))
                {
                    Debug.LogWarning($"Demolition could not create the {material.ItemName} WorldItem refund at a safe location near the building.", data);
                }
            }
        }
    }

    private bool HasPartAt(Vector3Int cell, BuildingPartKind kind)
    {
        BuildingPiece[] pieces = Object.FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
        {
            // The preview is a BuildingPiece too. Counting it here made every
            // door, roof, and other-part preview invalid at its own cell.
            if (pieces[i] != null && !IsPlacementPreviewPiece(pieces[i]) &&
                pieces[i].PartKind == kind && pieces[i].Cell == cell)
                return true;
        }
        return false;
    }

    private Vector2 GetCellSize()
    {
        Vector3 size = mapGrid != null ? mapGrid.cellSize :
            (walkableGroundTilemap != null ? walkableGroundTilemap.cellSize : Vector3.one);
        return new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
    }

    private bool IsInActivePreviewHierarchy(Transform candidate)
    {
        return previewObject != null && previewObject.activeInHierarchy && candidate != null &&
               (candidate == previewObject.transform || candidate.IsChildOf(previewObject.transform));
    }

    private bool IsPlacementPreviewPiece(BuildingPiece piece)
    {
        return piece == null || piece == previewPart || IsInActivePreviewHierarchy(piece.transform);
    }

    private Vector2Int GetFootprintSize(BuildingData data, int variantIndex)
    {
        Vector2Int configuredSize = data != null ? data.PlacementSize : Vector2Int.one;
        if (data == null)
            return configuredSize;

        Sprite sprite = data.GetPlacementSprite(variantIndex);
        if (sprite == null)
            return configuredSize;

        Vector2 cellSize = GetCellSize();
        Vector3 gridScale = mapGrid != null ? mapGrid.transform.lossyScale : Vector3.one;
        Vector3 prefabScale = data.BuildingPrefab != null ? data.BuildingPrefab.transform.localScale : Vector3.one;
        float worldCellWidth = Mathf.Max(0.0001f, cellSize.x * Mathf.Abs(gridScale.x));
        float worldCellHeight = Mathf.Max(0.0001f, cellSize.y * Mathf.Abs(gridScale.y));
        float worldSpriteWidth = sprite.bounds.size.x * Mathf.Abs(prefabScale.x);
        float worldSpriteHeight = sprite.bounds.size.y * Mathf.Abs(prefabScale.y);

        int spriteWidthCells = Mathf.Max(1, Mathf.CeilToInt(worldSpriteWidth / worldCellWidth - 0.001f));
        int spriteHeightCells = Mathf.Max(1, Mathf.CeilToInt(worldSpriteHeight / worldCellHeight - 0.001f));
        return new Vector2Int(
            Mathf.Max(configuredSize.x, spriteWidthCells),
            Mathf.Max(configuredSize.y, spriteHeightCells));
    }

    private void ResolveBuildingFloorTilemap()
    {
        if (buildingFloorTilemap != null)
            return;

        GameObject floorObject = GameObject.Find("Map/BuildingFloorTilemap");
        if (floorObject != null)
            buildingFloorTilemap = floorObject.GetComponent<Tilemap>();
    }

    private void ConfigureFloorPreviewSorting(BuildingPiece part)
    {
        if (part == null || part.Visual == null || buildingFloorTilemap == null)
            return;

        TilemapRenderer floorRenderer = buildingFloorTilemap.GetComponent<TilemapRenderer>();
        if (floorRenderer == null)
            return;

        // The floor preview is a SpriteRenderer while placed floors are drawn
        // by BuildingFloorTilemap. Match that Tilemap's sorting layer and draw
        // one order above it so the transparent preview remains visible over
        // BackGround and other existing ground art.
        part.Visual.sortingLayerID = floorRenderer.sortingLayerID;
        part.Visual.sortingOrder = floorRenderer.sortingOrder + 1;
    }

    private void EnsureRuntimeFloorTile()
    {
        if (runtimeFloorTile != null || buildingFloorTilemap == null)
            return;

        runtimeFloorTile = ScriptableObject.CreateInstance<Tile>();
        runtimeFloorTile.name = "Runtime Wooden House Floor Tile";
    }

    private int GetConnectedWallVariant(Vector3Int cell)
    {
        bool north = HasStructureAt(cell + Vector3Int.up);
        bool east = HasStructureAt(cell + Vector3Int.right);
        bool south = HasStructureAt(cell + Vector3Int.down);
        bool west = HasStructureAt(cell + Vector3Int.left);

        // The eight sprites form the perimeter positions around the floor
        // sprite: top-left, top, top-right, left, right, bottom-left, bottom,
        // bottom-right. Interior floor cells disambiguate the straight sides.
        if (east && south) return 0;
        if (west && south) return 2;
        if (east && north) return 5;
        if (west && north) return 7;
        if (east && west)
        {
            if (HasFloorAt(cell + Vector3Int.down)) return 1;
            if (HasFloorAt(cell + Vector3Int.up)) return 6;
            return 1;
        }
        if (north && south)
        {
            if (HasFloorAt(cell + Vector3Int.right)) return 3;
            if (HasFloorAt(cell + Vector3Int.left)) return 4;
            return 3;
        }
        if (east || west)
        {
            if (HasFloorAt(cell + Vector3Int.up)) return 6;
            return 1;
        }
        if (north || south)
        {
            if (HasFloorAt(cell + Vector3Int.left)) return 4;
            return 3;
        }
        return 1;
    }

    private bool HasFloorAt(Vector3Int cell)
    {
        return buildingFloorTilemap != null && buildingFloorTilemap.HasTile(cell);
    }

    private void RefreshAutomaticWallVariants()
    {
        BuildingPiece[] pieces = Object.FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
        {
            BuildingPiece piece = pieces[i];
            if (piece == null || IsPlacementPreviewPiece(piece) || !BuildingPartRules.IsWallOrWindow(piece.PartKind) ||
                piece.HasManualVariant || piece.SourceData == null)
                continue;

            piece.SetVariantSelection(GetConnectedWallVariant(piece.Cell), false);
        }
    }

    private bool PointerIsOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void ReportPlacementValidation(Vector3Int cell, bool valid, string reason, Vector2 screenPosition)
    {
        if (!logPlacementDiagnostics)
            return;

        if (hasLastDiagnostic && cell == lastDiagnosticCell && valid == lastDiagnosticValid &&
            string.Equals(reason, lastDiagnosticReason, System.StringComparison.Ordinal))
            return;

        string result = valid ? "valid" : $"rejected: {reason}";
        string spriteName = previewPart != null && previewPart.Visual != null && previewPart.Visual.sprite != null
            ? previewPart.Visual.sprite.name
            : "<none>";
        Debug.Log($"[Building Placement] data='{selectedBuilding.name}' ('{selectedBuilding.BuildingName}', {selectedBuilding.PartKind}); screen={screenPosition}; cell={cell}; world={previewPosition}; preview='{(previewObject != null ? previewObject.name : "<missing>")}' active={(previewObject != null && previewObject.activeInHierarchy)}; previewSprite='{spriteName}'; {result}.", this);
        hasLastDiagnostic = true;
        lastDiagnosticCell = cell;
        lastDiagnosticValid = valid;
        lastDiagnosticReason = reason;
    }

    private void LogPlacementDiagnostic(string message)
    {
        if (logPlacementDiagnostics)
            Debug.Log($"[Building Placement] {message}", this);
    }

    private bool RejectBeginPlacement(string reason)
    {
        LogPlacementDiagnostic($"Placement request rejected: {reason}.");
        return false;
    }

    private void SetPreviewActive(bool active)
    {
        if (previewObject != null && previewObject.activeSelf != active)
            previewObject.SetActive(active);
    }
}
