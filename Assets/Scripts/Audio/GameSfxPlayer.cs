using UnityEngine;

public static class GameSfxPlayer
{
    private const string SkillLearnResource = "SoundEffects/SkillLearn";
    private const string SkillTabSwitchResource = "SoundEffects/SkillTabSwitch";
    private const string HoeImpactResource = "SoundEffects/HoeImpact";
    private const string SeedPlantResource = "SoundEffects/SeedPlant";
    private const string WateringResource = "SoundEffects/Watering";
    private const string HarvestResource = "SoundEffects/Harvest";
    private const string ItemPickupResource = "SoundEffects/ItemPickup";
    private const string SkillSelectResource = "SoundEffects/SkillSelect";
    private const string SkillLockedResource = "SoundEffects/SkillLocked";
    private const string TreeChopResource = "SoundEffects/TreeChop";
    private const string BuildingSelectResource = "SoundEffects/BuildingSelect";
    private const string BuildingPlaceResource = "SoundEffects/BuildingPlace";
    private const string InsufficientMaterialsResource = "SoundEffects/InsufficientMaterials";
    private const string BuildingDemolishResource = "SoundEffects/BuildingDemolish";
    private const string DoorOpenResource = "SoundEffects/DoorOpen";
    private const string DoorCloseResource = "SoundEffects/DoorClose";
    private const string TeleportStartResource = "SoundEffects/TeleportStart";
    private const string TeleportExitResource = "SoundEffects/TeleportExit";
    private const string AreaWeaponPulseResource = "SoundEffects/AreaWeaponPulse";
    private const string EnemyDeathResource = "SoundEffects/EnemyDeath";
    private const string BallWeaponShotResource = "SoundEffects/BallWeaponShot";
    private const string BloodWeaponShotResource = "SoundEffects/BloodWeaponShot";
    private const string LightningStrikeResource = "SoundEffects/LightningStrike";
    private const string Lightning2ImpactResource = "SoundEffects/Lightning2Impact";
    private const string SwordSlashResource = "SoundEffects/SwordSlash";
    private const string BloodAreaCastResource = "SoundEffects/BloodAreaCast";
    private const string PlayerLevelUpResource = "SoundEffects/PlayerLevelUp";
    private const string UpgradeChoiceResource = "SoundEffects/UpgradeChoice";
    private const string PlayerDeathResource = "SoundEffects/PlayerDeath";
    private const string BackToFarmResource = "SoundEffects/BackToFarm";

    private static AudioClip skillLearnClip;
    private static AudioClip skillTabSwitchClip;
    private static AudioClip hoeImpactClip;
    private static AudioClip seedPlantClip;
    private static AudioClip wateringClip;
    private static AudioClip harvestClip;
    private static AudioClip itemPickupClip;
    private static AudioClip skillSelectClip;
    private static AudioClip skillLockedClip;
    private static AudioClip treeChopClip;
    private static AudioClip buildingSelectClip;
    private static AudioClip buildingPlaceClip;
    private static AudioClip insufficientMaterialsClip;
    private static AudioClip buildingDemolishClip;
    private static AudioClip doorOpenClip;
    private static AudioClip doorCloseClip;
    private static AudioClip teleportStartClip;
    private static AudioClip teleportExitClip;
    private static AudioClip areaWeaponPulseClip;
    private static AudioClip enemyDeathClip;
    private static AudioClip ballWeaponShotClip;
    private static AudioClip bloodWeaponShotClip;
    private static AudioClip lightningStrikeClip;
    private static AudioClip lightning2ImpactClip;
    private static AudioClip swordSlashClip;
    private static AudioClip bloodAreaCastClip;
    private static AudioClip playerLevelUpClip;
    private static AudioClip upgradeChoiceClip;
    private static AudioClip playerDeathClip;
    private static AudioClip backToFarmClip;
    private static AudioSource sharedAudioSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (skillLearnClip == null)
            skillLearnClip = Resources.Load<AudioClip>(SkillLearnResource);
        if (skillTabSwitchClip == null)
            skillTabSwitchClip = Resources.Load<AudioClip>(SkillTabSwitchResource);
        if (hoeImpactClip == null)
            hoeImpactClip = Resources.Load<AudioClip>(HoeImpactResource);
        if (seedPlantClip == null)
            seedPlantClip = Resources.Load<AudioClip>(SeedPlantResource);
        if (wateringClip == null)
            wateringClip = Resources.Load<AudioClip>(WateringResource);
        if (harvestClip == null)
            harvestClip = Resources.Load<AudioClip>(HarvestResource);
        if (itemPickupClip == null)
            itemPickupClip = Resources.Load<AudioClip>(ItemPickupResource);
        if (skillSelectClip == null)
            skillSelectClip = Resources.Load<AudioClip>(SkillSelectResource);
        if (skillLockedClip == null)
            skillLockedClip = Resources.Load<AudioClip>(SkillLockedResource);
        if (treeChopClip == null)
            treeChopClip = Resources.Load<AudioClip>(TreeChopResource);
        if (buildingSelectClip == null)
            buildingSelectClip = Resources.Load<AudioClip>(BuildingSelectResource);
        if (buildingPlaceClip == null)
            buildingPlaceClip = Resources.Load<AudioClip>(BuildingPlaceResource);
        if (insufficientMaterialsClip == null)
            insufficientMaterialsClip = Resources.Load<AudioClip>(InsufficientMaterialsResource);
        if (buildingDemolishClip == null)
            buildingDemolishClip = Resources.Load<AudioClip>(BuildingDemolishResource);
        if (doorOpenClip == null)
            doorOpenClip = Resources.Load<AudioClip>(DoorOpenResource);
        if (doorCloseClip == null)
            doorCloseClip = Resources.Load<AudioClip>(DoorCloseResource);
        if (teleportStartClip == null)
            teleportStartClip = Resources.Load<AudioClip>(TeleportStartResource);
        if (teleportExitClip == null)
            teleportExitClip = Resources.Load<AudioClip>(TeleportExitResource);
        if (areaWeaponPulseClip == null)
            areaWeaponPulseClip = Resources.Load<AudioClip>(AreaWeaponPulseResource);
        if (enemyDeathClip == null)
            enemyDeathClip = Resources.Load<AudioClip>(EnemyDeathResource);
        if (ballWeaponShotClip == null)
            ballWeaponShotClip = Resources.Load<AudioClip>(BallWeaponShotResource);
        if (bloodWeaponShotClip == null)
            bloodWeaponShotClip = Resources.Load<AudioClip>(BloodWeaponShotResource);
        if (lightningStrikeClip == null)
            lightningStrikeClip = Resources.Load<AudioClip>(LightningStrikeResource);
        if (lightning2ImpactClip == null)
            lightning2ImpactClip = Resources.Load<AudioClip>(Lightning2ImpactResource);
        if (swordSlashClip == null)
            swordSlashClip = Resources.Load<AudioClip>(SwordSlashResource);
        if (bloodAreaCastClip == null)
            bloodAreaCastClip = Resources.Load<AudioClip>(BloodAreaCastResource);
        if (playerLevelUpClip == null)
            playerLevelUpClip = Resources.Load<AudioClip>(PlayerLevelUpResource);
        if (upgradeChoiceClip == null)
            upgradeChoiceClip = Resources.Load<AudioClip>(UpgradeChoiceResource);
        if (playerDeathClip == null)
            playerDeathClip = Resources.Load<AudioClip>(PlayerDeathResource);
        if (backToFarmClip == null)
            backToFarmClip = Resources.Load<AudioClip>(BackToFarmResource);

        if (sharedAudioSource != null)
            return;

        GameObject audioObject = new GameObject("Game SFX Player");
        Object.DontDestroyOnLoad(audioObject);

        sharedAudioSource = audioObject.AddComponent<AudioSource>();
        sharedAudioSource.playOnAwake = false;
        sharedAudioSource.spatialBlend = 0f;
        sharedAudioSource.volume = 1f;
    }

    public static void PlaySkillLearn()
    {
        Play(skillLearnClip, 0.8f);
    }

    public static void PlaySkillTabSwitch()
    {
        Play(skillTabSwitchClip, 0.65f);
    }

    public static void PlayHoeImpact()
    {
        Play(hoeImpactClip, 0.8f);
    }

    public static void PlaySeedPlant()
    {
        Play(seedPlantClip, 0.7f);
    }

    public static void PlayWatering()
    {
        Play(wateringClip, 0.7f);
    }

    public static void PlayHarvest()
    {
        Play(harvestClip, 0.75f);
    }

    public static void PlayItemPickup()
    {
        Play(itemPickupClip, 0.75f);
    }

    public static void PlaySkillSelect()
    {
        Play(skillSelectClip, 0.45f);
    }

    public static void PlaySkillLocked()
    {
        Play(skillLockedClip, 0.65f);
    }

    public static void PlayTreeChop()
    {
        Play(treeChopClip, 0.8f);
    }

    public static void PlayBuildingSelect()
    {
        Play(buildingSelectClip, 0.55f);
    }

    public static void PlayBuildingPlace()
    {
        Play(buildingPlaceClip, 0.8f);
    }

    public static void PlayInsufficientMaterials()
    {
        Play(insufficientMaterialsClip, 0.7f);
    }

    public static void PlayBuildingDemolish()
    {
        Play(buildingDemolishClip, 0.85f);
    }

    public static void PlayDoorOpen()
    {
        Play(doorOpenClip, 0.75f);
    }

    public static void PlayDoorClose()
    {
        Play(doorCloseClip, 0.75f);
    }

    public static void PlayTeleportStart()
    {
        Play(teleportStartClip, 0.75f);
    }

    public static void PlayTeleportExit()
    {
        Play(teleportExitClip, 0.6f);
    }

    public static void PlayAreaWeaponPulse()
    {
        Play(areaWeaponPulseClip, 0.7f);
    }

    public static void PlayEnemyDeath()
    {
        Play(enemyDeathClip, 0.45f);
    }

    public static void PlayBallWeaponShot()
    {
        Play(ballWeaponShotClip, 0.65f);
    }

    public static void PlayBloodWeaponShot()
    {
        Play(bloodWeaponShotClip, 0.65f);
    }

    public static void PlayLightningStrike()
    {
        Play(lightningStrikeClip, 0.55f);
    }

    public static void PlayLightning2Impact()
    {
        Play(lightning2ImpactClip, 0.58f);
    }

    public static void PlaySwordSlash()
    {
        Play(swordSlashClip, 0.5f);
    }

    public static void PlayBloodAreaCast()
    {
        Play(bloodAreaCastClip, 0.5f);
    }

    public static void PlayPlayerLevelUp()
    {
        Play(playerLevelUpClip, 0.75f);
    }

    public static void PlayUpgradeChoice()
    {
        Play(upgradeChoiceClip, 0.6f);
    }

    public static void PlayPlayerDeath()
    {
        Play(playerDeathClip, 0.8f);
    }

    public static void PlayBackToFarm()
    {
        Play(backToFarmClip, 0.65f);
    }

    private static void Play(AudioClip clip, float volume)
    {
        if (clip == null)
        {
            Debug.LogWarning("A requested game sound effect could not be loaded from Resources.");
            return;
        }

        if (sharedAudioSource == null)
            Initialize();

        if (sharedAudioSource != null)
            sharedAudioSource.PlayOneShot(clip, volume);
    }
}
