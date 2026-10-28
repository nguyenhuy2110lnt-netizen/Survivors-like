using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class ItemPickupController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Player player;
    [SerializeField] private ToolHotbarManager inventory;

    [Header("Pickup")]
    [SerializeField, Min(0.1f)] private float pickupDetectionRadius = 1f;
    [SerializeField, Min(0.01f)] private float pickupAnimationDuration = 0.2f;
    [SerializeField, Min(0.01f)] private float overlapCheckInterval = 0.1f;
    [SerializeField] private LayerMask itemLayers = 1 << 0;
    [SerializeField] private bool debugLogging;

    private readonly List<Collider2D> overlapBuffer = new List<Collider2D>(48);
    private readonly HashSet<WorldItem> activePickups = new HashSet<WorldItem>();
    private readonly Dictionary<string, int> pendingPickupCounts = new Dictionary<string, int>();
    private ContactFilter2D itemFilter;
    private float nextOverlapCheck;

    public float PickupDetectionRadius => Mathf.Max(0.1f, pickupDetectionRadius);

    private void OnEnable()
    {
        if (SceneManager.GetActiveScene().name != "Famer")
        {
            enabled = false;
            return;
        }

        SceneManager.sceneLoaded += HandleSceneLoaded;
        ResolvePlayerReference();

        if (inventory != null)
            inventory.InventoryChanged += OnInventoryChanged;
        itemFilter.useLayerMask = true;
        itemFilter.layerMask = itemLayers;
        itemFilter.useTriggers = true;
        nextOverlapCheck = 0f;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (inventory != null)
            inventory.InventoryChanged -= OnInventoryChanged;
    }

    private void Update()
    {
        if (player == null)
            ResolvePlayerReference();

        if (SceneManager.GetActiveScene().name != "Famer" || player == null || inventory == null ||
            Time.time < nextOverlapCheck)
            return;

        nextOverlapCheck = Time.time + Mathf.Max(0.01f, overlapCheckInterval);
        overlapBuffer.Clear();
        Physics2D.OverlapCircle(player.transform.position, PickupDetectionRadius, itemFilter, overlapBuffer);

        for (int i = 0; i < overlapBuffer.Count; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null)
                continue;

            WorldItem item = hit.GetComponentInParent<WorldItem>();
            if (item == null || activePickups.Contains(item) || !item.CanPickup)
                continue;
            if (item.ItemData == null || string.IsNullOrWhiteSpace(item.ItemData.ItemId))
                continue;

            string itemId = item.ItemData.ItemId;
            pendingPickupCounts.TryGetValue(itemId, out int pendingCount);
            if (!inventory.CanAddItem(item.ItemData, pendingCount))
                continue;

            if (item.TryBeginPickup(inventory, player.transform, pickupAnimationDuration, OnPickupCompleted))
            {
                activePickups.Add(item);
                pendingPickupCounts[itemId] = pendingCount + 1;
                if (debugLogging)
                    Debug.Log($"[ItemPickup] Item detected in range: {item.ItemData.ItemName}.", item);
            }
        }
    }

    private void OnInventoryChanged()
    {
        nextOverlapCheck = 0f;
    }

    private void OnPickupCompleted(WorldItem item, bool added)
    {
        if (item != null)
        {
            activePickups.Remove(item);
            if (item.ItemData != null && !string.IsNullOrWhiteSpace(item.ItemData.ItemId) &&
                pendingPickupCounts.TryGetValue(item.ItemData.ItemId, out int pendingCount))
            {
                if (pendingCount <= 1)
                    pendingPickupCounts.Remove(item.ItemData.ItemId);
                else
                    pendingPickupCounts[item.ItemData.ItemId] = pendingCount - 1;
            }

            if (debugLogging)
            {
                string itemName = item.ItemData != null ? item.ItemData.ItemName : item.name;
                Debug.Log(added
                    ? $"[ItemPickup] Item successfully collected: {itemName}."
                    : $"[ItemPickup] Pickup failed; item remains on the ground: {itemName}.", this);
            }
        }

        nextOverlapCheck = 0f;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Famer")
            return;

        ResolvePlayerReference();
        nextOverlapCheck = 0f;
    }

    private void ResolvePlayerReference()
    {
        if (Player.Instance != null)
            player = Player.Instance;
    }

    private void OnDrawGizmosSelected()
    {
        if (player == null)
            return;

        Gizmos.color = new Color(1f, 0.82f, 0.2f, 0.65f);
        Gizmos.DrawWireSphere(player.transform.position, PickupDetectionRadius);
    }
}
