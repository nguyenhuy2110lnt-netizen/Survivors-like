public static class FarmSkillIds
{
    public const string Building = "building";
    public const string Hoe = "hoe";
    public const string Axe = "axe";
    public const string Farming = "farming";

    public static readonly string[] FarmOrder = { Building, Hoe, Axe, Farming };

    public static string GetDisplayName(string skillId)
    {
        return skillId switch
        {
            Building => "Building",
            Hoe => "Hoe",
            Axe => "Axe",
            Farming => "Farming",
            _ => ""
        };
    }
}
