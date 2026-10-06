using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerUpgradeStats : MonoBehaviour
{
    public event Action StatsChanged;

    public float AreaDamageMultiplier { get; private set; } = 1f;
    public float AreaSizeMultiplier { get; private set; } = 1f;
    public float AreaDamageIntervalMultiplier { get; private set; } = 1f;
    public float AreaDurationMultiplier { get; private set; } = 1f;

    public float BallDamageMultiplier { get; private set; } = 1f;
    public int BallCountBonus { get; private set; }
    public int BallMaxHitsBonus { get; private set; }
    public float BallSpeedMultiplier { get; private set; } = 1f;
    public float BallSizeMultiplier { get; private set; } = 1f;
    public float BallCooldownMultiplier { get; private set; } = 1f;

    public float BloodDamageMultiplier { get; private set; } = 1f;
    public float BloodRadiusMultiplier { get; private set; } = 1f;
    public float BloodPullMultiplier { get; private set; } = 1f;
    public float BloodDurationBonus { get; private set; }
    public float BloodCooldownMultiplier { get; private set; } = 1f;
    public float BloodDamageIntervalMultiplier { get; private set; } = 1f;

    public float MaxHealthBonus { get; private set; }
    public float MovementSpeedMultiplier { get; private set; } = 1f;
    public float GlobalDamageMultiplier { get; private set; } = 1f;

    private readonly Dictionary<UpgradeData, int> upgradeLevels =
        new Dictionary<UpgradeData, int>();

    public int GetUpgradeLevel(UpgradeData upgrade)
    {
        if (upgrade == null)
            return 0;

        return upgradeLevels.TryGetValue(upgrade, out int level)
            ? level
            : 0;
    }

    public int GetSkillLevel(UpgradeTargetWeapon target)
    {
        int level = 1;

        foreach (KeyValuePair<UpgradeData, int> entry in upgradeLevels)
        {
            if (entry.Key != null && entry.Key.targetWeapon == target)
                level += entry.Value;
        }

        return level;
    }

    public bool IsMaxed(UpgradeData upgrade)
    {
        return upgrade == null || upgrade.HasReachedMaxLevel(GetUpgradeLevel(upgrade));
    }

    public bool TryApplyUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null || IsMaxed(upgrade))
            return false;

        ApplyEffect(upgrade);
        upgradeLevels[upgrade] = GetUpgradeLevel(upgrade) + 1;
        StatsChanged?.Invoke();
        return true;
    }

    public float GetAreaDamage(float baseDamage)
    {
        return baseDamage * AreaDamageMultiplier * GlobalDamageMultiplier;
    }

    public float GetAreaDamageInterval(float baseInterval)
    {
        return Mathf.Max(0.01f, baseInterval * AreaDamageIntervalMultiplier);
    }

    public float GetAreaDuration(float baseDuration)
    {
        return Mathf.Max(0.01f, baseDuration * AreaDurationMultiplier);
    }

    public float GetBallDamage(float baseDamage)
    {
        return baseDamage * BallDamageMultiplier * GlobalDamageMultiplier;
    }

    public float GetBallSpeed(float baseSpeed)
    {
        return baseSpeed * BallSpeedMultiplier;
    }

    public int GetBallMaxHits(int baseMaxHits)
    {
        return Mathf.Max(1, baseMaxHits + BallMaxHitsBonus);
    }

    public int GetBallCount(int baseCount)
    {
        return Mathf.Max(1, baseCount + BallCountBonus);
    }

    public float GetBallCooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * BallCooldownMultiplier);
    }

    public float GetBloodDamage(float baseDamage)
    {
        return baseDamage * BloodDamageMultiplier * GlobalDamageMultiplier;
    }

    public float GetBloodRadius(float baseRadius)
    {
        return Mathf.Max(0.01f, baseRadius * BloodRadiusMultiplier);
    }

    public float GetBloodPullStrength(float basePullStrength)
    {
        return Mathf.Max(0f, basePullStrength * BloodPullMultiplier);
    }

    public float GetBloodDuration(float baseDuration)
    {
        return Mathf.Max(0.01f, baseDuration + BloodDurationBonus);
    }

    public float GetBloodCooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * BloodCooldownMultiplier);
    }

    public float GetBloodDamageInterval(float baseInterval)
    {
        return Mathf.Max(0.01f, baseInterval * BloodDamageIntervalMultiplier);
    }

    private void ApplyEffect(UpgradeData upgrade)
    {
        float percentageMultiplier = 1f + Mathf.Max(0f, upgrade.value);
        float attackSpeedMultiplier = 1f - Mathf.Clamp(upgrade.value, 0f, 0.95f);

        switch (upgrade.upgradeType)
        {
            case UpgradeType.AreaDamage:
                AreaDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.AreaSize:
                AreaSizeMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.AreaAttackSpeed:
                AreaDamageIntervalMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.AreaDuration:
                AreaDurationMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BallDamage:
                BallDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BallCount:
                BallCountBonus += Mathf.Max(1, Mathf.RoundToInt(upgrade.value));
                break;
            case UpgradeType.BallBounce:
                BallMaxHitsBonus += Mathf.Max(1, Mathf.RoundToInt(upgrade.value));
                break;
            case UpgradeType.BallSpeed:
                BallSpeedMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BallSize:
                BallSizeMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BallAttackSpeed:
                BallCooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.BloodDamage:
                BloodDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BloodRadius:
                BloodRadiusMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BloodPull:
                BloodPullMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BloodDuration:
                BloodDurationBonus += Mathf.Max(0f, upgrade.value);
                break;
            case UpgradeType.BloodCooldown:
                BloodCooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.BloodTickRate:
                BloodDamageIntervalMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.PlayerMaxHealth:
                MaxHealthBonus += Mathf.Max(0f, upgrade.value);
                PlayerHealth health = GetComponent<PlayerHealth>();
                if (health != null)
                    health.IncreaseMaxHealth(Mathf.Max(0f, upgrade.value), true);
                break;
            case UpgradeType.PlayerMoveSpeed:
                MovementSpeedMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.PlayerGlobalDamage:
                GlobalDamageMultiplier *= percentageMultiplier;
                break;
        }
    }
}
