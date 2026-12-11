using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerStatsUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject statsPanel;
    [SerializeField] private InputActionReference toggleStatsAction;

    // Kept for compatibility with the original text-based setup.
    [Header("Legacy Text Fields")]
    [SerializeField] private TMP_Text attributesText;
    [SerializeField] private TMP_Text skillsText;

    [Header("Attribute Values")]
    [SerializeField] private TMP_Text levelValueText;
    [SerializeField] private TMP_Text healthValueText;
    [SerializeField] private TMP_Text moveSpeedValueText;
    [SerializeField] private TMP_Text globalDamageValueText;
    [SerializeField] private TMP_Text expValueText;

    [Header("Skills")]
    [SerializeField] private Transform skillGrid;
    [SerializeField] private SkillSlotUI skillSlotPrefab;
    [SerializeField] private SkillTooltipUI skillTooltip;

    [Header("Refresh")]
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.1f;

    private readonly List<SkillSlotUI> skillSlots = new List<SkillSlotUI>();

    private Player player;
    private PlayerHealth playerHealth;
    private PlayerExperience playerExperience;
    private PlayerUpgradeStats playerUpgradeStats;
    private PlayerData playerData;
    private Weapon areaWeapon;
    private BallWeapon ballWeapon;
    private BloodWeapon bloodWeapon;
    private BloodAreaWeapon bloodAreaWeapon;
    private LightningWeapon lightningWeapon;
    private Lightning2Weapon lightning2Weapon;
    private SwordWeapon swordWeapon;
    private ImplosionWeapon implosionWeapon;
    private AreaWeaponData areaWeaponData;
    private BallProjectileData ballProjectileData;
    private float refreshTimer;
    private bool skillGridDirty = true;
    private int lastSkillSignature = int.MinValue;

    private void Awake()
    {
        ResolveUIReferences();
    }

    private void OnEnable()
    {
        if (toggleStatsAction != null)
            toggleStatsAction.action.Enable();

        TryResolvePlayerReferences();
    }

    private void OnDisable()
    {
        UnsubscribeFromUpgradeStats();
        UnsubscribeFromHealth();

        if (toggleStatsAction != null)
            toggleStatsAction.action.Disable();
    }

    private void Start()
    {
        if (statsPanel != null)
            statsPanel.SetActive(false);

        refreshTimer = 0f;
        skillGridDirty = true;
    }

    private void Update()
    {
        if (toggleStatsAction != null && toggleStatsAction.action.WasPressedThisFrame())
            TogglePanel();

        if (statsPanel == null || !statsPanel.activeSelf)
            return;

        if (!TryResolvePlayerReferences())
            return;

        // Speed is cheap to read and can change outside the normal attribute
        // refresh interval when a timed movement buff starts or expires.
        RefreshMoveSpeedValue();

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f)
            return;

        refreshTimer = Mathf.Max(0.05f, refreshInterval);
        RefreshAttributeValues();

        int signature = GetSkillSignature();
        if (skillGridDirty || signature != lastSkillSignature)
        {
            RefreshSkillGrid();
            lastSkillSignature = signature;
            skillGridDirty = false;
        }
    }

    private void TogglePanel()
    {
        if (statsPanel == null)
            return;

        bool open = !statsPanel.activeSelf;
        statsPanel.SetActive(open);

        if (open)
        {
            refreshTimer = 0f;
            skillGridDirty = true;
            if (TryResolvePlayerReferences())
                RefreshAttributeValues();
        }
        else if (skillTooltip != null)
        {
            skillTooltip.Hide();
        }
    }

    private void ResolveUIReferences()
    {
        Transform panelTransform = statsPanel == null
            ? FindChildRecursive(transform, "PlayerStatsPanel")
            : statsPanel.transform;

        if (statsPanel == null && panelTransform != null)
            statsPanel = panelTransform.gameObject;

        if (panelTransform == null)
            return;

        if (skillGrid == null)
            skillGrid = FindChildRecursive(panelTransform, "SkillGrid");

        if (skillTooltip == null)
            skillTooltip = FindChildRecursive(panelTransform, "SkillTooltip")?.GetComponent<SkillTooltipUI>();

        levelValueText = levelValueText ?? FindRowValue(panelTransform, "LevelRow");
        healthValueText = healthValueText ?? FindRowValue(panelTransform, "HealthRow");
        moveSpeedValueText = moveSpeedValueText ?? FindRowValue(panelTransform, "MoveSpeedRow");
        globalDamageValueText = globalDamageValueText ?? FindRowValue(panelTransform, "GlobalDamageRow");
        expValueText = expValueText ?? FindRowValue(panelTransform, "EXPRow");

        skillSlots.Clear();
        if (skillGrid != null)
            skillSlots.AddRange(skillGrid.GetComponentsInChildren<SkillSlotUI>(true));
    }

    private bool TryResolvePlayerReferences()
    {
        Player currentPlayer = Player.Instance;
        if (currentPlayer == null)
            return false;

        if (player != currentPlayer)
        {
            UnsubscribeFromUpgradeStats();
            UnsubscribeFromHealth();

            player = currentPlayer;
            playerHealth = player.GetComponent<PlayerHealth>();
            playerExperience = player.GetComponent<PlayerExperience>();
            playerUpgradeStats = player.GetComponent<PlayerUpgradeStats>();
            playerData = player.Data;
            areaWeapon = player.GetComponentInChildren<Weapon>(true);
            ballWeapon = player.GetComponentInChildren<BallWeapon>(true);
            bloodWeapon = player.GetComponentInChildren<BloodWeapon>(true);
            bloodAreaWeapon = player.GetComponentInChildren<BloodAreaWeapon>(true);
            lightningWeapon = player.GetComponentInChildren<LightningWeapon>(true);
            lightning2Weapon = player.GetComponentInChildren<Lightning2Weapon>(true);
            swordWeapon = player.GetComponentInChildren<SwordWeapon>(true);
            implosionWeapon = player.GetComponentInChildren<ImplosionWeapon>(true);
            areaWeaponData = GetAreaData(areaWeapon);
            ballProjectileData = GetBallData(ballWeapon);
            skillGridDirty = true;
            lastSkillSignature = int.MinValue;
        }

        if (playerUpgradeStats == null)
            playerUpgradeStats = player.GetComponent<PlayerUpgradeStats>();

        SubscribeToUpgradeStats();
        SubscribeToHealth();

        return playerHealth != null &&
               playerExperience != null &&
               playerData != null;
    }

    private void RefreshAttributeValues()
    {
        float maxHealth = playerHealth.GetMaxHealth();
        float effectiveGlobalDamageMultiplier = playerUpgradeStats == null
            ? 1f
            : playerUpgradeStats.GlobalDamageMultiplier * playerUpgradeStats.TemporaryAttackMultiplier;
        float globalDamagePercent = (effectiveGlobalDamageMultiplier - 1f) * 100f;

        if (levelValueText != null)
            levelValueText.text = playerExperience.Level.ToString();

        if (healthValueText != null)
            healthValueText.text = $"{playerHealth.currentHealth:0} / {maxHealth:0}";

        RefreshMoveSpeedValue();

        if (globalDamageValueText != null)
            globalDamageValueText.text = $"+{globalDamagePercent:0.#}%";

        if (expValueText != null)
        {
            expValueText.text =
                $"{playerExperience.CurrentExperience:0.#} / " +
                $"{playerExperience.ExperienceToNextLevel:0.#}";
        }

        if (attributesText != null)
        {
            attributesText.text =
                $"LEVEL {playerExperience.Level}\n" +
                $"HP: {playerHealth.currentHealth:0} / {maxHealth:0}\n" +
                $"XP: {playerExperience.CurrentExperience:0.#} / " +
                $"{playerExperience.ExperienceToNextLevel:0.#}\n" +
                $"MOVE SPEED: {player.MovementSpeed:0.0}\n" +
                $"GLOBAL DAMAGE: +{globalDamagePercent:0.#}%";
        }
    }

    private void RefreshMoveSpeedValue()
    {
        if (moveSpeedValueText == null || player == null)
            return;

        string currentSpeedText = $"{player.MovementSpeed:0.0}";
        if (moveSpeedValueText.text != currentSpeedText)
            moveSpeedValueText.text = currentSpeedText;
    }

    private void RefreshSkillGrid()
    {
        if (skillGrid == null)
            return;

        int requiredSlots = 0;
        if (areaWeapon != null)
            requiredSlots++;
        if (ballWeapon != null)
            requiredSlots++;
        if (bloodWeapon != null)
            requiredSlots++;
        if (bloodAreaWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.BloodArea))
            requiredSlots++;
        if (lightningWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Lightning))
            requiredSlots++;
        if (lightning2Weapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Lightning2))
            requiredSlots++;
        if (swordWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Sword))
            requiredSlots++;
        if (implosionWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Implosion))
            requiredSlots++;

        while (skillSlots.Count < requiredSlots && skillSlotPrefab != null)
        {
            SkillSlotUI slot = Instantiate(skillSlotPrefab, skillGrid);
            skillSlots.Add(slot);
        }

        int slotIndex = 0;
        if (areaWeapon != null && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Area,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Area),
                skillTooltip,
                GetAreaIcon());
            slotIndex++;
        }

        if (ballWeapon != null && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Ball,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Ball),
                skillTooltip,
                GetBallIcon());
            slotIndex++;
        }

        if (bloodWeapon != null && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Blood,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Blood),
                skillTooltip,
                GetBloodIcon());
            slotIndex++;
        }

        if (bloodAreaWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.BloodArea) && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.BloodArea,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.BloodArea),
                skillTooltip,
                GetBloodAreaIcon());
            slotIndex++;
        }

        if (lightningWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Lightning) && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Lightning,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Lightning),
                skillTooltip,
                GetLightningIcon());
            slotIndex++;
        }

        if (lightning2Weapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Lightning2) && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Lightning2,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Lightning2),
                skillTooltip,
                GetLightning2Icon());
            slotIndex++;
        }

        if (swordWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Sword) && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Sword,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Sword),
                skillTooltip,
                GetSwordIcon());
            slotIndex++;
        }

        if (implosionWeapon != null && IsWeaponUnlocked(UpgradeTargetWeapon.Implosion) && slotIndex < skillSlots.Count)
        {
            skillSlots[slotIndex].Configure(
                PlayerSkillType.Implosion,
                player,
                playerUpgradeStats == null
                    ? 1
                    : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Implosion),
                skillTooltip,
                GetImplosionIcon());
            slotIndex++;
        }

        for (int i = slotIndex; i < skillSlots.Count; i++)
            skillSlots[i].gameObject.SetActive(false);

        if (skillsText != null)
            skillsText.text = $"Skills: {slotIndex}";
    }

    private int GetSkillSignature()
    {
        int signature = 17;
        signature = signature * 31 + (areaWeapon == null ? 0 : 1);
        signature = signature * 31 + (ballWeapon == null ? 0 : 1);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Area));
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Ball));
        signature = signature * 31 + (ballWeapon == null ? 0 : ballWeapon.ProjectileCount);
        signature = signature * 31 + (bloodWeapon == null ? 0 : 1);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Blood));
        signature = signature * 31 + (bloodAreaWeapon == null ? 0 : 1);
        signature = signature * 31 + (IsWeaponUnlocked(UpgradeTargetWeapon.BloodArea) ? 1 : 0);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.BloodArea));
        signature = signature * 31 + (lightningWeapon == null ? 0 : 1);
        signature = signature * 31 + (IsWeaponUnlocked(UpgradeTargetWeapon.Lightning) ? 1 : 0);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Lightning));
        signature = signature * 31 + (lightning2Weapon == null ? 0 : 1);
        signature = signature * 31 + (IsWeaponUnlocked(UpgradeTargetWeapon.Lightning2) ? 1 : 0);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Lightning2));
        signature = signature * 31 + (swordWeapon == null ? 0 : 1);
        signature = signature * 31 + (IsWeaponUnlocked(UpgradeTargetWeapon.Sword) ? 1 : 0);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Sword));
        signature = signature * 31 + (implosionWeapon == null ? 0 : 1);
        signature = signature * 31 + (IsWeaponUnlocked(UpgradeTargetWeapon.Implosion) ? 1 : 0);
        signature = signature * 31 + (playerUpgradeStats == null
            ? 0
            : playerUpgradeStats.GetSkillLevel(UpgradeTargetWeapon.Implosion));
        return signature;
    }

    private static bool IsWeaponUnlocked(UpgradeTargetWeapon weapon)
    {
        return FarmSkillAccess.IsGameplayWeaponUnlocked(weapon);
    }

    private Sprite GetAreaIcon()
    {
        if (areaWeapon == null || areaWeapon.AreaWeaponPrefab == null)
            return null;

        return areaWeapon.AreaWeaponPrefab
            .GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    }

    private Sprite GetBallIcon()
    {
        if (ballWeapon == null || ballWeapon.ProjectilePrefab == null)
            return null;

        return ballWeapon.ProjectilePrefab
            .GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    }

    private Sprite GetBloodIcon()
    {
        if (bloodWeapon == null || bloodWeapon.BloodAttackPrefab == null)
            return null;

        return bloodWeapon.BloodAttackPrefab
            .GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    }

    private Sprite GetBloodAreaIcon()
    {
        return bloodAreaWeapon == null ? null : bloodAreaWeapon.Icon;
    }

    private Sprite GetLightningIcon()
    {
        if (lightningWeapon == null || lightningWeapon.LightningEffectPrefab == null)
            return null;

        return lightningWeapon.LightningEffectPrefab
            .GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    }

    private Sprite GetLightning2Icon()
    {
        if (lightning2Weapon == null || lightning2Weapon.StrikePrefab == null)
            return null;

        return lightning2Weapon.StrikePrefab
            .GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    }

    private Sprite GetSwordIcon()
    {
        if (swordWeapon == null || swordWeapon.SlashPrefab == null)
            return null;

        return swordWeapon.SlashPrefab.GetComponentInChildren<SpriteRenderer>(true)?.sprite;
    }

    private Sprite GetImplosionIcon()
    {
        return implosionWeapon == null ? null : implosionWeapon.Icon;
    }

    private void SubscribeToUpgradeStats()
    {
        if (playerUpgradeStats == null)
            return;

        playerUpgradeStats.StatsChanged -= OnStatsChanged;
        playerUpgradeStats.StatsChanged += OnStatsChanged;
    }

    private void UnsubscribeFromUpgradeStats()
    {
        if (playerUpgradeStats == null)
            return;

        playerUpgradeStats.StatsChanged -= OnStatsChanged;
    }

    private void SubscribeToHealth()
    {
        if (playerHealth == null)
            return;

        playerHealth.HealthChanged -= OnHealthChanged;
        playerHealth.HealthChanged += OnHealthChanged;
    }

    private void UnsubscribeFromHealth()
    {
        if (playerHealth == null)
            return;

        playerHealth.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged()
    {
        if (statsPanel != null && statsPanel.activeSelf)
        {
            refreshTimer = 0f;
            RefreshAttributeValues();
        }
    }

    private void OnStatsChanged()
    {
        skillGridDirty = true;
        TryResolvePlayerReferences();

        if (statsPanel != null && statsPanel.activeSelf)
        {
            refreshTimer = 0f;
            RefreshAttributeValues();

            if (skillTooltip != null)
                skillTooltip.Refresh();
        }
    }

    private static TMP_Text FindRowValue(Transform panel, string rowName)
    {
        Transform row = FindChildRecursive(panel, rowName);
        Transform value = FindChildRecursive(row, "Value");
        return value == null ? null : value.GetComponent<TMP_Text>();
    }

    private static AreaWeaponData GetAreaData(Weapon weapon)
    {
        if (weapon == null || weapon.AreaWeaponPrefab == null)
            return null;

        AreaWeapon area = weapon.AreaWeaponPrefab.GetComponentInChildren<AreaWeapon>(true);
        return area == null ? null : area.Data;
    }

    private static BallProjectileData GetBallData(BallWeapon weapon)
    {
        if (weapon == null || weapon.ProjectilePrefab == null)
            return null;

        BallProjectile ball = weapon.ProjectilePrefab.GetComponentInChildren<BallProjectile>(true);
        return ball == null ? null : ball.Data;
    }

    private static Transform FindChildRecursive(Transform root, string childName)
    {
        if (root == null)
            return null;

        foreach (Transform child in root)
        {
            if (child.name == childName)
                return child;

            Transform match = FindChildRecursive(child, childName);
            if (match != null)
                return match;
        }

        return null;
    }
}
