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
    private static int selectedGameplayIndex;
    private static BoardTab selectedTab;

    private sealed class DetailPanelReferences
    {
        public Button LearnButton;
        public TMP_Text NameText;
        public TMP_Text DescriptionText;
        public TMP_Text CostText;
        public TMP_Text LearnButtonText;
        public Image Icon;
    }

    private static readonly Color SelectedGold = new Color(1f, 0.82f, 0.18f, 1f);
    private static readonly Color SelectedGoldHover = new Color(1f, 0.92f, 0.42f, 1f);
    private static readonly Color SelectedGoldPressed = new Color(0.94f, 0.68f, 0.08f, 1f);

    private readonly Dictionary<string, FarmSkillData> skillsById = new Dictionary<string, FarmSkillData>();
    private readonly List<Button> farmSlotButtons = new List<Button>(4);
    private readonly List<ColorBlock> originalSlotColors = new List<ColorBlock>(4);
    private readonly List<TMP_Text> farmSlotLabels = new List<TMP_Text>(4);
    private readonly List<UnityAction> farmSlotActions = new List<UnityAction>(4);
    private readonly List<Button> gameplaySlotButtons = new List<Button>(4);
    private readonly List<ColorBlock> originalGameplaySlotColors = new List<ColorBlock>(4);
    private readonly List<TMP_Text> gameplaySlotLabels = new List<TMP_Text>(4);
    private readonly List<Image> gameplaySlotIcons = new List<Image>(4);
    private readonly List<UnityAction> gameplaySlotActions = new List<UnityAction>(4);
    private readonly List<Button> externalToggleButtons = new List<Button>();

    private FarmSkillBoardSettings settings;
    private FarmSkillProgress progress;
    private CanvasGroup boardCanvasGroup;
    private Button farmTabButton;
    private Button gamePlayTabButton;
    private ColorBlock originalFarmTabColors;
    private ColorBlock originalGamePlayTabColors;
    private TMP_Text skillPointText;
    private DetailPanelReferences farmDetail;
    private DetailPanelReferences gameplayDetail;
    private Transform farmPage;
    private Transform gamePlayPage;
    private Transform farmSkillList;
    private Transform gameplaySkillList;
    private bool isOpen;
    private FarmSkillData selectedSkill;

    private void Awake()
    {
        CacheReferences();
        LoadSkillData();
        CacheFarmSlots();
        CacheGameplaySlots();
        BindProgress();
        SetBoardOpen(false);
        SetTab(selectedTab);
        SelectCurrentSkill();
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
        gameplaySkillList = gamePlayPage != null ? FindChild(gamePlayPage, "GamePlaySkillList") : null;

        skillPointText = FindComponent<TMP_Text>(header, "SkillPointText");
        farmTabButton = FindComponent<Button>(tabContainer, "FarmTab");
        gamePlayTabButton = FindComponent<Button>(tabContainer, "GamePlayTab");
        if (farmTabButton != null)
            originalFarmTabColors = farmTabButton.colors;
        if (gamePlayTabButton != null)
            originalGamePlayTabColors = gamePlayTabButton.colors;

        Transform farmDetailPanel = farmPage != null ? FindChild(farmPage, "FarmDetailPanel") : null;
        Transform gameplayDetailPanel = gamePlayPage != null ? FindChild(gamePlayPage, "GamePlayDetailPanel") : null;
        farmDetail = CacheDetailPanel(farmDetailPanel);
        gameplayDetail = CacheDetailPanel(gameplayDetailPanel);
    }

    private static DetailPanelReferences CacheDetailPanel(Transform panel)
    {
        if (panel == null)
            return null;

        Transform learnButtonTransform = FindChild(panel, "LearnButton");
        TMP_Text[] labels = learnButtonTransform != null
            ? learnButtonTransform.GetComponentsInChildren<TMP_Text>(true)
            : System.Array.Empty<TMP_Text>();

        return new DetailPanelReferences
        {
            NameText = FindComponent<TMP_Text>(panel, "SkillNameText"),
            DescriptionText = FindComponent<TMP_Text>(panel, "SkillDescriptionText"),
            CostText = FindComponent<TMP_Text>(panel, "SkillCostText"),
            Icon = FindComponent<Image>(panel, "SkillIcon"),
            LearnButton = learnButtonTransform != null ? learnButtonTransform.GetComponent<Button>() : null,
            LearnButtonText = labels.Length > 0 ? labels[0] : null
        };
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

        AddSkillData(settings.FarmSkills);
        AddSkillData(settings.GameplaySkills);
    }

    private void AddSkillData(FarmSkillData[] configuredSkills)
    {
        for (int i = 0; i < configuredSkills.Length; i++)
        {
            FarmSkillData skill = configuredSkills[i];
            if (skill == null || string.IsNullOrWhiteSpace(skill.SkillId))
                continue;

            if (!skillsById.ContainsKey(skill.SkillId))
                skillsById.Add(skill.SkillId, skill);
            else
                Debug.LogWarning($"Duplicate Skill ID '{skill.SkillId}' in Skill Board settings.", settings);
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
            UnityAction action = () => SelectSkill(BoardTab.Farm, slotIndex);
            farmSlotActions.Add(action);
        }
    }

    private void CacheGameplaySlots()
    {
        gameplaySlotButtons.Clear();
        originalGameplaySlotColors.Clear();
        gameplaySlotLabels.Clear();
        gameplaySlotIcons.Clear();
        gameplaySlotActions.Clear();
        if (gameplaySkillList == null)
        {
            Debug.LogError("SkillPanel is missing Content/GamePlayPage/GamePlaySkillList.", this);
            return;
        }

        Button[] buttons = gameplaySkillList.GetComponentsInChildren<Button>(true);
        if (buttons.Length == 0)
        {
            Debug.LogError("GamePlay Skill Board has no gameplay slot Buttons to use as a template.", this);
            return;
        }

        while (buttons.Length < FarmSkillIds.GamePlayOrder.Length)
        {
            Button prototype = buttons[buttons.Length - 1];
            Button clone = Instantiate(prototype, prototype.transform.parent, false);
            clone.name = $"Gameplay Skill Slot {buttons.Length + 1}";
            clone.transform.SetAsLastSibling();
            clone.gameObject.SetActive(true);
            buttons = gameplaySkillList.GetComponentsInChildren<Button>(true);
        }

        int slotCount = Mathf.Min(buttons.Length, FarmSkillIds.GamePlayOrder.Length);
        if (slotCount != FarmSkillIds.GamePlayOrder.Length)
            Debug.LogError(
                $"GamePlay Skill Board needs {FarmSkillIds.GamePlayOrder.Length} slot Buttons, " +
                $"but found {buttons.Length}.", this);

        for (int i = 0; i < slotCount; i++)
        {
            Button button = buttons[i];
            gameplaySlotButtons.Add(button);
            originalGameplaySlotColors.Add(button.colors);
            TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
            gameplaySlotLabels.Add(labels.Length > 0 ? labels[0] : null);
            Transform iconTransform = FindChild(button.transform, "Icon");
            gameplaySlotIcons.Add(iconTransform != null ? iconTransform.GetComponent<Image>() : null);

            int slotIndex = i;
            UnityAction action = () => SelectSkill(BoardTab.GamePlay, slotIndex);
            gameplaySlotActions.Add(action);
        }
    }

    private void BindControls()
    {
        UnbindControls();
        if (farmTabButton != null)
            farmTabButton.onClick.AddListener(ShowFarmTab);
        if (gamePlayTabButton != null)
            gamePlayTabButton.onClick.AddListener(ShowGamePlayTab);
        if (farmDetail != null && farmDetail.LearnButton != null)
            farmDetail.LearnButton.onClick.AddListener(LearnSelectedSkill);
        if (gameplayDetail != null && gameplayDetail.LearnButton != null)
            gameplayDetail.LearnButton.onClick.AddListener(LearnSelectedSkill);
        for (int i = 0; i < farmSlotButtons.Count && i < farmSlotActions.Count; i++)
        {
            if (farmSlotButtons[i] != null)
                farmSlotButtons[i].onClick.AddListener(farmSlotActions[i]);
        }
        for (int i = 0; i < gameplaySlotButtons.Count && i < gameplaySlotActions.Count; i++)
        {
            if (gameplaySlotButtons[i] != null)
                gameplaySlotButtons[i].onClick.AddListener(gameplaySlotActions[i]);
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
        if (farmDetail != null && farmDetail.LearnButton != null)
            farmDetail.LearnButton.onClick.RemoveListener(LearnSelectedSkill);
        if (gameplayDetail != null && gameplayDetail.LearnButton != null)
            gameplayDetail.LearnButton.onClick.RemoveListener(LearnSelectedSkill);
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
        for (int i = 0; i < gameplaySlotButtons.Count && i < gameplaySlotActions.Count; i++)
        {
            if (gameplaySlotButtons[i] != null)
                gameplaySlotButtons[i].onClick.RemoveListener(gameplaySlotActions[i]);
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
        if (selectedTab != BoardTab.Farm)
            GameSfxPlayer.PlaySkillTabSwitch();

        SetTab(BoardTab.Farm);
    }

    private void ShowGamePlayTab()
    {
        if (selectedTab != BoardTab.GamePlay)
            GameSfxPlayer.PlaySkillTabSwitch();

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

        SelectCurrentSkill();
        RefreshSelectedSkill();
        RefreshSlotLabels();
        RefreshSlotHighlights();
    }

    private void SelectSkill(BoardTab tab, int index)
    {
        GameSfxPlayer.PlaySkillSelect();
        selectedTab = tab;
        if (tab == BoardTab.Farm)
            selectedFarmIndex = Mathf.Clamp(index, 0, FarmSkillIds.FarmOrder.Length - 1);
        else
            selectedGameplayIndex = Mathf.Clamp(index, 0, FarmSkillIds.GamePlayOrder.Length - 1);

        SelectCurrentSkill();
        RefreshSelectedSkill();
        RefreshSlotHighlights();
        RefreshSlotLabels();
    }

    private void SelectCurrentSkill()
    {
        string[] order = selectedTab == BoardTab.Farm
            ? FarmSkillIds.FarmOrder
            : FarmSkillIds.GamePlayOrder;
        int index = selectedTab == BoardTab.Farm ? selectedFarmIndex : selectedGameplayIndex;
        if (order.Length == 0)
        {
            selectedSkill = null;
            return;
        }

        index = Mathf.Clamp(index, 0, order.Length - 1);
        if (selectedTab == BoardTab.Farm)
            selectedFarmIndex = index;
        else
            selectedGameplayIndex = index;
        skillsById.TryGetValue(order[index], out selectedSkill);
    }

    private void RefreshSelectedSkill()
    {
        SelectCurrentSkill();
        DetailPanelReferences detail = selectedTab == BoardTab.Farm ? farmDetail : gameplayDetail;
        string[] order = selectedTab == BoardTab.Farm
            ? FarmSkillIds.FarmOrder
            : FarmSkillIds.GamePlayOrder;
        int index = selectedTab == BoardTab.Farm ? selectedFarmIndex : selectedGameplayIndex;
        string skillId = order.Length > 0 ? order[Mathf.Clamp(index, 0, order.Length - 1)] : string.Empty;

        if (detail == null)
            return;

        if (detail.NameText != null)
            detail.NameText.text = selectedSkill != null
                ? selectedSkill.SkillName
                : FarmSkillIds.GetDisplayName(skillId);
        if (detail.DescriptionText != null)
            detail.DescriptionText.text = selectedSkill != null ? selectedSkill.Description : string.Empty;
        if (detail.Icon != null)
        {
            Sprite icon = selectedSkill != null ? selectedSkill.Icon : null;
            if (icon == null && skillId == FarmSkillIds.GameplayImplosion)
                icon = ImplosionWeaponData.GetDefaultIcon();

            detail.Icon.sprite = icon;
            detail.Icon.preserveAspect = true;
            detail.Icon.enabled = icon != null;
            detail.Icon.raycastTarget = false;
        }

        bool learned = selectedSkill != null && progress != null && progress.IsLearned(selectedSkill.SkillId);
        if (detail.CostText != null)
        {
            float cost = selectedSkill != null ? selectedSkill.Cost : 0f;
            string unit = Mathf.Approximately(cost, 1f) ? "POINT" : "POINTS";
            detail.CostText.text = learned ? "LEARNED" : $"COST: {cost:0.##} {unit}";
        }

        if (detail.LearnButton != null)
            detail.LearnButton.interactable = selectedSkill != null && progress != null && !learned;
        if (detail.LearnButtonText != null)
            detail.LearnButtonText.text = learned ? "LEARNED" : "LEARN";
    }

    private void RefreshSlotLabels()
    {
        RefreshSlotLabels(farmSlotLabels, FarmSkillIds.FarmOrder, null);
        RefreshSlotLabels(gameplaySlotLabels, FarmSkillIds.GamePlayOrder, gameplaySlotIcons);
    }

    private void RefreshSlotLabels(List<TMP_Text> labels, string[] order, List<Image> icons)
    {
        for (int i = 0; i < order.Length; i++)
        {
            string skillId = order[i];
            string displayName = FarmSkillIds.GetDisplayName(skillId);
            bool learned = progress != null && progress.IsLearned(skillId);
            if (i < labels.Count && labels[i] != null)
                labels[i].text = learned ? $"{displayName}\nLEARNED" : displayName;

            if (icons == null || i >= icons.Count || icons[i] == null)
                continue;

            skillsById.TryGetValue(skillId, out FarmSkillData skill);
            Sprite icon = skill != null ? skill.Icon : null;
            if (icon == null && skillId == FarmSkillIds.GameplayImplosion)
                icon = ImplosionWeaponData.GetDefaultIcon();

            icons[i].sprite = icon;
            icons[i].preserveAspect = true;
            icons[i].raycastTarget = false;
            icons[i].enabled = icon != null;
        }
    }

    private void RefreshSlotHighlights()
    {
        RefreshSlotHighlights(farmSlotButtons, originalSlotColors, selectedFarmIndex);
        RefreshSlotHighlights(gameplaySlotButtons, originalGameplaySlotColors, selectedGameplayIndex);
    }

    private static void RefreshSlotHighlights(
        List<Button> buttons,
        List<ColorBlock> originalColors,
        int selectedIndex)
    {
        for (int i = 0; i < buttons.Count && i < originalColors.Count; i++)
        {
            if (buttons[i] == null)
                continue;

            buttons[i].colors = i == selectedIndex
                ? HighlightColors(originalColors[i])
                : originalColors[i];
        }
    }

    private void LearnSelectedSkill()
    {
        if (selectedSkill == null || progress == null)
            return;

        FarmSkillProgress.LearnResult result = progress.TryLearn(selectedSkill);
        if (result == FarmSkillProgress.LearnResult.Learned)
            GameSfxPlayer.PlaySkillLearn();
        else if (result == FarmSkillProgress.LearnResult.NotEnoughPoints)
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
