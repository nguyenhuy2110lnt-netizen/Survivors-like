using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
    [SerializeField] private Image slotBackground;
    [SerializeField] private Image icon;
    [SerializeField] private Image selectionBorder;
    [SerializeField] private Image dropHighlight;
    [SerializeField] private Color selectedFallbackColor = new Color(1f, 0.68f, 0.12f, 1f);
    [SerializeField] private Color dropFallbackColor = new Color(1f, 0.88f, 0.42f, 1f);

    private ToolHotbarManager manager;
    private int index;
    private Color idleBackgroundColor;
    private bool selected;
    private bool dropTarget;
    private bool hasIdleBackgroundColor;

    public int Index => index;
    public ToolData Data { get; private set; }
    internal Image IconImage => icon;

    private void Awake()
    {
        CacheVisuals();
        CacheIdleBackgroundColor();
    }

    private void OnValidate()
    {
        CacheVisuals();
    }

    internal void Initialize(ToolHotbarManager owner, int slotIndex, ToolData data)
    {
        CacheVisuals();
        CacheIdleBackgroundColor();
        manager = owner;
        index = slotIndex;
        SetData(data);
        SetSelected(false);
        SetDropTarget(false);
    }

    internal void SetData(ToolData data)
    {
        Data = data;
        RefreshIcon();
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
            manager?.SelectSlot(index);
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
        if (slotBackground == null)
            slotBackground = GetComponent<Image>();

        if (icon == null)
            icon = FindImage("ToolIcon") ?? FindImage("Icon");

        if (selectionBorder == null)
            selectionBorder = FindImage("SelectionBorder");

        if (dropHighlight == null)
            dropHighlight = FindImage("DropHighlight");

        if (icon != null)
            icon.raycastTarget = false;
        if (selectionBorder != null)
            selectionBorder.raycastTarget = false;
        if (dropHighlight != null)
            dropHighlight.raycastTarget = false;
    }

    private void CacheIdleBackgroundColor()
    {
        if (slotBackground != null && !hasIdleBackgroundColor)
        {
            idleBackgroundColor = slotBackground.color;
            hasIdleBackgroundColor = true;
        }
    }

    private void ApplyVisualState()
    {
        if (slotBackground == null || !hasIdleBackgroundColor)
            CacheVisuals();
        CacheIdleBackgroundColor();

        if (selectionBorder != null)
            selectionBorder.enabled = selected;
        if (dropHighlight != null)
            dropHighlight.enabled = dropTarget;

        if (slotBackground == null || !hasIdleBackgroundColor)
            return;

        Color backgroundColor = idleBackgroundColor;
        if (dropTarget && dropHighlight == null)
            backgroundColor = dropFallbackColor;
        else if (selected && selectionBorder == null)
            backgroundColor = selectedFallbackColor;

        backgroundColor.a = idleBackgroundColor.a;
        slotBackground.color = backgroundColor;
    }

    private Image FindImage(string objectName)
    {
        Transform child = transform.Find(objectName);
        return child != null ? child.GetComponent<Image>() : null;
    }
}
