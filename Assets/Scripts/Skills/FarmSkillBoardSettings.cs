using UnityEngine;

[CreateAssetMenu(fileName = "FarmSkillBoardSettings", menuName = "Skills/Farm Skill Board Settings")]
public sealed class FarmSkillBoardSettings : ScriptableObject
{
    private const string ResourcesPath = "FarmSkills/FarmSkillBoardSettings";

    [SerializeField, Min(0f)] private float initialSkillPoints = 10f;
    [SerializeField, Min(0f)] private float skillPointsPerPlayerLevel = 0.1f;
    [SerializeField] private FarmSkillData[] farmSkills = System.Array.Empty<FarmSkillData>();
    [SerializeField] private FarmSkillData[] gameplaySkills = System.Array.Empty<FarmSkillData>();

    public float InitialSkillPoints => Mathf.Max(0f, initialSkillPoints);
    public float SkillPointsPerPlayerLevel => Mathf.Max(0f, skillPointsPerPlayerLevel);
    public FarmSkillData[] FarmSkills => farmSkills ?? System.Array.Empty<FarmSkillData>();
    public FarmSkillData[] GameplaySkills => gameplaySkills ?? System.Array.Empty<FarmSkillData>();

    public FarmSkillData FindSkill(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            return null;

        FarmSkillData[] skills = FarmSkills;
        for (int i = 0; i < skills.Length; i++)
        {
            if (skills[i] != null && skills[i].SkillId == skillId)
                return skills[i];
        }

        skills = GameplaySkills;
        for (int i = 0; i < skills.Length; i++)
        {
            if (skills[i] != null && skills[i].SkillId == skillId)
                return skills[i];
        }

        return null;
    }

    public static FarmSkillBoardSettings Load()
    {
        return Resources.Load<FarmSkillBoardSettings>(ResourcesPath);
    }
}
