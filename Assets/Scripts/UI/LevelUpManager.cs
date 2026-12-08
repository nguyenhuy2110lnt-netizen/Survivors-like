using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LevelUpManager : MonoBehaviour
{
    // This component lives on the active UI Canvas so hiding the panel does not unsubscribe it.
    [Header("Existing UI")]
    [SerializeField] private GameObject levelUpPanel;
    [SerializeField] private Transform choicesContainer;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text chooseText;

    [Header("Upgrade Pool")]
    [SerializeField] private UpgradeData[] upgradePool;
    [SerializeField, Min(1)] private int choicesPerLevel = 3;

    private LevelUpChoiceUI[] choiceCards;
    private PlayerExperience playerExperience;
    private PlayerUpgradeStats playerUpgradeStats;
    private int pendingLevelUps;
    private bool isShowingChoices;

    private void Awake()
    {
        if (levelUpPanel == null)
        {
            Transform panel = transform.Find("LevelUp Panel");
            levelUpPanel = panel == null ? null : panel.gameObject;
        }

        if (choicesContainer == null && levelUpPanel != null)
        {
            Transform container = levelUpPanel.transform.Find("ChoicesContainer");
            choicesContainer = container;
        }

        if (titleText == null && levelUpPanel != null)
            titleText = FindText(levelUpPanel.transform, "Title");

        if (chooseText == null && levelUpPanel != null)
            chooseText = FindText(levelUpPanel.transform, "Title Choose");

        if (choicesContainer != null)
            choiceCards = choicesContainer.GetComponentsInChildren<LevelUpChoiceUI>(true);

        if (upgradePool == null || upgradePool.Length == 0)
            upgradePool = Resources.LoadAll<UpgradeData>("Upgrades");
    }

    private void OnEnable()
    {
        ResolvePlayerExperience();
    }

    private void Start()
    {
        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        if (titleText != null)
            titleText.text = "LEVEL UP!";

        if (chooseText != null)
            chooseText.text = "Choose an upgrade";
    }

    private void Update()
    {
        if (playerExperience == null)
            ResolvePlayerExperience();
    }

    private void OnDisable()
    {
        if (playerExperience != null)
            playerExperience.LevelUp -= HandleLevelUp;

        if (isShowingChoices)
            Time.timeScale = 1f;
    }

    private void ResolvePlayerExperience()
    {
        if (Player.Instance == null)
            return;

        PlayerExperience resolved = Player.Instance.GetComponent<PlayerExperience>();
        if (resolved == playerExperience)
            return;

        if (playerExperience != null)
            playerExperience.LevelUp -= HandleLevelUp;

        playerExperience = resolved;

        if (playerExperience != null)
            playerExperience.LevelUp += HandleLevelUp;
    }

    private void HandleLevelUp(int newLevel)
    {
        GameSfxPlayer.PlayPlayerLevelUp();

        if (isShowingChoices)
        {
            pendingLevelUps++;
            return;
        }

        ShowChoices(newLevel);
    }

    private void ShowChoices(int level)
    {
        if (levelUpPanel == null || choiceCards == null || choiceCards.Length == 0)
        {
            Debug.LogError("LevelUpManager is missing the existing level-up panel or choice cards.", this);
            return;
        }

        playerUpgradeStats = GetOrCreatePlayerUpgradeStats();

        if (playerUpgradeStats == null)
        {
            Debug.LogError("LevelUpManager could not find the persistent Player.", this);
            return;
        }

        List<UpgradeData> validUpgrades = GetValidUpgrades();
        List<UpgradeData> selected = PickRandomUnique(validUpgrades, choicesPerLevel);

        if (selected.Count == 0)
        {
            Debug.LogWarning("No valid upgrades remain. Level-up selection was skipped.", this);
            FinishSelection();
            return;
        }

        if (titleText != null)
            titleText.text = "LEVEL " + level + "!";

        isShowingChoices = true;
        Time.timeScale = 0f;

        // Activate first so a card that starts under the hidden panel receives Awake
        // before Configure wires its texts and button callback.
        levelUpPanel.SetActive(true);

        for (int i = 0; i < choiceCards.Length; i++)
        {
            if (i < selected.Count)
            {
                choiceCards[i].gameObject.SetActive(true);
                choiceCards[i].Configure(selected[i], SelectUpgrade);
            }
            else
            {
                choiceCards[i].Clear();
                choiceCards[i].gameObject.SetActive(false);
            }
        }
    }

    private List<UpgradeData> GetValidUpgrades()
    {
        List<UpgradeData> valid = new List<UpgradeData>();

        if (upgradePool == null)
            return valid;

        foreach (UpgradeData upgrade in upgradePool)
        {
            if (upgrade != null &&
                FarmSkillAccess.IsGameplayWeaponUnlocked(upgrade.targetWeapon) &&
                !playerUpgradeStats.IsMaxed(upgrade))
                valid.Add(upgrade);
        }

        return valid;
    }

    private List<UpgradeData> PickRandomUnique(List<UpgradeData> source, int count)
    {
        List<UpgradeData> remaining = new List<UpgradeData>(source);
        List<UpgradeData> selected = new List<UpgradeData>();
        int amount = Mathf.Min(Mathf.Max(1, count), remaining.Count);

        for (int i = 0; i < amount; i++)
        {
            int index = Random.Range(0, remaining.Count);
            selected.Add(remaining[index]);
            remaining.RemoveAt(index);
        }

        return selected;
    }

    private void SelectUpgrade(UpgradeData selectedUpgrade)
    {
        if (!isShowingChoices || playerUpgradeStats == null || selectedUpgrade == null ||
            !FarmSkillAccess.IsGameplayWeaponUnlocked(selectedUpgrade.targetWeapon))
            return;

        if (!playerUpgradeStats.TryApplyUpgrade(selectedUpgrade))
            return;

        GameSfxPlayer.PlayUpgradeChoice();
        FinishSelection();
    }

    private void FinishSelection()
    {
        isShowingChoices = false;

        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        Time.timeScale = 1f;

        if (pendingLevelUps > 0)
        {
            pendingLevelUps--;
            ShowChoices(playerExperience == null ? 0 : playerExperience.Level);
        }
    }

    public void ResetForNewRun()
    {
        pendingLevelUps = 0;
        isShowingChoices = false;
        Time.timeScale = 1f;

        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        if (choiceCards == null)
            return;

        for (int i = 0; i < choiceCards.Length; i++)
        {
            if (choiceCards[i] == null)
                continue;

            choiceCards[i].Clear();
            choiceCards[i].gameObject.SetActive(false);
        }
    }

    private PlayerUpgradeStats GetOrCreatePlayerUpgradeStats()
    {
        if (Player.Instance == null)
            return null;

        PlayerUpgradeStats stats = Player.Instance.GetComponent<PlayerUpgradeStats>();
        return stats == null
            ? Player.Instance.gameObject.AddComponent<PlayerUpgradeStats>()
            : stats;
    }

    private TMP_Text FindText(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        return child == null ? null : child.GetComponent<TMP_Text>();
    }
}
