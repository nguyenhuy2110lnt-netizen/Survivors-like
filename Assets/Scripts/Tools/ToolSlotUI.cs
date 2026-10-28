using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public sealed class ToolSlotUI : MonoBehaviour,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IDropHandler
{
    [SerializeField] private Image rootImage;
    [SerializeField] private Image slotBackground;
    [SerializeField] private Image icon;
    [SerializeField] private Image dropHighlight;
    [SerializeField] private TMP_Text stackCountText;
    [SerializeField, Tooltip("Border color while this slot is not selected.")]
    private Color normalBorderColor = new Color(0f, 1f, 0f, 0.5921569f);
    [SerializeField, Tooltip("Border color while this slot is selected.")]
    private Color selectedBorderColor = new Color(1f, 0.82f, 0.2f, 1f);
    [SerializeField] private Color dropFallbackColor = new Color(1f, 0.88f, 0.42f, 1f);
    [SerializeField] private Color emptySlotColor = Color.white;
    [SerializeField] private Color occupiedSlotColor = new Color(0.72f, 1f, 0.72f, 1f);
    [SerializeField, Tooltip("Edit Mode preview only. Runtime contents come from ToolHotbarManager.")]
    private ToolData editModePreviewData;

    private ToolHotbarManager manager;
    private int index;
    private bool selected;
    private bool dropTarget;

    public int Index => index;
    public ToolData Data { get; private set; }
    public int Quantity { get; private set; }
    internal ToolHotbarManager Owner => manager;
    internal Image IconImage => icon;

    private void Awake()
    {
        CacheVisuals();
        ValidateStackCountTextConfiguration();
        RefreshBackground();
        ApplyVisualState();
    }

    private void OnValidate()
    {
        CacheVisuals();
        if (!Application.isPlaying)
        {
            ValidateStackCountTextConfiguration();
            SetData(editModePreviewData);
        }
        ApplyVisualState();
    }

    internal void Initialize(ToolHotbarManager owner, int slotIndex, ToolData data)
    {
        CacheVisuals();
        manager = owner;
        index = slotIndex;
        SetData(data);
        SetSelected(false);
        SetDropTarget(false);
    }

    internal void SetData(ToolData data, int quantity = 1)
    {
        Data = data;
        Quantity = data == null
            ? 0
            : Mathf.Clamp(quantity, 1, data.IsStackable ? data.MaximumStackSize : 1);
        RefreshBackground();
        RefreshIcon();
        RefreshStackCount();
    }

    internal void RefreshIcon()
    {
        if (icon == null)
            CacheVisuals();

        if (icon == null)
            return;

        icon.sprite = Data != null ? Data.Icon : null;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = Data != null && Data.Icon != null;
    }

    internal void SetSelected(bool selected)
    {
        this.selected = selected;
        ApplyVisualState();
    }

    internal void SetDropTarget(bool highlighted)
    {
        dropTarget = highlighted;
        ApplyVisualState();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            manager?.HandleLeftClickOnSlot(index);
        else if (eventData.button == PointerEventData.InputButton.Right)
            manager?.TryDropAt(index);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        manager?.SetHoveredSlot(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        manager?.SetHoveredSlot(this, false);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            manager?.BeginDrag(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        manager?.UpdateDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        manager?.EndDrag(this);
    }

    public void OnDrop(PointerEventData eventData)
    {
        manager?.DropOn(this);
    }

    private void CacheVisuals()
    {
        if (rootImage == null)
            rootImage = GetComponent<Image>();

        if (slotBackground == null)
            slotBackground = FindImage("SlotBackground");

        if (icon == null)
            icon = FindImage("ToolIcon") ?? FindImage("Icon");

        if (dropHighlight == null)
            dropHighlight = FindImage("DropHighlight");

        if (stackCountText == null)
        {
            Transform count = transform.Find("StackCount");
            if (count != null)
                stackCountText = count.GetComponent<TMP_Text>();
        }

        if (icon != null)
            icon.raycastTarget = false;
        if (dropHighlight != null)
            dropHighlight.raycastTarget = false;
    }

    private void RefreshStackCount()
    {
        if (stackCountText == null)
            CacheVisuals();
        if (stackCountText == null)
            return;

        bool showCount = Data != null && Data.IsStackable && Quantity > 1;
        stackCountText.text = showCount ? Quantity.ToString() : string.Empty;
        stackCountText.raycastTarget = false;
        stackCountText.gameObject.SetActive(showCount);
    }

    private void ValidateStackCountTextConfiguration()
    {
        if (stackCountText == null)
        {
            Debug.LogError($"ToolSlotUI on '{name}' requires a StackCount TextMeshProUGUI child assigned in the ToolSlot prefab.", this);
            return;
        }

        if (stackCountText.font == null)
            Debug.LogError($"StackCount on '{name}' must reference the TMP Font Asset configured in the ToolSlot prefab.", stackCountText);
    }

    private void ApplyVisualState()
    {
        if (rootImage == null || dropHighlight == null)
            CacheVisuals();

        // Selection only tints the root Image, which is the outer frame.
        // Drag-hover uses its own state and never uses the root border.
        if (rootImage != null)
            rootImage.color = selected ? selectedBorderColor : normalBorderColor;
        if (dropHighlight != null)
            dropHighlight.enabled = dropTarget;
        RefreshBackground();
    }

    private void RefreshBackground()
    {
        if (slotBackground == null)
            CacheVisuals();

        // Occupancy colors belong to SlotBackground. When there is no separate
        // DropHighlight Image, it also provides temporary drag-hover feedback.
        // The root Image remains dedicated to the selected border.
        if (slotBackground != null)
            slotBackground.color = dropTarget && dropHighlight == null
                ? dropFallbackColor
                : Data == null ? emptySlotColor : occupiedSlotColor;
    }

    private Image FindImage(string objectName)
    {
        Transform child = transform.Find(objectName);
        return child != null ? child.GetComponent<Image>() : null;
    }
}
