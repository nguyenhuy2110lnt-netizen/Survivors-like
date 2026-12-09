using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BuildingMenuUI : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private BuildingPlacementController placementController;
    [SerializeField] private ToolHotbarManager inventory;
    [SerializeField] private RectTransform tooltipPanel;
    [SerializeField] private TMP_Text buildingNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text requirementsHeaderText;
    [SerializeField] private RectTransform materialsRoot;
    [SerializeField] private Image tooltipIcon;
    [SerializeField] private GameObject materialRowPrefab;
    [SerializeField] private Canvas canvas;

    [Header("Tooltip Position")]
    [SerializeField] private Vector2 tooltipOffset = new Vector2(12f, 0f);
    [SerializeField, Min(0f)] private float screenMargin = 8f;

    private readonly List<Transform> materialRows = new List<Transform>(4);
    private BuildingData currentTooltipData;
    private ToolHotbarManager subscribedInventory;

    private void Awake()
    {
        CacheReferences();
        CacheExistingRows();
        if (tooltipPanel != null)
            tooltipPanel.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        CacheReferences();
        SubscribeToInventory();
    }

    private void Start()
    {
        // OnEnable order between scene objects is not guaranteed. Re-resolve
        // after every active object's Awake/OnEnable has registered its role.
        SubscribeToInventory();
        PopulateFurnitureSlots();
    }

    private void PopulateFurnitureSlots()
    {
        BuildingData[] furniture = Resources.LoadAll<BuildingData>("Buildings/Furniture");
        if (furniture == null || furniture.Length == 0)
            return;

        Transform slotsContainer = transform.Find("BuildingScrollView/Viewport/Content");
        if (slotsContainer == null)
        {
            Debug.LogError("BuildingMenuUI could not find BuildingScrollView/Viewport/Content for furniture slots.", this);
            return;
        }

        BuildingSlotUI[] existingSlots = slotsContainer.GetComponentsInChildren<BuildingSlotUI>(true);
        if (existingSlots.Length == 0)
        {
            Debug.LogError("BuildingMenuUI cannot create furniture slots because the existing BuildingSlot template is missing.", this);
            return;
        }

        System.Array.Sort(furniture, (left, right) =>
            string.CompareOrdinal(left != null ? left.BuildingId : string.Empty,
                                  right != null ? right.BuildingId : string.Empty));

        GameObject slotTemplate = existingSlots[0].gameObject;
        for (int i = 0; i < furniture.Length; i++)
        {
            BuildingData data = furniture[i];
            if (data == null || !data.IsValid)
            {
                Debug.LogWarning("BuildingMenuUI skipped an invalid Basic Furniture BuildingData asset.", this);
                continue;
            }

            GameObject slotObject = Instantiate(slotTemplate, slotsContainer, false);
            slotObject.name = $"BuildingSlot_{data.BuildingId}";
            BuildingSlotUI slot = slotObject.GetComponent<BuildingSlotUI>();
            if (slot == null)
            {
                Debug.LogError($"BuildingMenuUI could not configure the generated slot for '{data.BuildingName}'.", slotObject);
                Destroy(slotObject);
                continue;
            }

            slot.Configure(data);
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        UnsubscribeFromInventory();
    }

    public void RequestPlacement(BuildingData data)
    {
        HideTooltip();
        if (placementController == null)
            placementController = BuildingPlacementController.Instance;
        if (placementController != null && placementController.BeginPlacement(data))
            GameSfxPlayer.PlayBuildingSelect();
    }

    public void ShowTooltip(BuildingData data, RectTransform sourceSlot)
    {
        if (data == null || tooltipPanel == null)
            return;

        CacheReferences();
        SubscribeToInventory();
        currentTooltipData = data;
        if (buildingNameText != null)
            buildingNameText.text = data.BuildingName;
        if (descriptionText != null)
            descriptionText.text = data.Description;
        if (requirementsHeaderText != null)
            requirementsHeaderText.text = "Required Materials:";
        if (tooltipIcon != null)
        {
            tooltipIcon.sprite = data.BuildingIcon;
            tooltipIcon.preserveAspect = true;
            tooltipIcon.enabled = data.BuildingIcon != null;
            tooltipIcon.raycastTarget = false;
        }

        RefreshMaterialRows();

        tooltipPanel.gameObject.SetActive(true);
        PositionTooltip(sourceSlot);
    }

    public void HideTooltip()
    {
        currentTooltipData = null;
        if (tooltipPanel != null)
            tooltipPanel.gameObject.SetActive(false);
    }

    private void RefreshMaterialRows()
    {
        if (currentTooltipData == null)
            return;

        BuildingMaterialRequirement[] requirements = currentTooltipData.CraftingRequirements;
        EnsureMaterialRows(requirements.Length);
        int visibleCount = Mathf.Min(requirements.Length, materialRows.Count);
        for (int i = 0; i < visibleCount; i++)
            SetMaterialRow(materialRows[i], requirements[i]);
        for (int i = visibleCount; i < materialRows.Count; i++)
            materialRows[i].gameObject.SetActive(false);
    }

    private void SubscribeToInventory()
    {
        inventory = ResolveFarmInventory();

        if (subscribedInventory == inventory)
            return;

        UnsubscribeFromInventory();
        subscribedInventory = inventory;
        if (subscribedInventory != null && isActiveAndEnabled)
            subscribedInventory.InventoryChanged += OnInventoryChanged;
    }

    private ToolHotbarManager ResolveFarmInventory()
    {
        ToolHotbarManager farmInventory = ToolHotbarManager.FarmInstance;
        if (farmInventory != null)
            return farmInventory;

        if (inventory != null && inventory.Role == ToolHotbarManager.HotbarRole.Farm)
            return inventory;

        ToolHotbarManager[] managers = Object.FindObjectsByType<ToolHotbarManager>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < managers.Length; i++)
        {
            if (managers[i] != null && managers[i].Role == ToolHotbarManager.HotbarRole.Farm)
                return managers[i];
        }

        return null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SubscribeToInventory();
        RefreshMaterialRows();
    }

    private void HandleActiveSceneChanged(Scene previousScene, Scene activeScene)
    {
        SubscribeToInventory();
        RefreshMaterialRows();
    }

    private void UnsubscribeFromInventory()
    {
        if (subscribedInventory != null)
            subscribedInventory.InventoryChanged -= OnInventoryChanged;
        subscribedInventory = null;
    }

    private void OnInventoryChanged()
    {
        if (tooltipPanel != null && tooltipPanel.gameObject.activeInHierarchy)
            RefreshMaterialRows();
    }

    private void CacheReferences()
    {
        if (tooltipPanel == null)
        {
            Transform panel = transform.Find("BuildingTooltip");
            if (panel != null)
                tooltipPanel = panel as RectTransform;
        }

        if (buildingNameText == null && tooltipPanel != null)
            buildingNameText = FindText(tooltipPanel, "BuildingName");
        if (descriptionText == null && tooltipPanel != null)
            descriptionText = FindText(tooltipPanel, "Description");
        if (requirementsHeaderText == null && tooltipPanel != null)
            requirementsHeaderText = FindText(tooltipPanel, "RequirementsHeader");
        if (materialsRoot == null && tooltipPanel != null)
        {
            Transform list = tooltipPanel.Find("MaterialsList");
            if (list != null)
                materialsRoot = list as RectTransform;
        }
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();
        if (placementController == null)
            placementController = BuildingPlacementController.Instance;
        if (tooltipIcon == null && tooltipPanel != null)
        {
            Transform icon = tooltipPanel.Find("TooltipIcon");
            if (icon != null)
                tooltipIcon = icon.GetComponent<Image>();
        }

        if (tooltipPanel != null)
        {
            Graphic[] graphics = tooltipPanel.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = false;
        }
    }

    private void CacheExistingRows()
    {
        if (materialsRoot == null)
            return;

        materialRows.Clear();
        for (int i = 0; i < materialsRoot.childCount; i++)
            materialRows.Add(materialsRoot.GetChild(i));
    }

    private void EnsureMaterialRows(int requiredCount)
    {
        if (materialsRoot == null)
            return;

        while (materialRows.Count < requiredCount)
        {
            if (materialRowPrefab == null)
                return;

            GameObject row = Instantiate(materialRowPrefab, materialsRoot, false);
            row.name = $"MaterialRow_{materialRows.Count}";
            materialRows.Add(row.transform);
        }

        for (int i = 0; i < materialRows.Count; i++)
            materialRows[i].gameObject.SetActive(i < requiredCount);
    }

    private void SetMaterialRow(Transform row, BuildingMaterialRequirement requirement)
    {
        if (row == null)
            return;

        row.gameObject.SetActive(true);
        ToolData material = requirement.MaterialData;
        Transform iconTransform = row.Find("MaterialIcon");
        Image materialIcon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (materialIcon != null)
        {
            Sprite icon = material != null ? material.Icon : null;
            materialIcon.sprite = icon;
            materialIcon.preserveAspect = true;
            materialIcon.raycastTarget = false;
            materialIcon.enabled = icon != null;
        }

        int ownedAmount = inventory != null && material != null ? inventory.CountItems(material) : 0;
        TMP_Text[] labels = row.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i].raycastTarget = false;
            if (labels[i].name == "MaterialName")
                labels[i].text = requirement.DisplayName;
            else if (labels[i].name == "MaterialAmount")
                labels[i].text = $"{ownedAmount}/{requirement.RequiredAmount}";
        }

        Graphic[] graphics = row.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
            graphics[i].raycastTarget = false;
    }

    private void PositionTooltip(RectTransform sourceSlot)
    {
        if (sourceSlot == null || tooltipPanel == null)
            return;

        Canvas.ForceUpdateCanvases();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        Vector3[] slotCorners = new Vector3[4];
        sourceSlot.GetWorldCorners(slotCorners);
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, slotCorners[2]) + tooltipOffset;
        SetTooltipScreenPoint(screenPoint, eventCamera);
        Canvas.ForceUpdateCanvases();

        Vector3[] tooltipCorners = new Vector3[4];
        tooltipPanel.GetWorldCorners(tooltipCorners);
        float dx = tooltipCorners[2].x > Screen.width - screenMargin
            ? Screen.width - screenMargin - tooltipCorners[2].x
            : 0f;
        if (tooltipCorners[0].x + dx < screenMargin)
            dx += screenMargin - (tooltipCorners[0].x + dx);

        float dy = tooltipCorners[2].y > Screen.height - screenMargin
            ? Screen.height - screenMargin - tooltipCorners[2].y
            : 0f;
        if (tooltipCorners[0].y + dy < screenMargin)
            dy += screenMargin - (tooltipCorners[0].y + dy);

        if (Mathf.Abs(dx) > 0.1f || Mathf.Abs(dy) > 0.1f)
            SetTooltipScreenPoint(screenPoint + new Vector2(dx, dy), eventCamera);
    }

    private void SetTooltipScreenPoint(Vector2 screenPoint, Camera eventCamera)
    {
        RectTransform parent = tooltipPanel.parent as RectTransform;
        if (parent != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(
                parent, screenPoint, eventCamera, out Vector3 worldPoint))
            tooltipPanel.position = worldPoint;
    }

    private static TMP_Text FindText(Transform root, string childName)
    {
        Transform child = root.Find(childName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }
}
