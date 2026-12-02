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
