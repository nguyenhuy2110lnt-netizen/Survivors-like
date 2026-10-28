using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ToolHotbarManager : MonoBehaviour
{
    public enum HotbarRole
    {
        Farm,
        Gameplay
    }

    private const string FarmSceneName = "Famer";
    private const string GameplaySceneName = "GamePlay";

    [SerializeField] private HotbarRole hotbarRole = HotbarRole.Farm;
    [SerializeField] private ToolSlotUI[] slots = Array.Empty<ToolSlotUI>();
    [SerializeField] private ToolData[] initialLoadout = Array.Empty<ToolData>();
    [SerializeField] private ToolData[] registeredItems = Array.Empty<ToolData>();
    [SerializeField, Range(0, 7)] private int initiallySelectedSlot;
    [SerializeField] private Canvas canvas;
    [SerializeField] private ToolTooltipUI tooltip;
    [SerializeField] private ItemDropController dropController;
    [SerializeField] private bool debugItemLogging;

    private ToolSlotUI dragSource;
    private Image draggedIcon;
    private RectTransform draggedRect;
    private RectTransform originalParent;
    private int originalSiblingIndex;
    private Vector2 originalAnchorMin;
    private Vector2 originalAnchorMax;
    private Vector2 originalPivot;
    private Vector2 originalAnchoredPosition;
    private Vector2 originalSizeDelta;
    private Vector3 originalLocalScale;
    private Quaternion originalLocalRotation;
    private Color originalIconColor;
    private bool interactionLocked;
    private PointerEventData usePointerEventData;
    private EventSystem usePointerEventSystem;
    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(8);
    private int lastSuccessfulConsumableUseFrame = -1;
    private static ToolHotbarManager farmInstance;
    private static ToolHotbarManager gameplayInstance;
    private static ToolHotbarManager activeDragManager;

    public static ToolHotbarManager Instance => GetActiveForScene();
    public static ToolHotbarManager FarmInstance => farmInstance;
    public static ToolHotbarManager GameplayInstance => gameplayInstance;
    public HotbarRole Role => hotbarRole;
    public int SlotCount => slots != null ? slots.Length : 0;
    public int SelectedSlotIndex { get; private set; }
    public ToolData SelectedTool => GetToolAt(SelectedSlotIndex);
    public bool IsDragging => dragSource != null;
    public static bool IsAnyDragInProgress => activeDragManager != null && activeDragManager.dragSource != null;
    public bool InteractionLocked => interactionLocked;
    public int EmptySlotCount => slots == null ? 0 : slots.Count(slot => slot != null && slot.Data == null);
    public bool HasEmptySlot => EmptySlotCount > 0;
    public IReadOnlyList<ToolData> RegisteredItems => registeredItems;
    public event Action<int, ToolData> SelectionChanged;
    public event Action InventoryChanged;

    internal ToolTooltipUI Tooltip => tooltip;

    private void OnEnable()
    {
        ToolHotbarManager existing = hotbarRole == HotbarRole.Farm ? farmInstance : gameplayInstance;
        if (existing != null && existing != this)
        {
            Debug.LogError($"A second {hotbarRole} ToolHotbarManager is active.", this);
            enabled = false;
            return;
        }

        RegisterInstance();
    }

    private void Awake()
    {
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        int expectedSlotCount = hotbarRole == HotbarRole.Farm ? 8 : 5;
        if (slots == null || slots.Length != expectedSlotCount || slots.Any(slot => slot == null))
        {
            slots = GetComponentsInChildren<ToolSlotUI>(true)
                .OrderBy(slot => slot.transform.GetSiblingIndex())
                .Take(expectedSlotCount)
                .ToArray();
        }

        if (slots.Length != expectedSlotCount)
        {
            Debug.LogError($"{hotbarRole} ToolHotbarManager requires {expectedSlotCount} ToolSlotUI components; found {slots.Length}.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            ToolData data = initialLoadout != null && i < initialLoadout.Length
                ? initialLoadout[i]
                : null;
            if (data != null && !CanOccupySlot(data, hotbarRole))
            {
                Debug.LogWarning($"'{data.ItemName}' is not allowed in the {hotbarRole} hotbar and was left out of its initial loadout.", this);
                data = null;
            }
            slots[i].Initialize(this, i, data);
        }
    }

    private void Start()
    {
        SetSelectedSlot(Mathf.Clamp(initiallySelectedSlot, 0, slots.Length - 1), true);
    }

    private void Update()
    {
        if (!IsInputContextActive || interactionLocked || Time.timeScale <= 0f)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (GetDigitKey(keyboard, i).wasPressedThisFrame)
                {
                    SelectSlot(i);
                    break;
                }
            }
        }

        if (Mouse.current != null)
        {
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (wheel > 0f)
                SelectSlot((SelectedSlotIndex + slots.Length - 1) % slots.Length);
            else if (wheel < 0f)
                SelectSlot((SelectedSlotIndex + 1) % slots.Length);

            if (hotbarRole == HotbarRole.Gameplay && Mouse.current.leftButton.wasPressedThisFrame &&
                !IsPointerOverUI(Mouse.current.position.ReadValue()))
            {
                TryUseSelectedConsumable();
            }
        }
    }

    private void OnDestroy()
    {
        UnregisterInstance();
    }

    private void OnDisable()
    {
        if (dragSource != null)
            EndDrag(dragSource);
        UnregisterInstance();
    }

    public static ToolHotbarManager GetActiveForScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == GameplaySceneName)
            return gameplayInstance != null ? gameplayInstance : farmInstance;
        if (sceneName == FarmSceneName)
            return farmInstance != null ? farmInstance : gameplayInstance;
        return null;
    }

    public static void SetAllInteractionLocked(bool locked)
    {
        farmInstance?.SetInteractionLocked(locked);
        gameplayInstance?.SetInteractionLocked(locked);
    }

    private bool IsInputContextActive =>
        (hotbarRole == HotbarRole.Farm && SceneManager.GetActiveScene().name == FarmSceneName) ||
        (hotbarRole == HotbarRole.Gameplay && SceneManager.GetActiveScene().name == GameplaySceneName);

    private void RegisterInstance()
    {
        if (hotbarRole == HotbarRole.Farm)
            farmInstance = this;
        else
            gameplayInstance = this;
    }

    private void UnregisterInstance()
    {
        if (farmInstance == this)
            farmInstance = null;
        if (gameplayInstance == this)
            gameplayInstance = null;

        if (activeDragManager == this)
            activeDragManager = null;
    }

    public void SelectSlot(int index)
    {
        if (interactionLocked || index < 0 || index >= slots.Length || index == SelectedSlotIndex)
            return;

        SetSelectedSlot(index, true);
    }

    internal void HandleLeftClickOnSlot(int index)
    {
        if (interactionLocked || slots == null || index < 0 || index >= slots.Length)
            return;

        if (index != SelectedSlotIndex)
        {
            SelectSlot(index);
            return;
        }

        if (hotbarRole == HotbarRole.Gameplay)
            TryUseSelectedConsumable();
    }

    public ToolData GetToolAt(int index)
    {
        return slots != null && index >= 0 && index < slots.Length
            ? slots[index].Data
            : null;
    }

    public bool TryGetToolAt(int index, out ToolData tool)
    {
        tool = GetToolAt(index);
        return tool != null;
    }

    public int CountItems(ToolData item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.ItemId) || slots == null)
            return 0;

        int count = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ToolSlotUI slot = slots[i];
            ToolData slotItem = slot != null ? slot.Data : null;
            if (HasItemId(slotItem, item.ItemId))
                count += slot.Quantity;
        }

        return count;
    }

    public bool CanAddItem(ToolData item, int pendingItemCount = 0)
    {
        if (interactionLocked || item == null || slots == null || pendingItemCount < 0 ||
            !CanOccupySlot(item, hotbarRole))
            return false;

        long availableCapacity = 0;
        if (item.IsStackable)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                ToolSlotUI slot = slots[i];
                if (slot == null)
                    continue;

                if (slot.Data == null)
                    availableCapacity += item.MaximumStackSize;
                else if (HasItemId(slot.Data, item.ItemId))
                    availableCapacity += item.MaximumStackSize - slot.Quantity;
            }
        }
        else
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].Data == null)
                    availableCapacity++;
            }
        }

        return availableCapacity > pendingItemCount;
    }

    /// <summary>
    /// Removes several item types as one inventory transaction. It validates all
    /// requested totals before changing any slot and raises inventory events once.
    /// </summary>
    public bool TryConsumeItems(IReadOnlyList<ToolData> itemTypes, IReadOnlyList<int> amounts)
    {
        if (itemTypes == null || amounts == null || itemTypes.Count != amounts.Count || slots == null)
            return false;

        Dictionary<string, int> remainingByItemId = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < itemTypes.Count; i++)
        {
            int amount = amounts[i];
            if (amount < 0)
                return false;
            if (amount == 0)
                continue;

            ToolData item = itemTypes[i];
            if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
                return false;

            string itemId = item.ItemId;
            remainingByItemId.TryGetValue(itemId, out int currentAmount);
            long combinedAmount = (long)currentAmount + amount;
            if (combinedAmount > int.MaxValue)
                return false;
            remainingByItemId[itemId] = (int)combinedAmount;
        }

        foreach (KeyValuePair<string, int> requirement in remainingByItemId)
        {
            if (CountItemsById(requirement.Key) < requirement.Value)
                return false;
        }

        if (remainingByItemId.Count == 0)
            return true;

        ToolData selectedBeforeConsume = SelectedTool;
        for (int i = 0; i < slots.Length; i++)
        {
            ToolSlotUI slot = slots[i];
            ToolData slotItem = slot != null ? slot.Data : null;
            if (slotItem == null || string.IsNullOrWhiteSpace(slotItem.ItemId) ||
                !remainingByItemId.TryGetValue(slotItem.ItemId, out int remaining) || remaining <= 0)
                continue;

            int amountToRemove = Mathf.Min(remaining, slot.Quantity);
            int remainingInSlot = slot.Quantity - amountToRemove;
            slot.SetData(remainingInSlot > 0 ? slotItem : null, remainingInSlot);
            remainingByItemId[slotItem.ItemId] = remaining - amountToRemove;
        }

        InventoryChanged?.Invoke();
        if (SelectedTool != selectedBeforeConsume)
            SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
        return true;
    }

    public bool TryDropAt(int index)
    {
        if (interactionLocked || slots == null || index < 0 || index >= slots.Length)
            return false;

        // Gameplay throws only the selected ToolGamePlay item. Farm keeps its
        // existing right-click-per-slot behavior.
        if (hotbarRole == HotbarRole.Gameplay && index != SelectedSlotIndex)
            return false;

        ToolData item = GetToolAt(index);
        if (debugItemLogging)
            Debug.Log($"[ItemDrop] Right-click detected on Slot {index}.", this);

        if (IsAnyDragInProgress || dropController == null || item == null || !item.CanBeDropped)
        {
            if (debugItemLogging)
                Debug.Log($"[ItemDrop] Drop unavailable on Slot {index} (empty slot, drag in progress, or item cannot be dropped).", this);
            return false;
        }

        if (debugItemLogging)
            Debug.Log($"[ItemDrop] ToolData: {item.ItemName}.", this);

        if (!dropController.TryCreateDrop(item, out WorldItem worldItem))
        {
            if (debugItemLogging)
                Debug.LogWarning($"[ItemDrop] Could not spawn {item.ItemName}; the Hotbar slot was left unchanged.", this);
            return false;
        }

        if (!TryRemoveAt(index, out ToolData removed) || removed != item)
        {
            worldItem.Discard();
            return false;
        }

        if (debugItemLogging)
            Debug.Log($"[ItemDrop] Removed {item.ItemName} from Slot {index} after successful spawn.", this);
        return true;
    }

    public bool TryRemoveAt(int index, out ToolData removed)
    {
        removed = GetToolAt(index);
        if (removed == null || index < 0 || index >= slots.Length)
            return false;

        ToolSlotUI slot = slots[index];
        int remaining = slot.Quantity - 1;
        slot.SetData(remaining > 0 ? removed : null, remaining);
        InventoryChanged?.Invoke();
        if (index == SelectedSlotIndex)
            SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
        return true;
    }

    private int CountItemsById(string itemId)
    {
        if (slots == null || string.IsNullOrWhiteSpace(itemId))
            return 0;

        int count = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ToolData slotItem = slots[i] != null ? slots[i].Data : null;
            if (HasItemId(slotItem, itemId))
                count += slots[i].Quantity;
        }

        return count;
    }

    private static bool HasItemId(ToolData item, string itemId)
    {
        return item != null && !string.IsNullOrWhiteSpace(item.ItemId) &&
               string.Equals(item.ItemId, itemId, StringComparison.Ordinal);
    }

    public bool TryAddItem(ToolData item)
    {
        if (interactionLocked || item == null || slots == null || !CanOccupySlot(item, hotbarRole))
            return false;

        if (item.IsStackable)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                ToolSlotUI slot = slots[i];
                if (slot == null || !HasItemId(slot.Data, item.ItemId) ||
                    slot.Quantity >= item.MaximumStackSize)
                    continue;

                ToolData selectedBeforeAdd = SelectedTool;
                slot.SetData(slot.Data, slot.Quantity + 1);
                InventoryChanged?.Invoke();
                if (SelectedTool != selectedBeforeAdd)
                    SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
                return true;
            }
        }

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].Data == null)
            {
                ToolData selectedBeforeAdd = SelectedTool;
                slots[i].SetData(item);
                InventoryChanged?.Invoke();
                if (SelectedTool != selectedBeforeAdd)
                    SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
                return true;
            }
        }

        return false;
    }

    public void SetInteractionLocked(bool locked)
    {
        interactionLocked = locked;
        if (locked)
            tooltip?.Hide();
    }

    private void SetSelectedSlot(int index, bool notify)
    {
        SelectedSlotIndex = index;
        for (int i = 0; i < slots.Length; i++)
            slots[i].SetSelected(i == index);

        if (notify)
            SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
    }

    internal void BeginDrag(ToolSlotUI source, PointerEventData eventData)
    {
        if (interactionLocked || IsAnyDragInProgress || source == null || source.Data == null ||
            source.IconImage == null || canvas == null || !CanOccupySlot(source.Data, hotbarRole))
            return;

        dragSource = source;
        activeDragManager = this;
        tooltip?.Hide();
        draggedIcon = source.IconImage;
        draggedRect = draggedIcon.rectTransform;
        originalParent = draggedRect.parent as RectTransform;
        originalSiblingIndex = draggedRect.GetSiblingIndex();
        originalAnchorMin = draggedRect.anchorMin;
        originalAnchorMax = draggedRect.anchorMax;
        originalPivot = draggedRect.pivot;
        originalAnchoredPosition = draggedRect.anchoredPosition;
        originalSizeDelta = draggedRect.sizeDelta;
        originalLocalScale = draggedRect.localScale;
        originalLocalRotation = draggedRect.localRotation;
        originalIconColor = draggedIcon.color;

        draggedIcon.color = new Color(
            originalIconColor.r,
            originalIconColor.g,
            originalIconColor.b,
            originalIconColor.a * 0.55f);
        draggedIcon.raycastTarget = false;
        draggedRect.SetParent(canvas.transform, true);
        if (canvas.transform is RectTransform canvasRect)
        {
            draggedRect.anchorMin = canvasRect.pivot;
            draggedRect.anchorMax = canvasRect.pivot;
        }
        draggedRect.SetAsLastSibling();
        UpdateDragPosition(eventData.position);
    }

    internal void UpdateDrag(PointerEventData eventData)
    {
        if (IsDragging)
            UpdateDragPosition(eventData.position);
    }

    internal void DropOn(ToolSlotUI destination)
    {
        ToolHotbarManager sourceManager = activeDragManager;
        ToolSlotUI source = sourceManager != null ? sourceManager.dragSource : null;
        if (interactionLocked || sourceManager == null || source == null || destination == null ||
            sourceManager.interactionLocked)
            return;

        ToolHotbarManager destinationManager = destination.Owner;
        if (destinationManager == null || destination == source)
            return;

        if (sourceManager == destinationManager)
        {
            SwapWithinHotbar(sourceManager, source, destination);
            return;
        }

        TransferAcrossHotbars(sourceManager, source, destinationManager, destination);
    }

    internal void EndDrag(ToolSlotUI source)
    {
        if (!IsDragging || source != dragSource)
            return;

        if (draggedRect != null && originalParent != null)
        {
            draggedRect.SetParent(originalParent, false);
            draggedRect.SetSiblingIndex(originalSiblingIndex);
            draggedRect.anchorMin = originalAnchorMin;
            draggedRect.anchorMax = originalAnchorMax;
            draggedRect.pivot = originalPivot;
            draggedRect.sizeDelta = originalSizeDelta;
            draggedRect.anchoredPosition = originalAnchoredPosition;
            draggedRect.localScale = originalLocalScale;
            draggedRect.localRotation = originalLocalRotation;
        }

        if (draggedIcon != null)
        {
            draggedIcon.color = originalIconColor;
            draggedIcon.raycastTarget = false;
        }

        ToolSlotUI oldSource = dragSource;
        dragSource = null;
        activeDragManager = null;
        draggedIcon = null;
        draggedRect = null;
        originalParent = null;

        // Rendering after restoration handles both accepted drops and cancelled drops.
        RefreshAllSlotVisuals(farmInstance);
        RefreshAllSlotVisuals(gameplayInstance);
        oldSource.SetDropTarget(false);
    }

    internal void SetHoveredSlot(ToolSlotUI slot, bool hovered)
    {
        if (slot == null)
            return;

        ToolSlotUI activeSource = activeDragManager != null ? activeDragManager.dragSource : null;
        slot.SetDropTarget(hovered && activeSource != null && slot != activeSource);
        if (hovered && activeSource == null && slot.Data != null)
            tooltip?.Show(slot.Data);
        else if (!hovered)
            tooltip?.Hide();
    }

    private static void SwapWithinHotbar(ToolHotbarManager manager, ToolSlotUI source, ToolSlotUI destination)
    {
        ToolData selectedBefore = manager.SelectedTool;
        ToolData sourceData = source.Data;
        int sourceQuantity = source.Quantity;
        ToolData destinationData = destination.Data;
        int destinationQuantity = destination.Quantity;
        source.SetData(destinationData, destinationQuantity);
        destination.SetData(sourceData, sourceQuantity);
        manager.NotifyInventoryMutation(selectedBefore);
    }

    private static void TransferAcrossHotbars(ToolHotbarManager sourceManager, ToolSlotUI source,
        ToolHotbarManager destinationManager, ToolSlotUI destination)
    {
        ToolData sourceData = source.Data;
        ToolData destinationData = destination.Data;
        if (sourceData == null || !CanTransferBetween(sourceData, sourceManager.hotbarRole, destinationManager.hotbarRole))
            return;

        ToolData sourceSelectedBefore = sourceManager.SelectedTool;
        ToolData destinationSelectedBefore = destinationManager.SelectedTool;
        int sourceQuantity = source.Quantity;
        int destinationQuantity = destination.Quantity;

        if (destinationData == null)
        {
            destination.SetData(sourceData, sourceQuantity);
            source.SetData(null);
        }
        else if (HasItemId(sourceData, destinationData.ItemId) && sourceData.IsStackable)
        {
            int room = Mathf.Max(0, destinationData.MaximumStackSize - destinationQuantity);
            int moved = Mathf.Min(room, sourceQuantity);
            if (moved <= 0)
                return;

            destination.SetData(destinationData, destinationQuantity + moved);
            int remainder = sourceQuantity - moved;
            source.SetData(remainder > 0 ? sourceData : null, remainder);
        }
        else
        {
            if (!CanTransferBetween(destinationData, destinationManager.hotbarRole, sourceManager.hotbarRole))
                return;

            source.SetData(destinationData, destinationQuantity);
            destination.SetData(sourceData, sourceQuantity);
        }

        sourceManager.NotifyInventoryMutation(sourceSelectedBefore);
        destinationManager.NotifyInventoryMutation(destinationSelectedBefore);
    }

    private void NotifyInventoryMutation(ToolData selectedBefore)
    {
        InventoryChanged?.Invoke();
        if (SelectedTool != selectedBefore)
            SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
    }

    private bool TryUseSelectedConsumable()
    {
        if (lastSuccessfulConsumableUseFrame == Time.frameCount)
            return false;

        ToolData item = SelectedTool;
        if (hotbarRole != HotbarRole.Gameplay || item == null || !item.HasConsumableEffect ||
            Time.timeScale <= 0f || interactionLocked)
            return false;

        Player player = Player.Instance;
        if (player == null || player.Health == null || player.Health.IsDead)
            return false;

        PlayerHealth health = player.Health;
        PlayerUpgradeStats stats = player.GetComponent<PlayerUpgradeStats>();
        bool canApplyBuff = item.HasTemporaryStatBuff && stats != null;
        bool canHeal = item.HealthRestoreAmount > 0f && health.CanHeal;
        if (!canApplyBuff && !canHeal)
            return false;

        int slotIndex = SelectedSlotIndex;
        int quantityBeforeUse = slots[slotIndex].Quantity;
        if (!TryRemoveAt(slotIndex, out ToolData removed) || removed != item)
            return false;

        bool buffApplied = canApplyBuff && stats.TryApplyTemporaryBuff(item, out _);
        bool healed = canHeal && health.TryHeal(item.HealthRestoreAmount);
        if (!buffApplied && !healed)
        {
            ToolData selectedAfterRemoval = SelectedTool;
            slots[slotIndex].SetData(item, quantityBeforeUse);
            InventoryChanged?.Invoke();
            if (SelectedTool != selectedAfterRemoval)
                SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
            return false;
        }

        lastSuccessfulConsumableUseFrame = Time.frameCount;
        return true;
    }

    private bool IsPointerOverUI(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        if (usePointerEventData == null || usePointerEventSystem != eventSystem)
        {
            usePointerEventSystem = eventSystem;
            usePointerEventData = new PointerEventData(eventSystem);
        }

        usePointerEventData.Reset();
        usePointerEventData.position = screenPosition;
        uiRaycastResults.Clear();
        eventSystem.RaycastAll(usePointerEventData, uiRaycastResults);

        for (int i = 0; i < uiRaycastResults.Count; i++)
        {
            if (uiRaycastResults[i].module is GraphicRaycaster)
                return true;
        }

        return false;
    }

    private static bool CanTransferBetween(ToolData item, HotbarRole source, HotbarRole destination)
    {
        if (item == null)
            return false;

        if (source == HotbarRole.Farm && destination == HotbarRole.Gameplay)
            return item.HasTemporaryStatBuff;

        if (source == HotbarRole.Gameplay && destination == HotbarRole.Farm)
            return item.Category == ToolCategory.Material || item.HasTemporaryStatBuff;

        return source == destination && CanOccupySlot(item, destination);
    }

    private static bool CanOccupySlot(ToolData item, HotbarRole role)
    {
        if (item == null)
            return false;

        // Seeds can be picked up into the Gameplay hotbar as enemy world drops.
        // Farm-to-Gameplay slot transfers remain restricted separately by
        // CanMoveItem to temporary-buff consumables.
        return role == HotbarRole.Farm || item.Category == ToolCategory.Material ||
               item.Category == ToolCategory.Seed || item.HasTemporaryStatBuff;
    }

    private static void RefreshAllSlotVisuals(ToolHotbarManager manager)
    {
        if (manager == null || manager.slots == null)
            return;

        for (int i = 0; i < manager.slots.Length; i++)
        {
            if (manager.slots[i] == null)
                continue;
            manager.slots[i].SetDropTarget(false);
            manager.slots[i].RefreshIcon();
        }
    }

    private void UpdateDragPosition(Vector2 screenPosition)
    {
        if (draggedRect == null || canvas == null)
            return;

        RectTransform canvasRect = canvas.transform as RectTransform;
        Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPosition, eventCamera, out Vector2 localPoint))
        {
            draggedRect.anchoredPosition = localPoint;
        }
    }

    private static KeyControl GetDigitKey(Keyboard keyboard, int index)
    {
        switch (index)
        {
            case 0: return keyboard.digit1Key;
            case 1: return keyboard.digit2Key;
            case 2: return keyboard.digit3Key;
            case 3: return keyboard.digit4Key;
            case 4: return keyboard.digit5Key;
            case 5: return keyboard.digit6Key;
            case 6: return keyboard.digit7Key;
            default: return keyboard.digit8Key;
        }
    }
}
