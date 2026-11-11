using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FarmSkillNotificationUI : MonoBehaviour
{
    private const float VisibleDuration = 2.5f;
    private const float FadeDuration = 0.35f;

    private TMP_Text messageText;
    private CanvasGroup canvasGroup;
    private float remainingTime;

    public static void Show(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        FarmSkillNotificationUI notification = FindExisting();
        if (notification == null)
        {
            Canvas canvas = FindFarmCanvas();
            if (canvas == null)
            {
                Debug.LogWarning($"Farm notification could not be displayed: {message}");
                return;
            }

            notification = canvas.GetComponent<FarmSkillNotificationUI>();
            if (notification == null)
                notification = canvas.gameObject.AddComponent<FarmSkillNotificationUI>();
        }

        notification.ShowMessage(message);
    }

    private void Awake()
    {
        GameObject textObject = new GameObject("FarmSkillNotificationText",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform rect = textObject.transform as RectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -72f);
        rect.sizeDelta = new Vector2(900f, 64f);

        messageText = textObject.GetComponent<TextMeshProUGUI>();
        canvasGroup = textObject.AddComponent<CanvasGroup>();
        messageText.font = TMP_Settings.defaultFontAsset;
        messageText.fontSize = 30f;
        messageText.alignment = TextAlignmentOptions.Center;
        messageText.color = new Color(1f, 0.86f, 0.3f, 1f);
        messageText.raycastTarget = false;
        messageText.text = string.Empty;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        if (remainingTime <= 0f)
            return;

        remainingTime -= Time.unscaledDeltaTime;
        canvasGroup.alpha = remainingTime < FadeDuration
            ? Mathf.Clamp01(remainingTime / FadeDuration)
            : 1f;

        if (remainingTime <= 0f)
            messageText.text = string.Empty;
    }

    private void ShowMessage(string message)
    {
        if (messageText == null)
        {
            Debug.LogWarning("Farm notification text was not initialized.", this);
            return;
        }

        messageText.text = message;
        remainingTime = VisibleDuration;
        canvasGroup.alpha = 1f;
    }

    private static FarmSkillNotificationUI FindExisting()
    {
        FarmSkillNotificationUI[] notifications = Object.FindObjectsByType<FarmSkillNotificationUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < notifications.Length; i++)
        {
            if (notifications[i] != null && notifications[i].gameObject.scene.name == "Famer")
                return notifications[i];
        }

        return null;
    }

    private static Canvas FindFarmCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Scene activeScene = SceneManager.GetActiveScene();
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] == null || canvases[i].gameObject.scene.name != "Famer")
                continue;
            if (canvases[i].gameObject.scene == activeScene && canvases[i].gameObject.name == "FamerCanvas")
                return canvases[i];
        }

        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].gameObject.scene.name == "Famer")
                return canvases[i];
        }

        return null;
    }
}
