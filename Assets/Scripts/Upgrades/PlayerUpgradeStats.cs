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

    public float BloodAreaDamageMultiplier { get; private set; } = 1f;
    public float BloodAreaRadiusMultiplier { get; private set; } = 1f;
    public float BloodAreaDurationBonus { get; private set; }
    public float BloodAreaCooldownMultiplier { get; private set; } = 1f;
    public float BloodAreaDamageIntervalMultiplier { get; private set; } = 1f;
    public float BloodAreaSlowBonus { get; private set; }
    public int BloodAreaCountBonus { get; private set; }

    public float ImplosionDamageMultiplier { get; private set; } = 1f;
    public float ImplosionRadiusMultiplier { get; private set; } = 1f;
    public float ImplosionCooldownMultiplier { get; private set; } = 1f;
    public float ImplosionPullMultiplier { get; private set; } = 1f;
    public float ImplosionRangeMultiplier { get; private set; } = 1f;
    public int ImplosionCountBonus { get; private set; }

    public float LightningDamageMultiplier { get; private set; } = 1f;
    public float LightningCooldownMultiplier { get; private set; } = 1f;
    public float LightningChainDelayMultiplier { get; private set; } = 1f;
    public float LightningRangeMultiplier { get; private set; } = 1f;
    public int LightningTargetBonus { get; private set; }

    public float Lightning2DamageMultiplier { get; private set; } = 1f;
    public float Lightning2RadiusMultiplier { get; private set; } = 1f;
    public float Lightning2CooldownMultiplier { get; private set; } = 1f;
    public float Lightning2StrikeIntervalMultiplier { get; private set; } = 1f;
    public float Lightning2RangeMultiplier { get; private set; } = 1f;
    public int Lightning2StrikeCountBonus { get; private set; }

    public float SwordDamageMultiplier { get; private set; } = 1f;
    public float SwordRangeMultiplier { get; private set; } = 1f;
    public float SwordCooldownMultiplier { get; private set; } = 1f;
    public float SwordAnimationSpeedMultiplier { get; private set; } = 1f;
    public float SwordArcBonus { get; private set; }
    public float SwordKnockbackMultiplier { get; private set; } = 1f;
    public float SwordFinisherMultiplier { get; private set; } = 1f;

    public float MaxHealthBonus { get; private set; }
    public float MovementSpeedMultiplier { get; private set; } = 1f;
    public float GlobalDamageMultiplier { get; private set; } = 1f;
    public float TemporaryAttackMultiplier { get; private set; } = 1f;
    public float TemporaryMovementSpeedMultiplier { get; private set; } = 1f;

    private readonly Dictionary<UpgradeData, int> upgradeLevels =
        new Dictionary<UpgradeData, int>();
    private readonly List<ActiveTimedBuff> activeTimedBuffs = new List<ActiveTimedBuff>();
    private int nextTimedBuffToken = 1;

    private sealed class ActiveTimedBuff
    {
        public int Token;
        public TemporaryBuffStat Stat;
        public float Multiplier;
        public float ExpiresAt;
    }

    private void Update()
    {
        if (activeTimedBuffs.Count == 0 || Time.timeScale <= 0f)
            return;

        bool changed = false;
        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            if (Time.time < activeTimedBuffs[i].ExpiresAt)
                continue;

            activeTimedBuffs.RemoveAt(i);
            changed = true;
        }

        if (changed)
            RecalculateTemporaryBuffs();
    }

    public bool TryApplyTemporaryBuff(ToolData item, out int buffToken)
    {
        buffToken = 0;
        if (item == null || !item.HasTemporaryStatBuff || Time.timeScale <= 0f)
            return false;

        int token = nextTimedBuffToken++;
        if (nextTimedBuffToken <= 0)
            nextTimedBuffToken = 1;

        TemporaryBuffStat stat = item.TemporaryBuffStat;
        float multiplier = 1f + item.TemporaryBuffPercent;
        float expiresAt = Time.time + item.TemporaryBuffDuration;

        // Reusing a buff refreshes its timer instead of stacking another copy.
        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            ActiveTimedBuff activeBuff = activeTimedBuffs[i];
            if (activeBuff.Stat != stat)
                continue;

            multiplier = Mathf.Max(multiplier, activeBuff.Multiplier);
            activeTimedBuffs.RemoveAt(i);
        }

        activeTimedBuffs.Add(new ActiveTimedBuff
        {
            Token = token,
            Stat = stat,
            Multiplier = multiplier,
            ExpiresAt = expiresAt
        });

        buffToken = token;
        RecalculateTemporaryBuffs();
        return true;
    }

    public void RemoveTemporaryBuff(int buffToken)
    {
        if (buffToken == 0)
            return;

        for (int i = activeTimedBuffs.Count - 1; i >= 0; i--)
        {
            if (activeTimedBuffs[i].Token != buffToken)
                continue;

            activeTimedBuffs.RemoveAt(i);
            RecalculateTemporaryBuffs();
            return;
        }
    }

    public void ClearTemporaryBuffs()
    {
        if (activeTimedBuffs.Count == 0 && TemporaryAttackMultiplier == 1f &&
            TemporaryMovementSpeedMultiplier == 1f)
            return;

        activeTimedBuffs.Clear();
        RecalculateTemporaryBuffs();
    }

    public void ResetForNewRun()
    {
        AreaDamageMultiplier = 1f;
        AreaSizeMultiplier = 1f;
        AreaDamageIntervalMultiplier = 1f;
        AreaDurationMultiplier = 1f;

        BallDamageMultiplier = 1f;
        BallCountBonus = 0;
        BallMaxHitsBonus = 0;
        BallSpeedMultiplier = 1f;
        BallSizeMultiplier = 1f;
        BallCooldownMultiplier = 1f;

        BloodDamageMultiplier = 1f;
        BloodRadiusMultiplier = 1f;
        BloodPullMultiplier = 1f;
        BloodDurationBonus = 0f;
        BloodCooldownMultiplier = 1f;
        BloodDamageIntervalMultiplier = 1f;

        BloodAreaDamageMultiplier = 1f;
        BloodAreaRadiusMultiplier = 1f;
        BloodAreaDurationBonus = 0f;
        BloodAreaCooldownMultiplier = 1f;
        BloodAreaDamageIntervalMultiplier = 1f;
        BloodAreaSlowBonus = 0f;
        BloodAreaCountBonus = 0;

        LightningDamageMultiplier = 1f;
        LightningCooldownMultiplier = 1f;
        LightningChainDelayMultiplier = 1f;
        LightningRangeMultiplier = 1f;
        LightningTargetBonus = 0;

        Lightning2DamageMultiplier = 1f;
        Lightning2RadiusMultiplier = 1f;
        Lightning2CooldownMultiplier = 1f;
        Lightning2StrikeIntervalMultiplier = 1f;
        Lightning2RangeMultiplier = 1f;
        Lightning2StrikeCountBonus = 0;

        SwordDamageMultiplier = 1f;
        SwordRangeMultiplier = 1f;
        SwordCooldownMultiplier = 1f;
        SwordAnimationSpeedMultiplier = 1f;
        SwordArcBonus = 0f;
        SwordKnockbackMultiplier = 1f;
        SwordFinisherMultiplier = 1f;

        MaxHealthBonus = 0f;
        MovementSpeedMultiplier = 1f;
        GlobalDamageMultiplier = 1f;
        TemporaryAttackMultiplier = 1f;
        TemporaryMovementSpeedMultiplier = 1f;

        upgradeLevels.Clear();
        activeTimedBuffs.Clear();
        nextTimedBuffToken = 1;
        StatsChanged?.Invoke();
    }

    private void RecalculateTemporaryBuffs()
    {
        float attackMultiplier = 1f;
        float movementMultiplier = 1f;
        for (int i = 0; i < activeTimedBuffs.Count; i++)
        {
            ActiveTimedBuff buff = activeTimedBuffs[i];
            if (buff.Stat == TemporaryBuffStat.AttackDamage)
                attackMultiplier *= buff.Multiplier;
            else if (buff.Stat == TemporaryBuffStat.MovementSpeed)
                movementMultiplier *= buff.Multiplier;
        }

        TemporaryAttackMultiplier = attackMultiplier;
        TemporaryMovementSpeedMultiplier = movementMultiplier;
        StatsChanged?.Invoke();
    }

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
        if (upgrade == null ||
            !FarmSkillAccess.IsGameplayWeaponUnlocked(upgrade.targetWeapon) ||
            IsMaxed(upgrade))
            return false;

        ApplyEffect(upgrade);
        upgradeLevels[upgrade] = GetUpgradeLevel(upgrade) + 1;
        StatsChanged?.Invoke();
        return true;
    }

    public float GetAreaDamage(float baseDamage)
    {
        return baseDamage * AreaDamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier;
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
        return baseDamage * BallDamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier;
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
        return baseDamage * BloodDamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier;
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

    public float GetBloodAreaDamage(float baseDamage)
    {
        return baseDamage * BloodAreaDamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier;
    }

    public float GetBloodAreaRadius(float baseRadius)
    {
        return Mathf.Max(0.01f, baseRadius * BloodAreaRadiusMultiplier);
    }

    public float GetBloodAreaDuration(float baseDuration)
    {
        return Mathf.Max(0.01f, baseDuration + BloodAreaDurationBonus);
    }

    public float GetBloodAreaCooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * BloodAreaCooldownMultiplier);
    }

    public float GetBloodAreaDamageInterval(float baseInterval)
    {
        return Mathf.Max(0.01f, baseInterval * BloodAreaDamageIntervalMultiplier);
    }

    public float GetBloodAreaSlowPercent(float baseSlowPercent)
    {
        // Keep a nonzero movement floor even after several slow upgrades.
        return Mathf.Clamp(baseSlowPercent + BloodAreaSlowBonus, 0f, 0.8f);
    }

    public int GetBloodAreaMaxAreas(int baseMaxAreas)
    {
        return Mathf.Clamp(baseMaxAreas + BloodAreaCountBonus, 1, 8);
    }

    public float GetImplosionDamage(float baseDamage)
    {
        return Mathf.Max(0f, baseDamage * ImplosionDamageMultiplier *
                              GlobalDamageMultiplier * TemporaryAttackMultiplier);
    }

    public float GetImplosionRadius(float baseRadius)
    {
        return Mathf.Max(0.01f, baseRadius * ImplosionRadiusMultiplier);
    }

    public float GetImplosionCooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * ImplosionCooldownMultiplier);
    }

    public float GetImplosionPullStrength(float baseStrength)
    {
        return Mathf.Max(0f, baseStrength * ImplosionPullMultiplier);
    }

    public float GetImplosionRange(float baseRange)
    {
        return Mathf.Max(0.01f, baseRange * ImplosionRangeMultiplier);
    }

    public int GetImplosionCount(int baseCount)
    {
        return Mathf.Clamp(baseCount + ImplosionCountBonus, 1, 6);
    }

    public float GetLightningDamage(float baseDamage)
    {
        return baseDamage * LightningDamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier;
    }

    public float GetLightningCooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * LightningCooldownMultiplier);
    }

    public float GetLightningChainDelay(float baseDelay)
    {
        return Mathf.Max(0f, baseDelay * LightningChainDelayMultiplier);
    }

    public float GetLightningRange(float baseRange)
    {
        return Mathf.Max(0.01f, baseRange * LightningRangeMultiplier);
    }

    public int GetLightningTargetCount(int baseCount)
    {
        return Mathf.Max(1, baseCount + LightningTargetBonus);
    }

    public float GetLightning2Damage(float baseDamage)
    {
        return baseDamage * Lightning2DamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier;
    }

    public float GetLightning2Radius(float baseRadius)
    {
        return Mathf.Max(0.01f, baseRadius * Lightning2RadiusMultiplier);
    }

    public float GetLightning2Cooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * Lightning2CooldownMultiplier);
    }

    public int GetLightning2StrikeCount(int baseCount)
    {
        return Mathf.Max(1, baseCount + Lightning2StrikeCountBonus);
    }

    public float GetLightning2StrikeInterval(float baseInterval)
    {
        return Mathf.Max(0f, baseInterval * Lightning2StrikeIntervalMultiplier);
    }

    public float GetLightning2Range(float baseRange)
    {
        return Mathf.Max(0.01f, baseRange * Lightning2RangeMultiplier);
    }

    public float GetSwordDamage(float baseDamage)
    {
        return Mathf.Max(0f, baseDamage * SwordDamageMultiplier * GlobalDamageMultiplier * TemporaryAttackMultiplier);
    }

    public float GetSwordRange(float baseRange)
    {
        return Mathf.Max(0.01f, baseRange * SwordRangeMultiplier);
    }

    public float GetSwordCooldown(float baseCooldown)
    {
        return Mathf.Max(0.05f, baseCooldown * SwordCooldownMultiplier);
    }

    public float GetSwordAnimationSpeed(float baseSpeed)
    {
        return Mathf.Max(0.1f, baseSpeed * SwordAnimationSpeedMultiplier);
    }

    public float GetSwordArc(float baseArc)
    {
        return Mathf.Clamp(baseArc + SwordArcBonus, 1f, 360f);
    }

    public float GetSwordKnockback(float baseStrength)
    {
        return Mathf.Max(0f, baseStrength * SwordKnockbackMultiplier);
    }

    public float GetSwordFinisherMultiplier(float baseMultiplier)
    {
        return Mathf.Max(1f, baseMultiplier * SwordFinisherMultiplier);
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
            case UpgradeType.BloodAreaDamage:
                BloodAreaDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BloodAreaRadius:
                BloodAreaRadiusMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.BloodAreaDuration:
                BloodAreaDurationBonus += Mathf.Max(0f, upgrade.value);
                break;
            case UpgradeType.BloodAreaCooldown:
                BloodAreaCooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.BloodAreaTickRate:
                BloodAreaDamageIntervalMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.BloodAreaSlow:
                BloodAreaSlowBonus += Mathf.Max(0f, upgrade.value);
                break;
            case UpgradeType.BloodAreaCount:
                BloodAreaCountBonus += Mathf.Max(1, Mathf.RoundToInt(upgrade.value));
                break;
            case UpgradeType.ImplosionDamage:
                ImplosionDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.ImplosionRadius:
                ImplosionRadiusMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.ImplosionAttackSpeed:
                ImplosionCooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.ImplosionPull:
                ImplosionPullMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.ImplosionRange:
                ImplosionRangeMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.ImplosionCount:
                ImplosionCountBonus += Mathf.Max(1, Mathf.RoundToInt(upgrade.value));
                break;
            case UpgradeType.LightningDamage:
                LightningDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.LightningTargets:
                LightningTargetBonus += Mathf.Max(1, Mathf.RoundToInt(upgrade.value));
                break;
            case UpgradeType.LightningAttackSpeed:
                LightningCooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.LightningChainSpeed:
                LightningChainDelayMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.LightningRange:
                LightningRangeMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.Lightning2Damage:
                Lightning2DamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.Lightning2Radius:
                Lightning2RadiusMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.Lightning2AttackSpeed:
                Lightning2CooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.Lightning2StrikeCount:
                Lightning2StrikeCountBonus += Mathf.Max(1, Mathf.RoundToInt(upgrade.value));
                break;
            case UpgradeType.Lightning2StrikeSpeed:
                Lightning2StrikeIntervalMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.Lightning2Range:
                Lightning2RangeMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.SwordDamage:
                SwordDamageMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.SwordRange:
                SwordRangeMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.SwordCooldown:
                SwordCooldownMultiplier *= attackSpeedMultiplier;
                break;
            case UpgradeType.SwordAttackSpeed:
                SwordAnimationSpeedMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.SwordArc:
                SwordArcBonus += Mathf.Max(0f, upgrade.value);
                break;
            case UpgradeType.SwordKnockback:
                SwordKnockbackMultiplier *= percentageMultiplier;
                break;
            case UpgradeType.SwordFinisher:
                SwordFinisherMultiplier *= percentageMultiplier;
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
