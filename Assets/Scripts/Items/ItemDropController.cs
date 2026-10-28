using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public sealed class ItemDropController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Player player;
    [SerializeField] private Tilemap waterTilemap;
    [SerializeField] private GameObject defaultWorldItemPrefab;
    // Famer's solid map obstacles are on Default. Keep this narrow so Player/UI
    // and other gameplay layers cannot reject a valid landing position.
    [SerializeField] private LayerMask blockingLayers = 1 << 0;

    [Header("Throw")]
    [SerializeField, Min(0.1f)] private float throwDistance = 1.2f;
    [SerializeField, Min(0.01f)] private float throwDuration = 0.3f;
    [SerializeField, Min(0f)] private float throwArcHeight = 0.4f;
    [SerializeField, Min(0)] private int landingBounceCount = 1;
    [SerializeField, Min(0f)] private float landingBounceHeight = 0.08f;
    [SerializeField, Min(0.01f)] private float landingBounceDuration = 0.12f;
    [SerializeField, Min(0f)] private float pickupDelayAfterDrop = 0.6f;

    [Header("Safe Landing")]
    [SerializeField, Min(0.01f)] private float obstacleCheckRadius = 0.18f;
    [SerializeField, Range(1, 8)] private int safeLocationSearchSteps = 4;
    [SerializeField] private bool debugLogging;

    private readonly List<Collider2D> overlapBuffer = new List<Collider2D>(24);
    private readonly List<RaycastHit2D> pathBuffer = new List<RaycastHit2D>(8);
    private ContactFilter2D blockingFilter;
    private ContactFilter2D pathFilter;
    private Collider2D playerCollider;
    private Collider2D lastBlockingCollider;
    private bool lastRejectedOutsideMapBounds;

    private void Awake()
    {
        ResolvePlayerReference();

        blockingFilter.useLayerMask = true;
        blockingFilter.layerMask = blockingLayers;
        blockingFilter.useTriggers = false;
        pathFilter = blockingFilter;
        pathFilter.useTriggers = false;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ResolvePlayerReference();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    public bool TryCreateDrop(ToolData item, out WorldItem worldItem)
    {
        ResolvePlayerReference();
        worldItem = null;
        string activeSceneName = SceneManager.GetActiveScene().name;
        bool isFarmScene = activeSceneName == "Famer";
        bool isGameplayScene = activeSceneName == "GamePlay";
        PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
        if ((!isFarmScene && !isGameplayScene) || item == null || player == null ||
            (isFarmScene && waterTilemap == null) || !item.CanBeDropped || (health != null && health.IsDead))
            return false;

        Vector2 facing = player.InputHandler != null ? player.InputHandler.FacingDirection : Vector2.down;
        if (facing.sqrMagnitude < 0.01f)
            facing = Vector2.down;
        facing.Normalize();

        if (debugLogging)
            Debug.Log($"[ItemDrop] Searching for a valid landing position for {item.ItemName}.", this);

        bool hasSafeLanding = isFarmScene
            ? TryFindSafeLandingPosition(facing, out Vector2 landingPosition)
            : TryFindSafeGameplayLandingPosition(facing, out landingPosition);
        if (!hasSafeLanding)
        {
            if (debugLogging)
            {
                if (lastBlockingCollider != null)
                    Debug.LogWarning($"[ItemDrop] Drop rejected: blocking collider '{lastBlockingCollider.name}'.", lastBlockingCollider);
                else if (lastRejectedOutsideMapBounds)
                    Debug.LogWarning("[ItemDrop] Drop rejected: the landing/path leaves the Famer map bounds.", this);
                else
                    Debug.LogWarning("[ItemDrop] Drop rejected: no clear landing position was found.", this);
            }
            return false;
        }

        GameObject prefab = item.WorldDropPrefab != null ? item.WorldDropPrefab : defaultWorldItemPrefab;
        if (prefab == null)
        {
            Debug.LogWarning($"No WorldItem prefab is assigned for '{item.ItemName}'.", this);
            return false;
        }

        GameObject instance = null;
        try
        {
            instance = Instantiate(prefab, landingPosition, Quaternion.identity);
            if (instance == null || !instance.TryGetComponent(out worldItem) || !worldItem.Initialize(item, pickupDelayAfterDrop))
            {
                if (instance != null)
                    Destroy(instance);
                worldItem = null;
                return false;
            }

            worldItem.PlayDropAnimation(player.transform.position, throwDuration, throwArcHeight,
                landingBounceCount, landingBounceHeight, landingBounceDuration);
            ItemPickupController pickup = player.GetComponent<ItemPickupController>();
            float pickupRadius = pickup != null ? pickup.PickupDetectionRadius : 1f;
            worldItem.RequireCollectorToLeaveBeforePickup(player.transform, pickupRadius);
            if (debugLogging)
                Debug.Log($"[ItemDrop] WorldItem spawned at {landingPosition} with {item.ItemName}.", instance);
            return true;
        }
        catch (System.Exception exception)
        {
            if (instance != null)
                Destroy(instance);
            worldItem = null;
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// Creates a harvest reward at a world position while preserving the shared
    /// WorldItem initialization, pickup delay, and drop animation behavior.
    /// </summary>
    public bool TryCreateRewardAt(ToolData item, Vector2 worldPosition, out WorldItem worldItem)
    {
        worldItem = null;
        if (SceneManager.GetActiveScene().name != "Famer" || item == null)
            return false;

        GameObject prefab = item.WorldDropPrefab != null ? item.WorldDropPrefab : defaultWorldItemPrefab;
        if (prefab == null)
        {
            Debug.LogWarning($"No WorldItem prefab is assigned for harvest reward '{item.ItemName}'.", this);
            return false;
        }

        GameObject instance = null;
        try
        {
            instance = Instantiate(prefab, worldPosition, Quaternion.identity);
            if (instance == null || !instance.TryGetComponent(out worldItem) ||
                !worldItem.Initialize(item, pickupDelayAfterDrop))
            {
                if (instance != null)
                    Destroy(instance);
                worldItem = null;
                return false;
            }

            // A short upward start gives harvest drops a small pop at the crop cell.
            worldItem.PlayDropAnimation(worldPosition + Vector2.up * 0.08f,
                0.16f, 0.08f, 1, 0.04f, 0.08f);
            return true;
        }
        catch (System.Exception exception)
        {
            if (instance != null)
                Destroy(instance);
            worldItem = null;
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// Returns a building material near the source building, searching for a
    /// walkable, unobstructed position before using the shared WorldItem flow.
    /// </summary>
    public bool TryCreateRewardNear(ToolData item, Vector2 worldPosition, int dropIndex,
        out WorldItem worldItem)
    {
        ResolvePlayerReference();
        worldItem = null;
        if (SceneManager.GetActiveScene().name != "Famer" || item == null ||
            waterTilemap == null || (item.WorldDropPrefab == null && defaultWorldItemPrefab == null))
            return false;

        float firstRadius = Mathf.Max(0.6f, obstacleCheckRadius * 2f + 0.2f);
        int ringCount = Mathf.Max(1, safeLocationSearchSteps);
        int directionOffset = ((dropIndex % 8) + 8) % 8;
        for (int ring = 0; ring < ringCount; ring++)
        {
            float radius = firstRadius + ring * 0.25f;
            for (int direction = 0; direction < 8; direction++)
            {
                float angle = (direction + directionOffset) * 45f * Mathf.Deg2Rad;
                Vector2 candidate = worldPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (!IsSafeLandingPosition(candidate))
                    continue;

                if (!TryCreateRewardAt(item, candidate, out worldItem))
                    return false;

                Player collector = player != null ? player : Player.Instance;
                if (collector != null)
                {
                    ItemPickupController pickupController = collector.GetComponent<ItemPickupController>();
                    float pickupRadius = pickupController != null
                        ? pickupController.PickupDetectionRadius
                        : 1f;
                    worldItem.RequireCollectorToLeaveBeforePickup(collector.transform, pickupRadius);
                }

                return true;
            }
        }

        worldItem = null;
        return false;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Famer")
            ResolvePlayerReference();
    }

    private void ResolvePlayerReference()
    {
        Player currentPlayer = Player.Instance;
        if (currentPlayer == null)
            return;

        player = currentPlayer;
        Collider2D currentCollider = player.GetComponent<Collider2D>();
        if (playerCollider != currentCollider)
            playerCollider = currentCollider;
    }

    private bool TryFindSafeLandingPosition(Vector2 facing, out Vector2 safePosition)
    {
        safePosition = default;
        if (player == null || waterTilemap == null)
            return false;

        lastBlockingCollider = null;
        lastRejectedOutsideMapBounds = false;

        Vector2 origin = player.transform.position;
        Vector2 lateral = new Vector2(-facing.y, facing.x);
        int steps = Mathf.Max(1, safeLocationSearchSteps);
        for (int i = 0; i < steps; i++)
        {
            float fraction = steps == 1 ? 1f : 1f - 0.18f * i;
            Vector2 forwardPoint = origin + facing * (throwDistance * fraction);
            for (int side = 0; side < 5; side++)
            {
                float sideOffset = side switch
                {
                    0 => 0f,
                    1 => -0.25f,
                    2 => 0.25f,
                    3 => -0.5f,
                    _ => 0.5f
                };
                Vector2 candidate = forwardPoint + lateral * sideOffset;
                if (IsSafeLandingPosition(candidate) && HasClearDropPath(candidate))
                {
                    safePosition = candidate;
                    return true;
                }
            }
        }

        return false;
    }

    private bool TryFindSafeGameplayLandingPosition(Vector2 facing, out Vector2 safePosition)
    {
        safePosition = default;
        if (player == null)
            return false;

        lastBlockingCollider = null;
        lastRejectedOutsideMapBounds = false;
        Vector2 origin = player.transform.position;
        Vector2 lateral = new Vector2(-facing.y, facing.x);
        int steps = Mathf.Max(1, safeLocationSearchSteps);
        for (int ring = 0; ring < steps; ring++)
        {
            float distance = Mathf.Max(0.35f, throwDistance * (1f - 0.18f * ring));
            for (int side = -2; side <= 2; side++)
            {
                Vector2 candidate = origin + facing * distance + lateral * (side * 0.25f);
                if (IsSafeGameplayLandingPosition(candidate))
                {
                    safePosition = candidate;
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsSafeGameplayLandingPosition(Vector2 position)
    {
        overlapBuffer.Clear();
        Physics2D.OverlapCircle(position, obstacleCheckRadius, blockingFilter, overlapBuffer);
        for (int i = 0; i < overlapBuffer.Count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null || !hit.enabled || hit.isTrigger || hit == playerCollider ||
                hit.attachedRigidbody == player.RB || hit.GetComponentInParent<WorldItem>() != null)
                continue;

            lastBlockingCollider ??= hit;
            return false;
        }

        return true;
    }

    private bool IsSafeLandingPosition(Vector2 position)
    {
        // Famer's Water tilemap is a full-scene background base, including cells
        // beneath walkable ground. Use its bounds for scene validity; the Block
        // TilemapCollider2D and configured obstacle mask identify the actual shore
        // and solid obstacles.
        Vector3Int cell = waterTilemap.WorldToCell(position);
        if (!waterTilemap.cellBounds.Contains(cell))
        {
            lastRejectedOutsideMapBounds = true;
            return false;
        }

        overlapBuffer.Clear();
        Physics2D.OverlapCircle(position, obstacleCheckRadius, blockingFilter, overlapBuffer);
        for (int i = 0; i < overlapBuffer.Count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null || !hit.enabled || hit.isTrigger || hit == playerCollider ||
                hit.GetComponentInParent<WorldItem>() != null)
                continue;

            // Remaining solid colliders on the configured obstacle layers are real blockers.
            lastBlockingCollider ??= hit;
            return false;
        }

        return true;
    }

    private bool HasClearDropPath(Vector2 landingPosition)
    {
        Vector2 playerPosition = player.transform.position;
        Vector2 direction = landingPosition - playerPosition;
        float distance = direction.magnitude;
        if (distance <= 0.01f)
            return false;

        direction /= distance;
        Vector2 pathStart = playerPosition;
        if (playerCollider != null)
            pathStart = playerCollider.ClosestPoint(playerPosition + direction * (distance + 1f)) + direction * 0.04f;

        float remainingDistance = Vector2.Distance(pathStart, landingPosition);
        if (remainingDistance <= 0f)
            return false;

        int boundsSamples = Mathf.CeilToInt(remainingDistance / 0.25f);
        for (int i = 1; i <= boundsSamples; i++)
        {
            Vector2 sample = Vector2.Lerp(pathStart, landingPosition, i / (float)boundsSamples);
            if (!waterTilemap.cellBounds.Contains(waterTilemap.WorldToCell(sample)))
            {
                lastRejectedOutsideMapBounds = true;
                return false;
            }
        }

        pathBuffer.Clear();
        Physics2D.Linecast(pathStart, landingPosition, pathFilter, pathBuffer);
        for (int i = 0; i < pathBuffer.Count; i++)
        {
            Collider2D hit = pathBuffer[i].collider;
            if (hit == null || hit == playerCollider || hit.isTrigger ||
                hit.GetComponentInParent<WorldItem>() != null || hit.attachedRigidbody == player.RB)
                continue;

            lastBlockingCollider ??= hit;
            return false;
        }

        return true;
    }
}
