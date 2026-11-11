using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class CropManager : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    [SerializeField] private FarmSoilManager soilManager;
    [SerializeField] private GameObject defaultCropPrefab;

    private readonly Dictionary<Vector3Int, CropInstance> cropsByCell = new Dictionary<Vector3Int, CropInstance>();

    public FarmSoilManager SoilManager => soilManager;

    public bool CanPlant(CropData data, Vector3Int cell)
    {
        return SceneManager.GetActiveScene().name == FarmSceneName &&
               data != null && data.IsValid && soilManager != null &&
               soilManager.CanPlant(cell) &&
               soilManager.IsTillableCell(cell) &&
               soilManager.GetSoilState(cell) == data.RequiredSoilState &&
               !HasCrop(cell) && (data.CropPrefab != null || defaultCropPrefab != null);
    }

    public bool TryGetCrop(Vector3Int cell, out CropInstance crop)
    {
        if (cropsByCell.TryGetValue(cell, out crop) && crop != null)
            return true;

        cropsByCell.Remove(cell);
        crop = null;
        return false;
    }

    public bool HasCrop(Vector3Int cell)
    {
        return TryGetCrop(cell, out _);
    }

    public bool TryPlant(CropData data, Vector3Int cell, out CropInstance crop)
    {
        crop = null;
        if (SceneManager.GetActiveScene().name == FarmSceneName &&
            !FarmSkillAccess.RequireLearned(FarmSkillIds.Farming))
            return false;
        if (!CanPlant(data, cell))
            return false;

        GameObject prefab = data.CropPrefab != null ? data.CropPrefab : defaultCropPrefab;
        GameObject instance = null;
        try
        {
            instance = Instantiate(prefab, soilManager.GetCellCenterWorld(cell), Quaternion.identity);
            if (instance == null || !instance.TryGetComponent(out crop) || !crop.Initialize(data, cell, this))
            {
                if (instance != null)
                    Destroy(instance);
                crop = null;
                return false;
            }

            instance.name = $"Crop_{data.CropId}_{cell.x}_{cell.y}";
            cropsByCell.Add(cell, crop);
            return true;
        }
        catch (System.Exception exception)
        {
            if (instance != null)
                Destroy(instance);
            crop = null;
            Debug.LogException(exception, this);
            return false;
        }
    }

    public void CancelPlant(CropInstance crop)
    {
        if (crop == null)
            return;

        if (cropsByCell.TryGetValue(crop.PlantedCell, out CropInstance registered) && registered == crop)
            cropsByCell.Remove(crop.PlantedCell);
        Destroy(crop.gameObject);
    }

    public bool TryCompleteHarvest(CropInstance crop)
    {
        if (crop == null || soilManager == null || !crop.IsReadyToHarvest || crop.IsHarvested ||
            !cropsByCell.TryGetValue(crop.PlantedCell, out CropInstance registered) || registered != crop ||
            !soilManager.CanResetToUntilled(crop.PlantedCell))
            return false;

        // Reset only after reward creation has succeeded. If the soil operation
        // cannot complete, the mature crop stays registered and harvestable.
        if (!soilManager.ResetToUntilled(crop.PlantedCell))
            return false;
        if (!crop.TryMarkHarvested())
            return false;

        cropsByCell.Remove(crop.PlantedCell);
        Destroy(crop.gameObject);
        return true;
    }

    public void NotifyCropDestroyed(CropInstance crop)
    {
        if (crop != null && cropsByCell.TryGetValue(crop.PlantedCell, out CropInstance registered) && registered == crop)
            cropsByCell.Remove(crop.PlantedCell);
    }
}
