using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public sealed class FarmTreeSpawnManager : MonoBehaviour
{
    private const string FarmSceneName = "Famer";
    private const float TreeFootprintInset = 0.02f;
    private const float WorldItemSearchRadius = 0.2f;

    [Header("Farm Tilemaps")]
    [SerializeField] private Tilemap backgroundTilemap;
    [SerializeField] private Tilemap waterTilemap;
    [SerializeField] private Tilemap[] blockedTilemaps = System.Array.Empty<Tilemap>();
    [SerializeField] private FarmSoilManager soilManager;

    [Header("Tree Setup")]
    [SerializeField] private FarmTreeInstance treePrefab;
    [SerializeField] private FarmTreeData[] treeTypes = System.Array.Empty<FarmTreeData>();
    [SerializeField] private ToolData woodItem;
    [SerializeField] private ItemDropController itemDropController;
    [SerializeField] private Transform treeContainer;
    [SerializeField, Min(1)] private int maximumTreeCount = 2;
    [SerializeField, Min(1)] private int maximumSpawnAttempts = 128;
    [SerializeField] private Vector2 treeBlockerSize = new Vector2(0.88f, 0.88f);
    [SerializeField] private LayerMask blockingLayers = -1;

    [Header("Wood Drop Search")]
    [SerializeField, Min(1)] private int dropSearchRings = 4;
    [SerializeField, Range(8, 32)] private int dropDirectionsPerRing = 16;

    private static FarmTreeSpawnManager instance;
    private readonly List<Vector3Int> candidateCells = new List<Vector3Int>(1200);
    private readonly List<Vector2> safeDropPositions = new List<Vector2>(8);
    private bool spawnWarningLogged;

    public static FarmTreeSpawnManager Instance => instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("A second FarmTreeSpawnManager is active; the duplicate has been disabled.", this);
            enabled = false;
            return;
        }

        instance = this;
        if (treeContainer == null)
            treeContainer = transform;
        if (soilManager == null)
            soilManager = GetComponent<FarmSoilManager>();
    }

    private void Start()
    {
        if (gameObject.scene.name == FarmSceneName && SceneManager.GetActiveScene().name == FarmSceneName)
            EnsureMaximumPopulation();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static void EnsureTreesAfterFarmReturn()
    {
        if (instance != null)
            instance.EnsureMaximumPopulation();
    }

    public bool IsValidGroundFootprint(Vector2 center, Vector2 halfExtents)
    {
        if (backgroundTilemap == null || waterTilemap == null)
            return false;

        // Sample the corners, side centers, and center of the whole footprint.
        // This prevents sprites or drops from straddling the shore at the map edge.
        float insetX = Mathf.Min(TreeFootprintInset, halfExtents.x * 0.25f);
        float insetY = Mathf.Min(TreeFootprintInset, halfExtents.y * 0.25f);
        Vector2[] samples =
        {
            center,
            center + new Vector2(-halfExtents.x + insetX, -halfExtents.y + insetY),
            center + new Vector2( halfExtents.x - insetX, -halfExtents.y + insetY),
            center + new Vector2(-halfExtents.x + insetX,  halfExtents.y - insetY),
            center + new Vector2( halfExtents.x - insetX,  halfExtents.y - insetY),
            center + new Vector2(-halfExtents.x + insetX, 0f),
            center + new Vector2( halfExtents.x - insetX, 0f),
            center + new Vector2(0f, -halfExtents.y + insetY),
            center + new Vector2(0f,  halfExtents.y - insetY)
        };

        for (int i = 0; i < samples.Length; i++)
        {
            Vector3Int cell = backgroundTilemap.WorldToCell(samples[i]);
            if (!IsLandSurfaceCell(cell))
                return false;
        }

        return true;
    }

    public bool TryCreateWoodDrops(FarmTreeInstance sourceTree, int quantity, ToolData item,
        ItemDropController dropController)
    {
        if (sourceTree == null || quantity < 1 || item == null || dropController == null ||
            SceneManager.GetActiveScene().name != FarmSceneName)
            return false;

        safeDropPositions.Clear();
        Vector2 searchCenter = (Vector2)sourceTree.transform.position;
        int directions = Mathf.Max(8, dropDirectionsPerRing);
        for (int ring = 0; ring < Mathf.Max(1, dropSearchRings) && safeDropPositions.Count < quantity; ring++)
        {
            float radius = 0.72f + ring * 0.24f;
            for (int direction = 0; direction < directions && safeDropPositions.Count < quantity; direction++)
            {
                float angle = direction * (Mathf.PI * 2f / directions);
                Vector2 candidate = searchCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (!IsSafeWoodDropPosition(candidate, sourceTree))
                    continue;

                bool tooCloseToReservedPosition = false;
                for (int i = 0; i < safeDropPositions.Count; i++)
                {
                    if ((safeDropPositions[i] - candidate).sqrMagnitude < 0.36f * 0.36f)
                    {
                        tooCloseToReservedPosition = true;
                        break;
                    }
                }

                if (!tooCloseToReservedPosition)
                    safeDropPositions.Add(candidate);
            }
        }

        if (safeDropPositions.Count < quantity)
            return false;

        List<WorldItem> createdDrops = new List<WorldItem>(quantity);
        for (int i = 0; i < quantity; i++)
        {
            if (!dropController.TryCreateRewardAt(item, safeDropPositions[i], out WorldItem worldItem))
            {
                for (int j = 0; j < createdDrops.Count; j++)
                {
                    if (createdDrops[j] != null)
                        createdDrops[j].Discard();
                }

                return false;
            }

            createdDrops.Add(worldItem);
        }

        return true;
    }

    private void EnsureMaximumPopulation()
    {
        if (!enabled || !gameObject.scene.IsValid() || !gameObject.scene.isLoaded ||
            gameObject.scene.name != FarmSceneName || SceneManager.GetActiveScene().name != FarmSceneName)
            return;

        if (!ValidateSetup())
            return;

        int existingCount = CountLivingTrees();
        while (existingCount < Mathf.Max(1, maximumTreeCount))
        {
            if (!TrySpawnOneTree())
                break;
            existingCount++;
        }
    }

    private int CountLivingTrees()
    {
        if (treeContainer == null)
            return 0;

        FarmTreeInstance[] trees = treeContainer.GetComponentsInChildren<FarmTreeInstance>(true);
        int count = 0;
        for (int i = 0; i < trees.Length; i++)
        {
            if (trees[i] != null && trees[i].IsAlive)
                count++;
        }

        return count;
    }

    private bool TrySpawnOneTree()
    {
        candidateCells.Clear();
        BoundsInt bounds = backgroundTilemap.cellBounds;
        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (IsValidTreeCell(cell))
                candidateCells.Add(cell);
        }

        if (candidateCells.Count == 0)
        {
            LogSpawnWarning("BackGround contains no eligible land cells for trees.");
            return false;
        }

        int maxAttempts = Mathf.Min(candidateCells.Count, Mathf.Max(1, maximumSpawnAttempts));
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            int selectedIndex = Random.Range(attempt, candidateCells.Count);
            (candidateCells[attempt], candidateCells[selectedIndex]) =
                (candidateCells[selectedIndex], candidateCells[attempt]);

            Vector3Int cell = candidateCells[attempt];
            Vector3 position = backgroundTilemap.GetCellCenterWorld(cell);
            if (!IsValidTreeCell(cell) || IsOccupied(position))
                continue;

            FarmTreeData data = treeTypes[Random.Range(0, treeTypes.Length)];
            if (data == null || !data.IsValid)
                continue;

            FarmTreeInstance tree = Instantiate(treePrefab, position, Quaternion.identity, treeContainer);
            if (tree == null || !tree.Initialize(data, this, woodItem, ResolveItemDropController()))
            {
                if (tree != null)
                    Destroy(tree.gameObject);
                LogSpawnWarning("Tree prefab could not initialize; check its SpriteRenderer, colliders, and item drop reference.");
                return false;
            }

            return true;
        }

        LogSpawnWarning("No unoccupied BackGround cell passed the land, water, soil, and physics checks.");
        return false;
    }

    private bool IsValidTreeCell(Vector3Int cell)
    {
        if (!IsLandSurfaceCell(cell))
            return false;

        // Keep a one-cell safety margin from the BackGround shoreline. Edge
        // tile sprites can contain transparent water-facing pixels even though
        // their cell is occupied; requiring all eight neighboring cells to be
        // land prevents a tree canopy from visually straddling that edge.
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (!IsLandSurfaceCell(cell + new Vector3Int(x, y, 0)))
                    return false;
            }
        }

        if (soilManager != null && soilManager.IsTillableCell(cell))
            return false;

        if (blockedTilemaps != null)
        {
            for (int i = 0; i < blockedTilemaps.Length; i++)
            {
                Tilemap tilemap = blockedTilemaps[i];
                if (tilemap != null && tilemap.HasTile(cell))
                    return false;
            }
        }

        return true;
    }

    private bool IsLandSurfaceCell(Vector3Int cell)
    {
        if (backgroundTilemap == null || waterTilemap == null)
            return false;

        TileBase groundTile = backgroundTilemap.GetTile(cell);
        if (groundTile == null)
            return false;

        // Water is a filled underlay beneath the island in this scene. Its tile
        // is Water_2 while every BackGround tile is a Grass tile. A shared cell
        // is land only when BackGround contains a distinct ground surface tile;
        // a Water-only cell or an actual Water_2 tile on BackGround is rejected.
        TileBase waterTile = waterTilemap.GetTile(cell);
        return waterTile == null || groundTile != waterTile;
    }

    private bool IsOccupied(Vector3 center)
    {
        Vector2 probeSize = new Vector2(
            Mathf.Max(0.1f, treeBlockerSize.x),
            Mathf.Max(0.1f, treeBlockerSize.y));
        // The tree data composes sprite cells into a two-row image. Check the
        // combined visual footprint above the trunk-row origin, not only its root.
        Vector2 footprintCenter = (Vector2)center + Vector2.up * 0.5f;
        if (!IsValidGroundFootprint(footprintCenter, probeSize * 0.5f))
            return true;

        Collider2D[] overlaps = Physics2D.OverlapBoxAll(footprintCenter, probeSize, 0f, blockingLayers);
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider2D overlap = overlaps[i];
            if (overlap != null && overlap.enabled)
                return true;
        }

        // Crops do not have colliders in the current Crop prefab, so check their
        // authored/runtime transforms explicitly alongside Physics2D blockers.
        CropInstance[] crops = Object.FindObjectsByType<CropInstance>(FindObjectsSortMode.None);
        Vector2 half = probeSize * 0.5f;
        for (int i = 0; i < crops.Length; i++)
        {
            CropInstance crop = crops[i];
            if (crop == null || crop.gameObject.scene.name != FarmSceneName)
                continue;

            Vector2 cropPosition = crop.transform.position;
            if (Mathf.Abs(cropPosition.x - footprintCenter.x) < half.x + 0.45f &&
                Mathf.Abs(cropPosition.y - footprintCenter.y) < half.y + 0.45f)
                return true;
        }

        return false;
    }

    private bool IsSafeWoodDropPosition(Vector2 candidate, FarmTreeInstance sourceTree)
    {
        if (!IsValidGroundFootprint(candidate, Vector2.one * WorldItemSearchRadius))
            return false;

        Vector3Int cell = backgroundTilemap.WorldToCell(candidate);
        if (blockedTilemaps != null)
        {
            for (int i = 0; i < blockedTilemaps.Length; i++)
            {
                Tilemap tilemap = blockedTilemaps[i];
                if (tilemap != null && tilemap.HasTile(cell))
                    return false;
            }
        }

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(candidate, WorldItemSearchRadius, blockingLayers);
        Player player = Player.Instance;
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider2D overlap = overlaps[i];
            if (overlap == null || !overlap.enabled)
                continue;

            // Allow the collector to be close enough for the existing automatic
            // pickup flow; all other colliders, including the tree, remain blockers.
            if (player != null && overlap.GetComponentInParent<Player>() == player)
                continue;

            return false;
        }

        return true;
    }

    private ItemDropController ResolveItemDropController()
    {
        if (itemDropController != null)
            return itemDropController;

        return Object.FindFirstObjectByType<ItemDropController>();
    }

    private bool ValidateSetup()
    {
        if (backgroundTilemap == null || waterTilemap == null || treePrefab == null ||
            treeTypes == null || treeTypes.Length == 0 || woodItem == null)
        {
            LogSpawnWarning("Assign BackGround, Water, Tree Prefab, tree data assets, and the existing Tool_04 wood ToolData.");
            return false;
        }

        bool hasValidTreeData = false;
        for (int i = 0; i < treeTypes.Length; i++)
        {
            if (treeTypes[i] != null && treeTypes[i].IsValid)
            {
                hasValidTreeData = true;
                break;
            }
        }

        if (!hasValidTreeData)
        {
            LogSpawnWarning("Tree data has no valid tree sprites.");
            return false;
        }

        if (ResolveItemDropController() == null)
        {
            LogSpawnWarning("The existing ItemDropController is missing from the Farm scene.");
            return false;
        }

        return true;
    }

    private void LogSpawnWarning(string message)
    {
        if (spawnWarningLogged)
            return;

        spawnWarningLogged = true;
        Debug.LogWarning($"[Farm Trees] {message}", this);
    }

    private void OnDrawGizmosSelected()
    {
        if (backgroundTilemap == null)
            return;

        Gizmos.color = new Color(0.2f, 0.9f, 0.2f, 0.65f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f,
            new Vector3(treeBlockerSize.x, treeBlockerSize.y, 0f));
    }
}
