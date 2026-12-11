using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SkillTooltipUI : MonoBehaviour
{
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private TMP_Text skillLevelText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private Vector2 mouseOffset = new Vector2(20f, -20f);
    [SerializeField] private Canvas canvas;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private RectTransform parentRect;
    private SkillSlotUI activeSlot;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (skillNameText == null)
            skillNameText = FindChildRecursive(transform, "SkillName")?.GetComponent<TMP_Text>();

        if (skillLevelText == null)
            skillLevelText = FindChildRecursive(transform, "SkillLevel")?.GetComponent<TMP_Text>();

        if (descriptionText == null)
            descriptionText = FindChildRecursive(transform, "Description")?.GetComponent<TMP_Text>();

        if (statsText == null)
            statsText = FindChildRecursive(transform, "Stats")?.GetComponent<TMP_Text>();

        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
            parentRect = canvas.transform as RectTransform;

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        gameObject.SetActive(false);
    }

    public void Show(SkillSlotUI slot)
    {
        if (slot == null)
            return;

        activeSlot = slot;

        Player player = slot.Owner != null ? slot.Owner : Player.Instance;
        PlayerUpgradeStats upgrades = player == null
            ? null
            : player.GetComponent<PlayerUpgradeStats>();

        Weapon areaWeapon = player == null
            ? null
            : player.GetComponentInChildren<Weapon>(true);
        BallWeapon ballWeapon = player == null
            ? null
            : player.GetComponentInChildren<BallWeapon>(true);
        BloodWeapon bloodWeapon = player == null
            ? null
            : player.GetComponentInChildren<BloodWeapon>(true);
        BloodAreaWeapon bloodAreaWeapon = player == null
            ? null
            : player.GetComponentInChildren<BloodAreaWeapon>(true);
        LightningWeapon lightningWeapon = player == null
            ? null
            : player.GetComponentInChildren<LightningWeapon>(true);
        Lightning2Weapon lightning2Weapon = player == null
            ? null
            : player.GetComponentInChildren<Lightning2Weapon>(true);
        SwordWeapon swordWeapon = player == null
            ? null
            : player.GetComponentInChildren<SwordWeapon>(true);
        ImplosionWeapon implosionWeapon = player == null
            ? null
            : player.GetComponentInChildren<ImplosionWeapon>(true);

        AreaWeaponData areaData = GetAreaData(areaWeapon);
        BallProjectileData ballData = GetBallData(ballWeapon);

        if (slot.SkillType == PlayerSkillType.Area)
            PopulateArea(player, upgrades, areaWeapon, areaData);
        else if (slot.SkillType == PlayerSkillType.Ball)
            PopulateBall(player, upgrades, ballWeapon, ballData);
        else if (slot.SkillType == PlayerSkillType.Blood)
            PopulateBlood(player, upgrades, bloodWeapon);
        else if (slot.SkillType == PlayerSkillType.BloodArea)
            PopulateBloodArea(upgrades, bloodAreaWeapon);
        else if (slot.SkillType == PlayerSkillType.Lightning)
            PopulateLightning(upgrades, lightningWeapon);
        else if (slot.SkillType == PlayerSkillType.Lightning2)
            PopulateLightning2(upgrades, lightning2Weapon);
        else if (slot.SkillType == PlayerSkillType.Sword)
            PopulateSword(upgrades, swordWeapon);
        else if (slot.SkillType == PlayerSkillType.Implosion)
            PopulateImplosion(upgrades, implosionWeapon);

        if (rectTransform != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);

        gameObject.SetActive(true);
        UpdatePosition();
    }

    public void Hide(SkillSlotUI slot)
    {
        if (activeSlot != slot)
            return;

        activeSlot = null;
        gameObject.SetActive(false);
    }

    public void Hide()
    {
        activeSlot = null;
        gameObject.SetActive(false);
    }

    public void Refresh()
    {
        if (activeSlot != null)
            Show(activeSlot);
    }

    private void Update()
    {
        if (activeSlot != null && gameObject.activeSelf)
            UpdatePosition();
    }

    private void PopulateArea(
        Player player,
        PlayerUpgradeStats upgrades,
        Weapon areaWeapon,
        AreaWeaponData areaData)
    {
        if (skillNameText != null)
            skillNameText.text = "AREA WEAPON";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Area)}";

        if (descriptionText != null)
            descriptionText.text = "Damages nearby enemies continuously.";

        if (statsText == null)
            return;

        if (areaData == null)
        {
            statsText.text = "Not configured";
            return;
        }

        float damage = upgrades == null
            ? areaData.damage
            : upgrades.GetAreaDamage(areaData.damage);
        float interval = upgrades == null
            ? Mathf.Max(0.01f, areaData.damageInterval)
            : upgrades.GetAreaDamageInterval(areaData.damageInterval);
        float duration = upgrades == null
            ? Mathf.Max(0.01f, areaData.duration)
            : upgrades.GetAreaDuration(areaData.duration);
        float sizeMultiplier = upgrades == null ? 1f : upgrades.AreaSizeMultiplier;

        statsText.text =
            $"Damage: {damage:0.0}\n" +
            $"Area Size: {sizeMultiplier:0.00}x\n" +
            $"Damage Interval: {interval:0.00}s\n" +
            $"Duration: {duration:0.00}s\n" +
            $"Cooldown: {(areaWeapon == null ? 0f : areaWeapon.Cooldown):0.00}s";
    }

    private void PopulateBall(
        Player player,
        PlayerUpgradeStats upgrades,
        BallWeapon ballWeapon,
        BallProjectileData ballData)
    {
        if (skillNameText != null)
            skillNameText.text = "BALL WEAPON";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Ball)}";

        if (descriptionText != null)
            descriptionText.text = "Throws balls that bounce between enemies.";

        if (statsText == null)
            return;

        if (ballData == null)
        {
            statsText.text = "Not configured";
            return;
        }

        float damage = upgrades == null
            ? ballData.damage
            : upgrades.GetBallDamage(ballData.damage);
        float speed = upgrades == null
            ? ballData.speed
            : upgrades.GetBallSpeed(ballData.speed);
        int maxHits = upgrades == null
            ? Mathf.Max(1, ballData.maxHits)
            : upgrades.GetBallMaxHits(ballData.maxHits);
        float sizeMultiplier = upgrades == null ? 1f : upgrades.BallSizeMultiplier;

        statsText.text =
            $"Damage: {damage:0.0}\n" +
            $"Ball Count: {(ballWeapon == null ? 0 : ballWeapon.ProjectileCount)}\n" +
            $"Bounces: {maxHits}\n" +
            $"Ball Speed: {speed:0.0}\n" +
            $"Ball Size: {sizeMultiplier:0.00}x\n" +
            $"Cooldown: {(ballWeapon == null ? 0f : ballWeapon.Cooldown):0.00}s";
    }

    private void PopulateBlood(
        Player player,
        PlayerUpgradeStats upgrades,
        BloodWeapon bloodWeapon)
    {
        if (skillNameText != null)
            skillNameText.text = "BLOOD WEAPON";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Blood)}";

        if (descriptionText != null)
            descriptionText.text = "Pulls nearby enemies inward and damages them over time.";

        if (statsText == null)
            return;

        if (bloodWeapon == null || bloodWeapon.Data == null)
        {
            statsText.text = "Not configured";
            return;
        }

        statsText.text =
            $"Damage: {bloodWeapon.Damage:0.0}\n" +
            $"Cooldown: {bloodWeapon.Cooldown:0.00}s\n" +
            $"Radius: {bloodWeapon.Radius:0.00}\n" +
            $"Duration: {bloodWeapon.Duration:0.00}s\n" +
            $"Damage Interval: {bloodWeapon.DamageInterval:0.00}s\n" +
            $"Pull Strength: {bloodWeapon.PullStrength:0.00}";
    }

    private void PopulateBloodArea(
        PlayerUpgradeStats upgrades,
        BloodAreaWeapon bloodAreaWeapon)
    {
        if (skillNameText != null)
            skillNameText.text = "BLOOD AREA";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.BloodArea)}";

        if (descriptionText != null)
            descriptionText.text = "Places a blood zone beneath the nearest enemy, damaging and slowing enemies inside.";

        if (statsText == null)
            return;

        if (bloodAreaWeapon == null || bloodAreaWeapon.Data == null)
        {
            statsText.text = "Not configured";
            return;
        }

        statsText.text =
            $"Damage: {bloodAreaWeapon.Damage:0.0}\n" +
            $"Target Range: {bloodAreaWeapon.TargetRange:0.00}\n" +
            $"Area Radius: {bloodAreaWeapon.AreaRadius:0.00}\n" +
            $"Duration: {bloodAreaWeapon.Duration:0.00}s\n" +
            $"Damage Interval: {bloodAreaWeapon.DamageInterval:0.00}s\n" +
            $"Slow: {bloodAreaWeapon.SlowPercent:P0}\n" +
            $"Max Active Areas: {bloodAreaWeapon.MaxActiveAreas}\n" +
            $"Cooldown: {bloodAreaWeapon.Cooldown:0.00}s";
    }

    private void PopulateLightning(
        PlayerUpgradeStats upgrades,
        LightningWeapon lightningWeapon)
    {
        if (skillNameText != null)
            skillNameText.text = "LIGHTNING WEAPON";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Lightning)}";

        if (descriptionText != null)
            descriptionText.text = "Strikes the nearest enemy, then chains to nearby enemies.";

        if (statsText == null)
            return;

        if (lightningWeapon == null || lightningWeapon.Data == null)
        {
            statsText.text = "Not configured";
            return;
        }

        statsText.text =
            $"Damage: {lightningWeapon.Damage:0.0}\n" +
            $"Max Targets: {lightningWeapon.MaxTargets}\n" +
            $"Target Range: {lightningWeapon.TargetRange:0.00}\n" +
            $"Cooldown: {lightningWeapon.Cooldown:0.00}s\n" +
            $"Chain Delay: {lightningWeapon.ChainDelay:0.00}s\n" +
            $"Damage Reduction: {lightningWeapon.DamageReductionPerJump:P0} per jump";
    }

    private void PopulateLightning2(
        PlayerUpgradeStats upgrades,
        Lightning2Weapon lightning2Weapon)
    {
        if (skillNameText != null)
            skillNameText.text = "THUNDER STRIKE";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Lightning2)}";

        if (descriptionText != null)
            descriptionText.text = "Calls down lightning on the nearest enemy, damaging enemies around the impact.";

        if (statsText == null)
            return;

        if (lightning2Weapon == null || lightning2Weapon.Data == null)
        {
            statsText.text = "Not configured";
            return;
        }

        statsText.text =
            $"Damage: {lightning2Weapon.Damage:0.0}\n" +
            $"Impact Radius: {lightning2Weapon.ImpactRadius:0.00}\n" +
            $"Target Range: {lightning2Weapon.TargetRange:0.00}\n" +
            $"Strikes: {lightning2Weapon.StrikeCount}\n" +
            $"Strike Interval: {lightning2Weapon.StrikeInterval:0.00}s\n" +
            $"Cooldown: {lightning2Weapon.Cooldown:0.00}s";
    }

    private void PopulateSword(PlayerUpgradeStats upgrades, SwordWeapon swordWeapon)
    {
        if (skillNameText != null)
            skillNameText.text = "SWORD SLASH";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Sword)}";

        if (descriptionText != null)
            descriptionText.text = "Performs a four-hit directional sword combo against nearby enemies.";

        if (statsText == null)
            return;

        if (swordWeapon == null || swordWeapon.Data == null)
        {
            statsText.text = "Not configured";
            return;
        }

        statsText.text =
            $"Damage: {swordWeapon.Damage:0.0}\n" +
            $"Attack Range: {swordWeapon.AttackRange:0.00}\n" +
            $"Slash Arc: {swordWeapon.SlashArc:0}°\n" +
            $"Attack Cooldown: {swordWeapon.ComboCooldown:0.00}s\n" +
            $"Slash Interval: {swordWeapon.SlashInterval:0.00}s\n" +
            $"Animation Speed: {swordWeapon.AnimationSpeed:0.00}x\n" +
            $"Final Slash Damage: {swordWeapon.FinalSlashDamageMultiplier:0.00}x\n" +
            $"Finisher Knockback: {swordWeapon.KnockbackStrength:0.00}";
    }

    private void PopulateImplosion(PlayerUpgradeStats upgrades, ImplosionWeapon implosionWeapon)
    {
        if (skillNameText != null)
            skillNameText.text = "IMPLOSION";

        if (skillLevelText != null)
            skillLevelText.text = $"Lv.{GetSkillLevel(upgrades, UpgradeTargetWeapon.Implosion)}";

        if (descriptionText != null)
            descriptionText.text = "Pulls nearby enemies into a collapsing void, then releases a burst of damage.";

        if (statsText == null)
            return;

        if (implosionWeapon == null || implosionWeapon.Data == null)
        {
            statsText.text = "Not configured";
            return;
        }

        statsText.text =
            $"Damage: {implosionWeapon.Damage:0.0}\n" +
            $"Target Range: {implosionWeapon.TargetRange:0.00}\n" +
            $"Impact Radius: {implosionWeapon.AreaRadius:0.00}\n" +
            $"Pull Strength: {implosionWeapon.PullStrength:0.00}\n" +
            $"Implosions Per Cast: {implosionWeapon.ImplosionsPerCast}\n" +
            $"Cooldown: {implosionWeapon.Cooldown:0.00}s";
    }

    private void UpdatePosition()
    {
        if (Mouse.current == null || rectTransform == null || parentRect == null)
            return;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPosition,
                canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera
                    : null,
                out Vector2 localPosition))
        {
            return;
        }

        Vector2 desired = localPosition + mouseOffset;
        Vector2 parentSize = parentRect.rect.size;
        Vector2 tooltipSize = rectTransform.rect.size;
        Vector2 pivot = rectTransform.pivot;

        float minX = -parentSize.x * parentRect.pivot.x + tooltipSize.x * pivot.x;
        float maxX = parentSize.x * (1f - parentRect.pivot.x) - tooltipSize.x * (1f - pivot.x);
        float minY = -parentSize.y * parentRect.pivot.y + tooltipSize.y * pivot.y;
        float maxY = parentSize.y * (1f - parentRect.pivot.y) - tooltipSize.y * (1f - pivot.y);
        float parentRight = parentSize.x * (1f - parentRect.pivot.x);
        float parentBottom = -parentSize.y * parentRect.pivot.y;

        // Prefer the other side of the cursor when the normal offset would
        // place the tooltip beyond the right or bottom edge.
        float desiredRight = desired.x + tooltipSize.x * (1f - pivot.x);
        if (desiredRight > parentRight)
            desired.x = localPosition.x - mouseOffset.x - tooltipSize.x * (1f - pivot.x);

        float desiredBottom = desired.y - tooltipSize.y * pivot.y;
        if (desiredBottom < parentBottom)
            desired.y = localPosition.y - mouseOffset.y + tooltipSize.y * pivot.y;

        desired.x = Mathf.Clamp(desired.x, minX, maxX);
        desired.y = Mathf.Clamp(desired.y, minY, maxY);
        rectTransform.anchoredPosition = desired;
    }

    private static int GetSkillLevel(PlayerUpgradeStats upgrades, UpgradeTargetWeapon target)
    {
        return upgrades == null ? 1 : upgrades.GetSkillLevel(target);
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
