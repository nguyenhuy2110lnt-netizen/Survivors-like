using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CropData", menuName = "Farming/Crop Data")]
public sealed class CropData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string cropId;
    [SerializeField] private string cropName;

    [Header("Items")]
    [SerializeField] private ToolData seedItemData;
    [SerializeField] private ToolData harvestItemData;

    [Header("Growth")]
    [SerializeField] private Sprite[] growthStageSprites = Array.Empty<Sprite>();
    [SerializeField] private Sprite waterIndicatorSprite;
    [SerializeField, Min(0.1f)] private float totalGrowthDuration = 16f;
    [SerializeField, Min(1)] private int harvestQuantity = 1;
    [SerializeField] private FarmSoilManager.SoilCellState requiredSoilState = FarmSoilManager.SoilCellState.Tilled;
    [SerializeField] private GameObject cropPrefab;

    public string CropId => cropId;
    public string CropName => cropName;
    public ToolData SeedItemData => seedItemData;
    public ToolData HarvestItemData => harvestItemData;
    public Sprite[] GrowthStageSprites => growthStageSprites;
    public Sprite WaterIndicatorSprite => waterIndicatorSprite;
    public float TotalGrowthDuration => Mathf.Max(0.1f, totalGrowthDuration);
    public int HarvestQuantity => Mathf.Max(1, harvestQuantity);
    public FarmSoilManager.SoilCellState RequiredSoilState => requiredSoilState;
    public GameObject CropPrefab => cropPrefab;

    public bool IsValid
    {
        get
        {
            if (string.IsNullOrWhiteSpace(cropId) || string.IsNullOrWhiteSpace(cropName) ||
                seedItemData == null || seedItemData.Icon == null || harvestItemData == null ||
                waterIndicatorSprite == null || growthStageSprites == null ||
                growthStageSprites.Length < 4 || TotalGrowthDuration <= 0f || HarvestQuantity < 1)
                return false;

            for (int i = 0; i < 4; i++)
            {
                if (growthStageSprites[i] == null)
                    return false;
            }

            return harvestItemData.Icon != null;
        }
    }

    private void OnValidate()
    {
        totalGrowthDuration = Mathf.Max(0.1f, totalGrowthDuration);
        harvestQuantity = Mathf.Max(1, harvestQuantity);
    }
}
