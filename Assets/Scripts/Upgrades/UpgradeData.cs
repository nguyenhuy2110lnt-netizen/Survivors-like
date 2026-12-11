using UnityEngine;

public enum UpgradeType
{
    AreaDamage,
    AreaSize,
    AreaAttackSpeed,
    AreaDuration,
    BallDamage,
    BallCount,
    BallBounce,
    BallSpeed,
    BallSize,
    BallAttackSpeed,
    BloodDamage,
    BloodRadius,
    BloodPull,
    BloodDuration,
    BloodCooldown,
    BloodTickRate,
    PlayerMaxHealth,
    PlayerMoveSpeed,
    PlayerGlobalDamage,
    LightningDamage,
    LightningTargets,
    LightningAttackSpeed,
    LightningChainSpeed,
    LightningRange,
    Lightning2Damage,
    Lightning2Radius,
    Lightning2AttackSpeed,
    Lightning2StrikeCount,
    Lightning2StrikeSpeed,
    Lightning2Range,
    SwordDamage,
    SwordRange,
    SwordCooldown,
    SwordAttackSpeed,
    SwordArc,
    SwordKnockback,
    SwordFinisher,
    BloodAreaDamage,
    BloodAreaRadius,
    BloodAreaDuration,
    BloodAreaCooldown,
    BloodAreaTickRate,
    BloodAreaSlow,
    BloodAreaCount,
    ImplosionDamage,
    ImplosionRadius,
    ImplosionAttackSpeed,
    ImplosionPull,
    ImplosionRange,
    ImplosionCount
}

public enum UpgradeTargetWeapon
{
    None,
    Area,
    Ball,
    Blood,
    Lightning,
    Lightning2,
    Sword,
    BloodArea,
    Implosion
}

[CreateAssetMenu(fileName = "newUpgradeData", menuName = "Data/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    [Header("Display")]
    public string upgradeName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;

    [Header("Effect")]
    public UpgradeType upgradeType;
    public float value = 0.1f;
    public UpgradeTargetWeapon targetWeapon;

    [Tooltip("0 means unlimited. A positive value is the maximum stack level.")]
    [Min(0)] public int maxLevel;

    public bool HasReachedMaxLevel(int currentLevel)
    {
        return maxLevel > 0 && currentLevel >= maxLevel;
    }
}
