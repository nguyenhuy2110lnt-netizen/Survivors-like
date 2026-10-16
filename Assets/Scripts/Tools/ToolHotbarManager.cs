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

    public static ToolHotbarManager Instance { get; private set; }
    public int SelectedSlotIndex { get; private set; }
    public ToolData SelectedTool => GetToolAt(SelectedSlotIndex);
    public bool IsDragging => dragSource != null;
    public bool InteractionLocked => interactionLocked;
    public int EmptySlotCount => slots == null ? 0 : slots.Count(slot => slot != null && slot.Data == null);
    public bool HasEmptySlot => EmptySlotCount > 0;
    public IReadOnlyList<ToolData> RegisteredItems => registeredItems;
    public event Action<int, ToolData> SelectionChanged;
    public event Action InventoryChanged;

    internal ToolTooltipUI Tooltip => tooltip;

    private void OnEnable()
    {
        if (SceneManager.GetActiveScene().name != "Famer")
        {
            enabled = false;
            return;
        }

        if (Instance != null && Instance != this)
        {
            Debug.LogError("A second ToolHotbarManager is active in the Famer scene.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Awake()
    {
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (slots == null || slots.Length != 8 || slots.Any(slot => slot == null))
        {
            slots = GetComponentsInChildren<ToolSlotUI>(true)
                .OrderBy(slot => slot.transform.GetSiblingIndex())
                .Take(8)
                .ToArray();
        }

        if (slots.Length != 8)
        {
            Debug.LogError($"ToolHotbarManager requires 8 ToolSlotUI components; found {slots.Length}.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            ToolData data = initialLoadout != null && i < initialLoadout.Length
                ? initialLoadout[i]
                : null;
            slots[i].Initialize(this, i, data);
        }
    }

    private void Start()
    {
        SetSelectedSlot(Mathf.Clamp(initiallySelectedSlot, 0, 7), true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            for (int i = 0; i < 8; i++)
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
                SelectSlot((SelectedSlotIndex + 7) % 8);
            else if (wheel < 0f)
                SelectSlot((SelectedSlotIndex + 1) % 8);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SelectSlot(int index)
    {
        if (interactionLocked || index < 0 || index >= slots.Length || index == SelectedSlotIndex)
            return;

        SetSelectedSlot(index, true);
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

    public bool TryDropAt(int index)
    {
        if (interactionLocked || slots == null || index < 0 || index >= slots.Length)
            return false;

        ToolData item = GetToolAt(index);
        if (debugItemLogging)
            Debug.Log($"[ItemDrop] Right-click detected on Slot {index}.", this);

        if (IsDragging || dropController == null || item == null || !item.CanBeDropped)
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

        slots[index].SetData(null);
        InventoryChanged?.Invoke();
        if (index == SelectedSlotIndex)
            SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
        return true;
    }

    public bool TryAddItem(ToolData item)
    {
        if (item == null || slots == null)
            return false;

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
        if (interactionLocked || IsDragging || source == null || source.Data == null || source.IconImage == null || canvas == null)
            return;

        dragSource = source;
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
        if (interactionLocked || !IsDragging || destination == null)
            return;

        if (destination == dragSource)
            return;

        ToolData selectedBeforeDrop = SelectedTool;
        ToolData sourceData = dragSource.Data;
        ToolData destinationData = destination.Data;
        dragSource.SetData(destinationData);
        destination.SetData(sourceData);

        if (SelectedTool != selectedBeforeDrop)
            SelectionChanged?.Invoke(SelectedSlotIndex, SelectedTool);
        InventoryChanged?.Invoke();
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
        draggedIcon = null;
        draggedRect = null;
        originalParent = null;

        // Rendering after restoration handles both accepted drops and cancelled drops.
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].SetDropTarget(false);
            slots[i].RefreshIcon();
        }

        oldSource.SetDropTarget(false);
    }

    internal void SetHoveredSlot(ToolSlotUI slot, bool hovered)
    {
        if (slot == null)
            return;

        slot.SetDropTarget(hovered && IsDragging && slot != dragSource);
        if (hovered && !IsDragging && slot.Data != null)
            tooltip?.Show(slot.Data);
        else if (!hovered)
            tooltip?.Hide();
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
