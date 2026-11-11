using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class FarmSkillProgress : MonoBehaviour
{
    public enum LearnResult
    {
        Learned,
        AlreadyLearned,
        NotEnoughPoints,
        InvalidSkill
    }

    [SerializeField, Min(0f)] private float skillPoints;
    [SerializeField] private List<string> learnedSkillIds = new List<string>();

    private readonly HashSet<string> learnedLookup = new HashSet<string>();
    private FarmSkillBoardSettings settings;
    private PlayerExperience subscribedExperience;
    private bool initialized;

    public float SkillPoints => skillPoints;
    public event Action Changed;

    private void Awake()
    {
        InitializeIfNeeded();
        RebuildLearnedLookup();
        SubscribeToExperience();
    }

    private void OnEnable()
    {
        SubscribeToExperience();
    }

    private void Start()
    {
        SubscribeToExperience();
    }

    private void Update()
    {
        // PlayerExperience is already on the persistent Player in this project.
        // This also covers an Experience component initialized after this one.
        if (subscribedExperience == null)
            SubscribeToExperience();
    }

    private void OnDisable()
    {
        UnsubscribeFromExperience();
    }

    public bool IsLearned(string skillId)
    {
        InitializeIfNeeded();
        return !string.IsNullOrWhiteSpace(skillId) && learnedLookup.Contains(skillId);
    }

    public LearnResult TryLearn(FarmSkillData skill)
    {
        InitializeIfNeeded();
        if (skill == null || string.IsNullOrWhiteSpace(skill.SkillId))
            return LearnResult.InvalidSkill;
        if (learnedLookup.Contains(skill.SkillId))
            return LearnResult.AlreadyLearned;
        if (skillPoints + 0.0001f < skill.Cost)
            return LearnResult.NotEnoughPoints;

        skillPoints = Mathf.Max(0f, skillPoints - skill.Cost);
        learnedSkillIds.Add(skill.SkillId);
        learnedLookup.Add(skill.SkillId);
        Changed?.Invoke();
        return LearnResult.Learned;
    }

    private void InitializeIfNeeded()
    {
        if (initialized)
            return;

        settings = FarmSkillBoardSettings.Load();
        skillPoints = settings != null ? settings.InitialSkillPoints : 10f;
        initialized = true;
    }

    private void RebuildLearnedLookup()
    {
        learnedLookup.Clear();
        if (learnedSkillIds == null)
            learnedSkillIds = new List<string>();

        for (int i = learnedSkillIds.Count - 1; i >= 0; i--)
        {
            string id = learnedSkillIds[i];
            if (string.IsNullOrWhiteSpace(id) || !learnedLookup.Add(id))
                learnedSkillIds.RemoveAt(i);
        }
    }

    private void SubscribeToExperience()
    {
        Player player = Player.Instance;
        if (player == null)
            return;

        PlayerExperience experience = player.GetComponent<PlayerExperience>();
        if (experience == subscribedExperience)
            return;

        UnsubscribeFromExperience();
        subscribedExperience = experience;
        if (subscribedExperience != null)
            subscribedExperience.LevelUp += HandlePlayerLevelUp;
    }

    private void UnsubscribeFromExperience()
    {
        if (subscribedExperience != null)
            subscribedExperience.LevelUp -= HandlePlayerLevelUp;
        subscribedExperience = null;
    }

    private void HandlePlayerLevelUp(int newLevel)
    {
        if (settings == null)
            settings = FarmSkillBoardSettings.Load();

        float award = settings != null ? settings.SkillPointsPerPlayerLevel : 0.1f;
        if (award <= 0f)
            return;

        skillPoints += award;
        Changed?.Invoke();
    }
}
