using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FarmSkillBoardController : MonoBehaviour
{
    private enum BoardTab
    {
        Farm,
        GamePlay
    }

    private static int selectedFarmIndex;
    private static BoardTab selectedTab;

    private static readonly Color SelectedGold = new Color(1f, 0.82f, 0.18f, 1f);
    private static readonly Color SelectedGoldHover = new Color(1f, 0.92f, 0.42f, 1f);
    private static readonly Color SelectedGoldPressed = new Color(0.94f, 0.68f, 0.08f, 1f);

    private readonly Dictionary<string, FarmSkillData> skillsById = new Dictionary<string, FarmSkillData>();
    private readonly List<Button> farmSlotButtons = new List<Button>(4);
    private readonly List<ColorBlock> originalSlotColors = new List<ColorBlock>(4);
    private readonly List<TMP_Text> farmSlotLabels = new List<TMP_Text>(4);
    private readonly List<UnityAction> farmSlotActions = new List<UnityAction>(4);
    private readonly List<Button> externalToggleButtons = new List<Button>();

    private FarmSkillBoardSettings settings;
    private FarmSkillProgress progress;
    private CanvasGroup boardCanvasGroup;
    private Button farmTabButton;
    private Button gamePlayTabButton;
    private Button learnButton;
    private ColorBlock originalFarmTabColors;
    private ColorBlock originalGamePlayTabColors;
    private TMP_Text skillPointText;
    private TMP_Text skillNameText;
    private TMP_Text skillDescriptionText;
    private TMP_Text skillCostText;
    private TMP_Text learnButtonText;
    private Image skillIcon;
    private Transform farmPage;
    private Transform gamePlayPage;
    private Transform farmSkillList;
    private bool isOpen;
    private FarmSkillData selectedSkill;

    private void Awake()
    {
        CacheReferences();
        LoadSkillData();
        CacheFarmSlots();
        BindProgress();
        SetBoardOpen(false);
        SetTab(selectedTab);
        SelectFarmSkill(Mathf.Clamp(selectedFarmIndex, 0, FarmSkillIds.FarmOrder.Length - 1));
        RefreshAll();
    }

    private void OnEnable()
    {
        // SceneTransitionFlow disables the Farm Canvas children while GamePlay
        // is active. OnDisable removes our listeners, so always rebind here.
        // BindControls first removes these exact delegates, making this safe
        // across repeated scene transitions without accumulating listeners.
        BindControls();
        BindProgress();
        SetBoardOpen(isOpen);
    }

    private void Update()
    {
        BindProgress();
        if (Keyboard.current == null || SceneManager.GetActiveScene().name != "Famer")
            return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
            SetBoardOpen(!isOpen);
        else if (isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetBoardOpen(false);
    }

    private void OnDisable()
    {
        UnbindControls();
        UnbindProgress();
    }

    private void OnDestroy()
    {
        UnbindControls();
        UnbindProgress();
    }

    private void CacheReferences()
    {
        boardCanvasGroup = GetComponent<CanvasGroup>();
        if (boardCanvasGroup == null)
            boardCanvasGroup = gameObject.AddComponent<CanvasGroup>();

        Transform header = FindChild(transform, "Header");
        Transform tabContainer = FindChild(transform, "TabContainer");
        Transform content = FindChild(transform, "Content");
        farmPage = content != null ? FindChild(content, "FarmPage") : FindChild(transform, "FarmPage");
        gamePlayPage = content != null ? FindChild(content, "GamePlayPage") : FindChild(transform, "GamePlayPage");
        farmSkillList = farmPage != null ? FindChild(farmPage, "FarmSkillList") : null;

        skillPointText = FindComponent<TMP_Text>(header, "SkillPointText");
        farmTabButton = FindComponent<Button>(tabContainer, "FarmTab");
        gamePlayTabButton = FindComponent<Button>(tabContainer, "GamePlayTab");
        if (farmTabButton != null)
            originalFarmTabColors = farmTabButton.colors;
        if (gamePlayTabButton != null)
            originalGamePlayTabColors = gamePlayTabButton.colors;

        Transform detailPanel = farmPage != null ? FindChild(farmPage, "FarmDetailPanel") : null;
        skillNameText = FindComponent<TMP_Text>(detailPanel, "SkillNameText");
        skillDescriptionText = FindComponent<TMP_Text>(detailPanel, "SkillDescriptionText");
        skillCostText = FindComponent<TMP_Text>(detailPanel, "SkillCostText");
        skillIcon = FindComponent<Image>(detailPanel, "SkillIcon");

        Transform learnButtonTransform = detailPanel != null ? FindChild(detailPanel, "LearnButton") : null;
        learnButton = learnButtonTransform != null ? learnButtonTransform.GetComponent<Button>() : null;
        if (learnButtonTransform != null)
        {
            TMP_Text[] labels = learnButtonTransform.GetComponentsInChildren<TMP_Text>(true);
            if (labels.Length > 0)
                learnButtonText = labels[0];
        }
    }

    private void LoadSkillData()
    {
        settings = FarmSkillBoardSettings.Load();
        skillsById.Clear();
        if (settings == null)
        {
            Debug.LogError("FarmSkillBoardSettings was not found at Resources/FarmSkills/FarmSkillBoardSettings.", this);
            return;
        }

        FarmSkillData[] configuredSkills = settings.FarmSkills;
        for (int i = 0; i < configuredSkills.Length; i++)
        {
            FarmSkillData skill = configuredSkills[i];
            if (skill == null || string.IsNullOrWhiteSpace(skill.SkillId))
                continue;

            if (!skillsById.ContainsKey(skill.SkillId))
                skillsById.Add(skill.SkillId, skill);
            else
                Debug.LogWarning($"Duplicate Farm Skill ID '{skill.SkillId}' in Skill Board settings.", settings);
        }
    }

    private void CacheFarmSlots()
    {
        farmSlotButtons.Clear();
        originalSlotColors.Clear();
        farmSlotLabels.Clear();
        farmSlotActions.Clear();
        if (farmSkillList == null)
        {
            Debug.LogError("SkillPanel is missing Content/FarmPage/FarmSkillList.", this);
            return;
        }

        Button[] buttons = farmSkillList.GetComponentsInChildren<Button>(true);
        int slotCount = Mathf.Min(buttons.Length, FarmSkillIds.FarmOrder.Length);
        if (slotCount != FarmSkillIds.FarmOrder.Length)
        {
            Debug.LogError($"Farm Skill Board needs four existing slot Buttons, but found {buttons.Length}.", this);
        }

        for (int i = 0; i < slotCount; i++)
        {
            Button button = buttons[i];
            farmSlotButtons.Add(button);
            originalSlotColors.Add(button.colors);
            TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
            farmSlotLabels.Add(labels.Length > 0 ? labels[0] : null);

            int slotIndex = i;
            UnityAction action = () => SelectFarmSkill(slotIndex);
            farmSlotActions.Add(action);
        }
    }

    private void BindControls()
    {
        UnbindControls();
        if (farmTabButton != null)
            farmTabButton.onClick.AddListener(ShowFarmTab);
        if (gamePlayTabButton != null)
            gamePlayTabButton.onClick.AddListener(ShowGamePlayTab);
        if (learnButton != null)
            learnButton.onClick.AddListener(LearnSelectedSkill);
        for (int i = 0; i < farmSlotButtons.Count && i < farmSlotActions.Count; i++)
        {
            if (farmSlotButtons[i] != null)
                farmSlotButtons[i].onClick.AddListener(farmSlotActions[i]);
        }

        externalToggleButtons.Clear();
        Scene scene = gameObject.scene;
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || button.gameObject.scene != scene || button.transform == transform ||
                button.transform.IsChildOf(transform) || !IsSkillToggleButton(button))
                continue;

            button.onClick.AddListener(ToggleBoard);
            externalToggleButtons.Add(button);
        }

    }

    private void UnbindControls()
    {
        if (farmTabButton != null)
            farmTabButton.onClick.RemoveListener(ShowFarmTab);
        if (gamePlayTabButton != null)
            gamePlayTabButton.onClick.RemoveListener(ShowGamePlayTab);
        if (learnButton != null)
            learnButton.onClick.RemoveListener(LearnSelectedSkill);
        for (int i = 0; i < externalToggleButtons.Count; i++)
        {
            if (externalToggleButtons[i] != null)
                externalToggleButtons[i].onClick.RemoveListener(ToggleBoard);
        }
        for (int i = 0; i < farmSlotButtons.Count && i < farmSlotActions.Count; i++)
        {
            if (farmSlotButtons[i] != null)
                farmSlotButtons[i].onClick.RemoveListener(farmSlotActions[i]);
        }

        externalToggleButtons.Clear();
    }

    private static bool IsSkillToggleButton(Button button)
    {
        string objectName = button.gameObject.name;
        if (objectName.IndexOf("skill", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            string text = labels[i].text;
            if (string.Equals(text.Trim(), "skill", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text.Trim(), "skills", System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void BindProgress()
    {
        FarmSkillProgress current = FarmSkillAccess.GetProgress();
        if (current == progress)
            return;

        UnbindProgress();
        progress = current;
        if (progress != null)
            progress.Changed += RefreshAll;
        RefreshAll();
    }

    private void UnbindProgress()
    {
        if (progress != null)
            progress.Changed -= RefreshAll;
        progress = null;
    }

    private void RefreshAll()
    {
        RefreshPointText();
        RefreshSelectedSkill();
        RefreshSlotLabels();
        RefreshSlotHighlights();
    }

    private void RefreshPointText()
    {
        if (skillPointText != null)
            skillPointText.text = $"Skill Points: {(progress != null ? progress.SkillPoints : 10f):0.##}";
    }

    private void ShowFarmTab()
    {
        SetTab(BoardTab.Farm);
    }

    private void ShowGamePlayTab()
    {
        SetTab(BoardTab.GamePlay);
    }

    private void SetTab(BoardTab tab)
    {
        selectedTab = tab;
        if (farmPage != null)
            farmPage.gameObject.SetActive(tab == BoardTab.Farm);
        if (gamePlayPage != null)
            gamePlayPage.gameObject.SetActive(tab == BoardTab.GamePlay);

        if (farmTabButton != null)
            farmTabButton.colors = tab == BoardTab.Farm
                ? HighlightColors(originalFarmTabColors)
                : originalFarmTabColors;
        if (gamePlayTabButton != null)
            gamePlayTabButton.colors = tab == BoardTab.GamePlay
                ? HighlightColors(originalGamePlayTabColors)
                : originalGamePlayTabColors;

        if (tab == BoardTab.Farm)
            RefreshSelectedSkill();
    }

    private void SelectFarmSkill(int index)
    {
        if (FarmSkillIds.FarmOrder.Length == 0)
            return;

        selectedFarmIndex = Mathf.Clamp(index, 0, FarmSkillIds.FarmOrder.Length - 1);
        selectedSkill = null;
        skillsById.TryGetValue(FarmSkillIds.FarmOrder[selectedFarmIndex], out selectedSkill);
        RefreshSelectedSkill();
        RefreshSlotHighlights();
        RefreshSlotLabels();
    }

    private void RefreshSelectedSkill()
    {
        if (selectedSkill == null && selectedFarmIndex >= 0 && selectedFarmIndex < FarmSkillIds.FarmOrder.Length)
            skillsById.TryGetValue(FarmSkillIds.FarmOrder[selectedFarmIndex], out selectedSkill);

        if (skillNameText != null)
            skillNameText.text = selectedSkill != null
                ? selectedSkill.SkillName
                : FarmSkillIds.GetDisplayName(FarmSkillIds.FarmOrder[selectedFarmIndex]);
        if (skillDescriptionText != null)
            skillDescriptionText.text = selectedSkill != null ? selectedSkill.Description : string.Empty;
        if (skillIcon != null)
        {
            skillIcon.sprite = selectedSkill != null ? selectedSkill.Icon : null;
            skillIcon.preserveAspect = true;
            skillIcon.enabled = selectedSkill != null && selectedSkill.Icon != null;
            skillIcon.raycastTarget = false;
        }

        bool learned = selectedSkill != null && progress != null && progress.IsLearned(selectedSkill.SkillId);
        if (skillCostText != null)
        {
            float cost = selectedSkill != null ? selectedSkill.Cost : 0f;
            string unit = Mathf.Approximately(cost, 1f) ? "POINT" : "POINTS";
            skillCostText.text = learned ? "LEARNED" : $"COST: {cost:0.##} {unit}";
        }

        if (learnButton != null)
            learnButton.interactable = selectedSkill != null && progress != null && !learned;
        if (learnButtonText != null)
            learnButtonText.text = learned ? "LEARNED" : "LEARN";
    }

    private void RefreshSlotLabels()
    {
        for (int i = 0; i < farmSlotLabels.Count; i++)
        {
            TMP_Text label = farmSlotLabels[i];
            if (label == null)
                continue;

            string skillId = FarmSkillIds.FarmOrder[i];
            string displayName = FarmSkillIds.GetDisplayName(skillId);
            bool learned = progress != null && progress.IsLearned(skillId);
            label.text = learned ? $"{displayName}\nLEARNED" : displayName;
        }
    }

    private void RefreshSlotHighlights()
    {
        for (int i = 0; i < farmSlotButtons.Count; i++)
        {
            if (farmSlotButtons[i] == null)
                continue;

            farmSlotButtons[i].colors = i == selectedFarmIndex
                ? HighlightColors(originalSlotColors[i])
                : originalSlotColors[i];
        }
    }

    private void LearnSelectedSkill()
    {
        if (selectedSkill == null || progress == null)
            return;

        FarmSkillProgress.LearnResult result = progress.TryLearn(selectedSkill);
        if (result == FarmSkillProgress.LearnResult.NotEnoughPoints)
            FarmSkillNotificationUI.Show("Not enough Skill Points!");
        RefreshAll();
    }

    private void ToggleBoard()
    {
        SetBoardOpen(!isOpen);
    }

    private void SetBoardOpen(bool open)
    {
        isOpen = open;
        if (boardCanvasGroup == null)
            return;

        boardCanvasGroup.alpha = open ? 1f : 0f;
        boardCanvasGroup.interactable = open;
        boardCanvasGroup.blocksRaycasts = open;
    }

    private static ColorBlock HighlightColors(ColorBlock source)
    {
        source.normalColor = SelectedGold;
        source.highlightedColor = SelectedGoldHover;
        source.pressedColor = SelectedGoldPressed;
        source.selectedColor = SelectedGold;
        return source;
    }

    private static T FindComponent<T>(Transform root, string childName) where T : Component
    {
        Transform child = root != null ? FindChild(root, childName) : null;
        return child != null ? child.GetComponent<T>() : null;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        if (root == null)
            return null;
        if (root.name == childName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChild(root.GetChild(i), childName);
            if (found != null)
                return found;
        }

        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneBootstrap()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallIntoAlreadyLoadedFarmScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.IsValid() && scene.isLoaded && scene.name == "Famer")
                InstallIntoScene(scene);
        }
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Famer")
            InstallIntoScene(scene);
    }

    private static void InstallIntoScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform panel = FindChild(roots[i].transform, "SkillPanel");
            if (panel == null)
                continue;

            if (panel.GetComponent<FarmSkillBoardController>() == null)
                panel.gameObject.AddComponent<FarmSkillBoardController>();
            return;
        }

        Debug.LogWarning("The existing SkillPanel was not found in the loaded Famer scene.");
    }
}
