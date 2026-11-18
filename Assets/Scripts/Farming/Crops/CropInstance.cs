using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class CropInstance : MonoBehaviour
{
    [SerializeField] private CropData cropData;
    [SerializeField] private SpriteRenderer cropVisual;
    [SerializeField] private bool debugGrowthLogging;
    [SerializeField] private bool needsWater = true;

    private CropManager owner;
    private SpriteRenderer waterIndicatorVisual;
    private Vector3Int plantedCell;
    private float plantedAt;
    private float growthPausedAt = -1f;
    private int currentGrowthStage = -1;
    private bool initialized;
    private bool harvested;

    public CropData Data => cropData;
    public Vector3Int PlantedCell => plantedCell;
    public int CurrentGrowthStage => currentGrowthStage;
    public bool NeedsWater => initialized && !harvested && needsWater;
    public bool IsWatered => initialized && !harvested && !needsWater;
    public bool CanGrow => initialized && !harvested && !needsWater;
    public bool IsMature => IsReadyToHarvest;
    public bool IsReadyToHarvest => CanGrow && cropData != null &&
                                    GetGrowthTime() - plantedAt >= cropData.TotalGrowthDuration;
    public bool IsHarvested => harvested;

    private void Awake()
    {
        CacheReferences();
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
    }

    private void Update()
    {
        if (!CanGrow || cropData == null || growthPausedAt >= 0f)
            return;

        float elapsed = Mathf.Max(0f, GetGrowthTime() - plantedAt);
        float duration = cropData.TotalGrowthDuration;

        // Use stages 1, 2, and 3 during growth; the mature sprite is shown only
        // when the full duration has elapsed. Stage 3 occupies the final quarter.
        int stage = elapsed >= duration
            ? 3
            : Mathf.Min(2, Mathf.FloorToInt((elapsed / duration) * 4f));
        SetGrowthStage(stage);
    }

    public bool Initialize(CropData data, Vector3Int cell, CropManager cropManager)
    {
        CacheReferences();
        if (initialized || data == null || !data.IsValid || cropVisual == null || cropManager == null)
            return false;

        cropData = data;
        plantedCell = cell;
        owner = cropManager;
        plantedAt = Time.time;
        growthPausedAt = SceneManager.GetActiveScene().name == "Famer" ? -1f : Time.time;
        initialized = true;
        harvested = false;
        needsWater = true;
        SetGrowthStage(0);
        CreateWaterIndicator();
        SetWaterIndicatorVisible(true);
        return cropVisual.sprite == cropData.GrowthStageSprites[0];
    }

    public bool TryWater()
    {
        if (!NeedsWater || cropData == null)
            return false;

        needsWater = false;
        // Growth begins on the successful watering action, not while the plant
        // waits for its first watering. Scene pause accounting remains separate.
        plantedAt = Time.time;
        SetWaterIndicatorVisible(false);
        UpdateGrowthStage();
        return true;
    }

    public bool TryMarkHarvested()
    {
        if (!IsReadyToHarvest || harvested)
            return false;

        harvested = true;
        SetWaterIndicatorVisible(false);
        return true;
    }

    private void OnDestroy()
    {
        if (owner != null)
            owner.NotifyCropDestroyed(this);
    }

    private void HandleActiveSceneChanged(Scene previousScene, Scene activeScene)
    {
        if (!initialized || harvested || gameObject.scene.name != "Famer")
            return;

        if (activeScene.name == "Famer")
        {
            if (growthPausedAt < 0f)
                return;

            plantedAt += Mathf.Max(0f, Time.time - growthPausedAt);
            growthPausedAt = -1f;
            UpdateGrowthStage();
            return;
        }

        if (growthPausedAt < 0f)
            growthPausedAt = Time.time;
    }

    private float GetGrowthTime()
    {
        return growthPausedAt >= 0f ? growthPausedAt : Time.time;
    }

    private void UpdateGrowthStage()
    {
        if (!CanGrow || cropData == null)
            return;

        float elapsed = Mathf.Max(0f, GetGrowthTime() - plantedAt);
        float duration = cropData.TotalGrowthDuration;
        int stage = elapsed >= duration
            ? 3
            : Mathf.Min(2, Mathf.FloorToInt((elapsed / duration) * 4f));
        SetGrowthStage(stage);
    }

    private void SetGrowthStage(int stage)
    {
        if (stage == currentGrowthStage || cropData == null || cropVisual == null ||
            cropData.GrowthStageSprites == null || stage < 0 || stage >= cropData.GrowthStageSprites.Length)
            return;

        currentGrowthStage = stage;
        Sprite nextSprite = cropData.GrowthStageSprites[stage];
        if (cropVisual.sprite != nextSprite)
            cropVisual.sprite = nextSprite;

        if (debugGrowthLogging)
        {
            string state = stage == 3 ? "ready to harvest" : $"growth stage {stage + 1}";
            Debug.Log($"{cropData.CropName} at {plantedCell}: {state}.", this);
        }
    }

    private void CacheReferences()
    {
        if (cropVisual == null)
            cropVisual = GetComponentInChildren<SpriteRenderer>(true);
    }

    private void CreateWaterIndicator()
    {
        if (waterIndicatorVisual != null || cropData == null || cropData.WaterIndicatorSprite == null)
            return;

        GameObject indicator = new GameObject("WaterIndicator");
        Transform indicatorTransform = indicator.transform;
        indicatorTransform.SetParent(transform, false);
        indicatorTransform.localPosition = new Vector3(0.42f, 0.72f, 0f);
        indicatorTransform.localScale = Vector3.one * 0.06f;

        waterIndicatorVisual = indicator.AddComponent<SpriteRenderer>();
        waterIndicatorVisual.sprite = cropData.WaterIndicatorSprite;
        if (cropVisual != null)
        {
            waterIndicatorVisual.sortingLayerID = cropVisual.sortingLayerID;
            waterIndicatorVisual.sortingOrder = cropVisual.sortingOrder + 1;
            waterIndicatorVisual.sharedMaterial = cropVisual.sharedMaterial;
        }
        waterIndicatorVisual.color = Color.white;
    }

    private void SetWaterIndicatorVisible(bool visible)
    {
        if (waterIndicatorVisual != null)
            waterIndicatorVisual.enabled = visible;
    }
}
