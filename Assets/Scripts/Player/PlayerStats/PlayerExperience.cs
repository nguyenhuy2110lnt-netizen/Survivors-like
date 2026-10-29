using UnityEngine;
using System;

public class PlayerExperience : MonoBehaviour
{
    // Upgrade selection is triggered through LevelUp; experience remains responsible only for progression.
    [SerializeField] private PlayerData playerData;

    public int Level { get; private set; }
    public float CurrentExperience { get; private set; }
    public float ExperienceToNextLevel { get; private set; }

    public event Action<int> LevelUp;

    private void Awake()
    {
        if (playerData == null)
        {
            Debug.LogError("PlayerExperience is missing PlayerData.", this);
            enabled = false;
            return;
        }

        Level = 1;
        CurrentExperience = 0f;
        RecalculateRequirement();
    }

    public void AddExperience(float amount)
    {
        if (amount <= 0f)
            return;

        CurrentExperience += amount;

        while (CurrentExperience >= ExperienceToNextLevel)
        {
            CurrentExperience -= ExperienceToNextLevel;
            Level++;
            RecalculateRequirement();

            LevelUp?.Invoke(Level);

            Debug.Log("Player reached level " + Level);
        }
    }

    public void ResetForNewRun()
    {
        if (playerData == null)
        {
            Debug.LogError("PlayerExperience cannot reset without PlayerData.", this);
            return;
        }

        Level = 1;
        CurrentExperience = 0f;
        RecalculateRequirement();
    }

    private void RecalculateRequirement()
    {
        float baseRequirement =
            Mathf.Max(0.01f, playerData.firstLevelExperienceRequirement);

        float multiplier =
            Mathf.Max(1f, playerData.experienceRequirementMultiplier);

        ExperienceToNextLevel =
            baseRequirement * Mathf.Pow(multiplier, Level - 1);
    }
}
