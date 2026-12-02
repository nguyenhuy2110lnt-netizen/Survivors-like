using UnityEngine;

public static class FarmSkillAccess
{
    public static bool IsGameplayWeaponUnlocked(UpgradeTargetWeapon weapon)
    {
        string skillId = FarmSkillIds.GetGameplaySkillId(weapon);
        return string.IsNullOrEmpty(skillId) || IsLearned(skillId);
    }

    public static FarmSkillProgress GetProgress()
    {
        Player player = Player.Instance;
        if (player == null)
            player = Object.FindFirstObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null)
            return null;

        FarmSkillProgress progress = player.GetComponent<FarmSkillProgress>();
        return progress != null ? progress : player.gameObject.AddComponent<FarmSkillProgress>();
    }

    public static bool IsLearned(string skillId)
    {
        FarmSkillProgress progress = GetProgress();
        return progress != null && progress.IsLearned(skillId);
    }

    public static bool RequireLearned(string skillId)
    {
        if (IsLearned(skillId))
            return true;

        GameSfxPlayer.PlaySkillLocked();
        string skillName = FarmSkillIds.GetDisplayName(skillId);
        FarmSkillNotificationUI.Show($"You need to learn {skillName} Skill first!");
        return false;
    }
}
