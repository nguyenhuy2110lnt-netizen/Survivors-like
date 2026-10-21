using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DoorInteractionPrompt : MonoBehaviour
{
    private static Sprite sharedWhitePixel;

    [Header("Layout")]
    [SerializeField] private TMP_FontAsset pixelFont;
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 0.72f, -0.05f);
    [SerializeField, Min(0.01f)] private float bobAmplitude = 0.05f;
    [SerializeField, Min(0.1f)] private float bobDuration = 1f;
    [SerializeField, Min(0.05f)] private float keycapWidth = 0.22f;
    [SerializeField, Min(0.05f)] private float keycapHeight = 0.25f;
    [SerializeField, Min(0.05f)] private float actionLabelWidth = 0.55f;
    [SerializeField, Min(0.1f)] private float fontSize = 3.2f;

    [Header("Appearance")]
    [SerializeField] private Color keycapBorderColor = new Color(0.91f, 0.69f, 0.28f, 1f);
    [SerializeField] private Color keycapBackgroundColor = new Color(0.19f, 0.13f, 0.09f, 1f);
    [SerializeField] private Color textColor = new Color(1f, 0.95f, 0.78f, 1f);
    [SerializeField] private Color textOutlineColor = new Color(0.16f, 0.1f, 0.06f, 1f);
    [SerializeField] private string sortingLayerName = "Objects";
    [SerializeField] private int sortingOrder = 80;

    private Transform visualRoot;
    private TMP_Text actionText;
    private bool currentlyVisible;
    private bool currentlyOpen;

    private void Awake()
    {
        BuildVisualOnce();
        transform.localPosition = localOffset;
        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (visualRoot == null)
            return;

        float phase = Time.unscaledTime * (Mathf.PI * 2f / Mathf.Max(0.1f, bobDuration));
        visualRoot.localPosition = Vector3.up * (Mathf.Sin(phase) * bobAmplitude);
    }

    public void SetPrompt(bool visible, bool doorIsOpen)
    {
        if (visualRoot == null)
            BuildVisualOnce();

        if (currentlyOpen != doorIsOpen)
        {
            currentlyOpen = doorIsOpen;
            if (actionText != null)
                actionText.text = doorIsOpen ? "Close" : "Open";
        }

        if (currentlyVisible == visible)
            return;

        currentlyVisible = visible;
        if (visible)
        {
            transform.localPosition = localOffset;
            gameObject.SetActive(true);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void BuildVisualOnce()
    {
        if (visualRoot != null)
            return;

        GameObject root = new GameObject("PromptVisual");
        visualRoot = root.transform;
        visualRoot.SetParent(transform, false);
        visualRoot.localPosition = Vector3.zero;
        visualRoot.localRotation = Quaternion.identity;
        visualRoot.localScale = Vector3.one;

        float keyX = -0.2f;
        CreateSquare("KeycapBorder", visualRoot, new Vector3(keyX, 0f, 0f),
            new Vector2(keycapWidth, keycapHeight), keycapBorderColor, sortingOrder);
        CreateSquare("KeycapBackground", visualRoot, new Vector3(keyX, 0f, -0.001f),
            new Vector2(keycapWidth * 0.82f, keycapHeight * 0.82f), keycapBackgroundColor, sortingOrder + 1);

        CreateText("KeyText", visualRoot, "E", new Vector3(keyX, -0.005f, -0.01f),
            new Vector2(keycapWidth, keycapHeight), TextAlignmentOptions.Center, sortingOrder + 2);
        actionText = CreateText("ActionText", visualRoot, "Open", new Vector3(0.2f, 0f, -0.01f),
            new Vector2(actionLabelWidth, keycapHeight), TextAlignmentOptions.MidlineLeft, sortingOrder + 2);
        if (actionText != null)
            actionText.text = currentlyOpen ? "Close" : "Open";
    }

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string initialText,
        Vector3 localPosition,
        Vector2 size,
        TextAlignmentOptions alignment,
        int order)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(MeshRenderer), typeof(TextMeshPro));
        textObject.transform.SetParent(parent, false);
        textObject.transform.localPosition = localPosition;

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        TextMeshPro text = textObject.GetComponent<TextMeshPro>();
        text.text = initialText;
        text.font = pixelFont != null ? pixelFont : TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = textColor;
        text.outlineColor = textOutlineColor;
        text.outlineWidth = 0.12f;
        MeshRenderer mesh = textObject.GetComponent<MeshRenderer>();
        mesh.sortingLayerName = sortingLayerName;
        mesh.sortingOrder = order;
        return text;
    }

    private static void CreateSquare(
        string objectName,
        Transform parent,
        Vector3 localPosition,
        Vector2 size,
        Color color,
        int order)
    {
        GameObject square = new GameObject(objectName, typeof(SpriteRenderer));
        square.transform.SetParent(parent, false);
        square.transform.localPosition = localPosition;
        square.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer renderer = square.GetComponent<SpriteRenderer>();
        renderer.sprite = GetSharedWhitePixel();
        renderer.color = color;
        renderer.sortingLayerName = "Objects";
        renderer.sortingOrder = order;
    }

    private static Sprite GetSharedWhitePixel()
    {
        if (sharedWhitePixel != null)
            return sharedWhitePixel;

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "Door Prompt White Pixel",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixel(0, 0, Color.white);
        texture.Apply(false, true);
        sharedWhitePixel = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        sharedWhitePixel.name = "Door Prompt White Pixel Sprite";
        sharedWhitePixel.hideFlags = HideFlags.HideAndDontSave;
        return sharedWhitePixel;
    }
}
