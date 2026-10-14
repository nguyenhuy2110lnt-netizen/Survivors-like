using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ToolTooltipUI : MonoBehaviour
{
    [SerializeField] private TMP_Text toolNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Vector2 mouseOffset = new Vector2(18f, -18f);

    private RectTransform rectTransform;
    private RectTransform canvasRect;
    private CanvasGroup canvasGroup;
    private bool visible;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();
        canvasRect = canvas != null ? canvas.transform as RectTransform : null;

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (!visible)
            gameObject.SetActive(false);
    }

    public void Show(ToolData data)
    {
        if (data == null || toolNameText == null || descriptionText == null)
            return;

        toolNameText.text = data.ToolName;
        descriptionText.text = data.Description;
        visible = true;
        gameObject.SetActive(true);
        if (rectTransform != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
        UpdatePosition();
    }

    public void Hide()
    {
        visible = false;
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    private void Update()
    {
        if (visible)
            UpdatePosition();
    }

    private void UpdatePosition()
    {
        if (Mouse.current == null || rectTransform == null || canvasRect == null)
            return;

        Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, Mouse.current.position.ReadValue(), eventCamera, out Vector2 pointer))
            return;

        Vector2 desired = pointer + mouseOffset;
        Vector2 parentSize = canvasRect.rect.size;
        Vector2 size = rectTransform.rect.size;
        Vector2 pivot = rectTransform.pivot;
        float left = -parentSize.x * canvasRect.pivot.x + size.x * pivot.x;
        float right = parentSize.x * (1f - canvasRect.pivot.x) - size.x * (1f - pivot.x);
        float bottom = -parentSize.y * canvasRect.pivot.y + size.y * pivot.y;
        float top = parentSize.y * (1f - canvasRect.pivot.y) - size.y * (1f - pivot.y);

        if (desired.x + size.x * (1f - pivot.x) > parentSize.x * (1f - canvasRect.pivot.x))
            desired.x = pointer.x - mouseOffset.x - size.x * (1f - pivot.x);
        if (desired.y - size.y * pivot.y < -parentSize.y * canvasRect.pivot.y)
            desired.y = pointer.y - mouseOffset.y + size.y * pivot.y;

        rectTransform.anchoredPosition = new Vector2(
            Mathf.Clamp(desired.x, left, right),
            Mathf.Clamp(desired.y, bottom, top));
    }
}
