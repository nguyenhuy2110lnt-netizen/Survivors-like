public static class FarmSkillIds
{
    public const string Building = "building";
    public const string Hoe = "hoe";
    public const string Axe = "axe";
    public const string Farming = "farming";
    public const string GameplayLightning = "gameplay_lightning";
    public const string GameplayLightning2 = "gameplay_lightning2";
    public const string GameplaySword = "gameplay_sword";
    public const string GameplayBloodArea = "gameplay_blood_area";

    public static readonly string[] FarmOrder = { Building, Hoe, Axe, Farming };
    // Match the four existing GamePlaySkillList icons in their current visual order:
    // Blood Area, Lightning, Lightning 2, Sword.
    public static readonly string[] GamePlayOrder =
    {
        GameplayBloodArea,
        GameplayLightning,
        GameplayLightning2,
        GameplaySword
    };

    public static string GetGameplaySkillId(UpgradeTargetWeapon weapon)
    {
        return weapon switch
        {
            UpgradeTargetWeapon.Lightning => GameplayLightning,
            UpgradeTargetWeapon.Lightning2 => GameplayLightning2,
            UpgradeTargetWeapon.Sword => GameplaySword,
            UpgradeTargetWeapon.BloodArea => GameplayBloodArea,
            _ => null
        };
    }

    public static string GetDisplayName(string skillId)
    {
        return skillId switch
        {
            Building => "Building",
            Hoe => "Hoe",
            Axe => "Axe",
            Farming => "Farming",
            GameplayLightning => "Lightning Weapon",
            GameplayLightning2 => "Lightning 2 Weapon",
            GameplaySword => "Sword Weapon",
            GameplayBloodArea => "Blood Area Weapon",
            _ => ""
        };
    }
}
