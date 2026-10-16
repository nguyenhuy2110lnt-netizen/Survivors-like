using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public sealed class FarmSoilManager : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    public enum SoilCellState
    {
        Untilled,
        Tilled
    }

    [Header("Tilemaps")]
    [SerializeField] private Tilemap groundObjects;
    [SerializeField] private Tilemap tilledSoil;
    [SerializeField] private Tilemap farmGridPreview;
    [SerializeField] private Tilemap hoverCellPreview;

    [Header("Soil Tiles")]
    [Tooltip("Only these exact Ground Objects tiles can be tilled. Add only inner soil tiles, never border or corner tiles.")]
    [SerializeField] private TileBase[] tillableInnerSoilTiles = System.Array.Empty<TileBase>();
    [SerializeField] private TileBase tilledSoilTile;

    [Header("Hoe Preview Tiles")]
    [SerializeField] private TileBase gridCellTile;
    [SerializeField] private TileBase hoverCellTile;

    private readonly Dictionary<Vector3Int, SoilCellState> soilStates = new Dictionary<Vector3Int, SoilCellState>();
    private HashSet<TileBase> tillableTileLookup;
    private bool gridPreviewVisible;
    private bool hasHoveredCell;
    private Vector3Int lastHoveredCell;

    public Tilemap GroundObjects => groundObjects;

    private void Awake()
    {
        RebuildTillableTileLookup();
        RebuildGridPreview();
        SetGridPreviewVisible(false);
    }

    private void OnValidate()
    {
        tillableTileLookup = null;
    }

    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        return groundObjects != null ? groundObjects.WorldToCell(worldPosition) : Vector3Int.zero;
    }

    public Vector3 GetCellCenterWorld(Vector3Int cellPosition)
    {
        return groundObjects != null ? groundObjects.GetCellCenterWorld(cellPosition) : Vector3.zero;
    }

    public bool IsTillableCell(Vector3Int cellPosition)
    {
        if (groundObjects == null)
            return false;

        EnsureTillableTileLookup();
        TileBase groundTile = groundObjects.GetTile(cellPosition);
        return groundTile != null && tillableTileLookup.Contains(groundTile);
    }

    public bool IsTilled(Vector3Int cellPosition)
    {
        if (soilStates.TryGetValue(cellPosition, out SoilCellState state) && state == SoilCellState.Tilled)
            return true;

        return tilledSoil != null && tilledSoil.HasTile(cellPosition);
    }

    public SoilCellState GetSoilState(Vector3Int cellPosition)
    {
        return IsTilled(cellPosition) ? SoilCellState.Tilled : SoilCellState.Untilled;
    }

    public bool CanTill(Vector3Int cellPosition)
    {
        return SceneManager.GetActiveScene().name == FarmSceneName &&
               tilledSoil != null && tilledSoilTile != null &&
               IsTillableCell(cellPosition) && !IsTilled(cellPosition);
    }

    public bool Till(Vector3Int cellPosition)
    {
        if (!CanTill(cellPosition))
            return false;

        // The original Ground Objects tile remains untouched beneath this transparent overlay.
        tilledSoil.SetTile(cellPosition, tilledSoilTile);
        soilStates[cellPosition] = SoilCellState.Tilled;
        return true;
    }

    public void SetGridPreviewVisible(bool visible)
    {
        gridPreviewVisible = visible;
        if (farmGridPreview != null)
        {
            TilemapRenderer gridRenderer = farmGridPreview.GetComponent<TilemapRenderer>();
            if (gridRenderer != null)
                gridRenderer.enabled = visible;
        }

        if (!visible)
            ClearHoverPreview();
    }

    public void ShowHoverPreview(Vector3Int cellPosition)
    {
        if (!gridPreviewVisible || hoverCellPreview == null || hoverCellTile == null || !CanTill(cellPosition))
        {
            ClearHoverPreview();
            return;
        }

        if (!hasHoveredCell || lastHoveredCell != cellPosition)
        {
            hoverCellPreview.ClearAllTiles();
            hoverCellPreview.SetTile(cellPosition, hoverCellTile);
            lastHoveredCell = cellPosition;
            hasHoveredCell = true;
        }

        TilemapRenderer hoverRenderer = hoverCellPreview.GetComponent<TilemapRenderer>();
        if (hoverRenderer != null)
            hoverRenderer.enabled = true;
    }

    public void ClearHoverPreview()
    {
        if (hoverCellPreview != null)
        {
            if (hasHoveredCell)
                hoverCellPreview.ClearAllTiles();

            TilemapRenderer hoverRenderer = hoverCellPreview.GetComponent<TilemapRenderer>();
            if (hoverRenderer != null)
                hoverRenderer.enabled = false;
        }

        hasHoveredCell = false;
    }

    private void RebuildGridPreview()
    {
        if (farmGridPreview == null || groundObjects == null || gridCellTile == null)
            return;

        farmGridPreview.ClearAllTiles();
        // Tilemap bounds are only a search area; tile identity is the allow-list that
        // excludes every decorative edge/corner and all non-farm terrain.
        foreach (Vector3Int cellPosition in groundObjects.cellBounds.allPositionsWithin)
        {
            if (IsTillableCell(cellPosition))
                farmGridPreview.SetTile(cellPosition, gridCellTile);
        }
    }

    private void EnsureTillableTileLookup()
    {
        if (tillableTileLookup == null)
            RebuildTillableTileLookup();
    }

    private void RebuildTillableTileLookup()
    {
        tillableTileLookup = new HashSet<TileBase>();
        if (tillableInnerSoilTiles == null)
            return;

        foreach (TileBase tile in tillableInnerSoilTiles)
        {
            if (tile != null)
                tillableTileLookup.Add(tile);
        }
    }
}
