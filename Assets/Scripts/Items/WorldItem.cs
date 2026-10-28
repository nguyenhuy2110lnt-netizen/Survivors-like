using System;
using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class WorldItem : MonoBehaviour
{
    [Header("Item Data")]
    [SerializeField] private ToolData itemData;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer itemVisual;
    [SerializeField] private SpriteRenderer itemShadow;
    [SerializeField] private CircleCollider2D pickupCollider;

    [Header("Ground Idle")]
    [SerializeField, Min(0f)] private float bobAmplitude = 0.06f;
    [SerializeField, Min(0.1f)] private float bobCycleDuration = 1.2f;

    private float pickupAllowedAt;
    private float lifetimeExpiresAt = float.PositiveInfinity;
    private bool isThrowing;
    private bool isCollecting;
    private bool initializedAtRuntime;
    private bool waitingForCollectorToLeave;
    private Transform collectorToLeaveBeforePickup;
    private float collectorLeaveDistance;
    private Vector3 defaultVisualScale;
    private Coroutine activePickupRoutine;
    private Coroutine lifetimeRoutine;
#if UNITY_EDITOR
    private bool editorVisualRefreshQueued;
#endif

    public ToolData ItemData => itemData;
    public bool CanPickup => HasValidItemData && itemVisual != null && itemVisual.enabled &&
                             itemVisual.sprite != null && pickupCollider != null && pickupCollider.enabled &&
                             !isThrowing && !isCollecting && !waitingForCollectorToLeave &&
                             Time.time < lifetimeExpiresAt &&
                             Time.time >= pickupAllowedAt;

    private void Awake()
    {
        CacheReferences();
        if (itemVisual != null)
            defaultVisualScale = itemVisual.transform.localScale;
    }

    private void Start()
    {
        // Initialize authored scene items after Awake has completed. Assigning a
        // SpriteRenderer sprite during Awake/OnValidate can trigger Unity's
        // internal OnSpriteRendererBoundsChanged SendMessage restriction.
        if (HasValidItemData)
        {
            ApplyItemDataVisuals();
            // Manually authored scene items are collectible as soon as they
            // start. A runtime drop already received its configured delay in
            // Initialize(), which Start must not overwrite.
            if (!initializedAtRuntime)
                pickupAllowedAt = Time.time;
        }
        else
        {
            ClearInvalidItemVisuals();
        }
    }

    private void OnValidate()
    {
        CacheReferences();
#if UNITY_EDITOR
        QueueEditorVisualRefresh();
#endif
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        if (editorVisualRefreshQueued)
        {
            EditorApplication.delayCall -= ApplyEditorVisualPreview;
            editorVisualRefreshQueued = false;
        }
#endif
    }

    private void Update()
    {
        if (waitingForCollectorToLeave)
        {
            if (collectorToLeaveBeforePickup == null ||
                ((Vector2)collectorToLeaveBeforePickup.position - (Vector2)transform.position).sqrMagnitude >
                collectorLeaveDistance * collectorLeaveDistance)
            {
                waitingForCollectorToLeave = false;
                collectorToLeaveBeforePickup = null;
            }
        }

        if (!HasValidItemData || itemVisual == null || isThrowing || isCollecting)
            return;

        float cycle = Mathf.Max(0.1f, bobCycleDuration);
        float offset = Mathf.Sin(Time.time * (Mathf.PI * 2f / cycle)) * bobAmplitude;
        itemVisual.transform.localPosition = new Vector3(0f, offset, 0f);
    }

    public bool Initialize(ToolData data, float pickupDelay, float lifetime = 0f)
    {
        StopLifetimeCountdown();
        CacheReferences();
        if (!IsValidItemData(data) || itemVisual == null || pickupCollider == null)
        {
            itemData = null;
            ClearInvalidItemVisuals();
            return false;
        }

        itemData = data;
        initializedAtRuntime = true;
        ApplyItemDataVisuals();
        itemVisual.sortingOrder = 2;
        itemVisual.transform.localPosition = Vector3.zero;
        itemVisual.transform.localScale = defaultVisualScale == Vector3.zero ? Vector3.one : defaultVisualScale;
        pickupAllowedAt = Time.time + Mathf.Max(0f, pickupDelay);
        if (lifetime > 0f)
        {
            lifetimeExpiresAt = Time.time + lifetime;
            lifetimeRoutine = StartCoroutine(ExpireAfterLifetime(lifetime));
        }

        return true;
    }

    public void PlayDropAnimation(Vector2 startWorldPosition, float duration, float arcHeight,
        int bounceCount, float bounceHeight, float bounceDuration)
    {
        if (itemVisual == null)
            return;

        StartCoroutine(PlayDropAnimationRoutine(startWorldPosition, duration, arcHeight,
            bounceCount, bounceHeight, bounceDuration));
    }

    public bool TryBeginPickup(ToolHotbarManager inventory, Transform collector, float duration,
        Action<WorldItem, bool> completed)
    {
        if (!CanPickup || inventory == null || collector == null || itemVisual == null ||
            !inventory.CanAddItem(itemData))
            return false;

        activePickupRoutine = StartCoroutine(PickupRoutine(inventory, collector, duration, completed));
        return true;
    }

    public void CancelPickup()
    {
        if (!isCollecting)
            return;

        if (activePickupRoutine != null)
            StopCoroutine(activePickupRoutine);
        activePickupRoutine = null;
        isCollecting = false;

        if (itemVisual != null)
        {
            itemVisual.transform.localPosition = Vector3.zero;
            itemVisual.transform.localScale = defaultVisualScale == Vector3.zero ? Vector3.one : defaultVisualScale;
        }

        if (pickupCollider != null)
            pickupCollider.enabled = HasValidItemData;
    }

    public void RequireCollectorToLeaveBeforePickup(Transform collector, float pickupRadius)
    {
        if (collector == null)
            return;

        float leaveDistance = Mathf.Max(0.1f, pickupRadius) + 0.15f;
        if (((Vector2)collector.position - (Vector2)transform.position).sqrMagnitude >
            leaveDistance * leaveDistance)
            return;

        collectorToLeaveBeforePickup = collector;
        collectorLeaveDistance = leaveDistance;
        waitingForCollectorToLeave = true;
    }

    public void Discard()
    {
        StopLifetimeCountdown();
        if (gameObject != null)
            Destroy(gameObject);
    }

    private IEnumerator PlayDropAnimationRoutine(Vector2 startWorldPosition, float duration,
        float arcHeight, int bounceCount, float bounceHeight, float bounceDuration)
    {
        isThrowing = true;
        Vector2 startLocal = startWorldPosition - (Vector2)transform.position;
        float throwTime = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < throwTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / throwTime);
            float height = Mathf.Sin(t * Mathf.PI) * Mathf.Max(0f, arcHeight);
            Vector2 planar = Vector2.Lerp(startLocal, Vector2.zero, t);
            itemVisual.transform.localPosition = new Vector3(planar.x, planar.y + height, 0f);
            yield return null;
        }

        itemVisual.transform.localPosition = Vector3.zero;
        int bounces = Mathf.Max(0, bounceCount);
        for (int bounce = 0; bounce < bounces; bounce++)
        {
            elapsed = 0f;
            float bounceTime = Mathf.Max(0.01f, bounceDuration);
            while (elapsed < bounceTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / bounceTime);
                float height = Mathf.Sin(t * Mathf.PI) * Mathf.Max(0f, bounceHeight) / (bounce + 1f);
                itemVisual.transform.localPosition = new Vector3(0f, height, 0f);
                yield return null;
            }
        }

        itemVisual.transform.localPosition = Vector3.zero;
        isThrowing = false;
    }

    private IEnumerator PickupRoutine(ToolHotbarManager inventory, Transform collector, float duration,
        Action<WorldItem, bool> completed)
    {
        isCollecting = true;
        pickupCollider.enabled = false;
        Vector3 startPosition = itemVisual.transform.position;
        Vector3 startScale = itemVisual.transform.localScale;
        Vector3 targetScale = startScale * 0.25f;
        float pickupTime = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < pickupTime)
        {
            if (collector == null)
                break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / pickupTime);
            float eased = 1f - (1f - t) * (1f - t);
            Vector3 target = collector.position;
            itemVisual.transform.position = Vector3.Lerp(startPosition, target, eased);
            itemVisual.transform.localScale = Vector3.Lerp(startScale, targetScale, eased);
            yield return null;
        }

        bool added = collector != null && inventory != null && inventory.TryAddItem(itemData);
        activePickupRoutine = null;
        if (added)
            StopLifetimeCountdown();
        completed?.Invoke(this, added);

        if (added)
        {
            Destroy(gameObject);
            yield break;
        }

        if (itemVisual != null)
        {
            itemVisual.transform.localPosition = Vector3.zero;
            itemVisual.transform.localScale = startScale;
        }
        if (pickupCollider != null)
            pickupCollider.enabled = true;
        isCollecting = false;
    }

    private IEnumerator ExpireAfterLifetime(float lifetime)
    {
        yield return new WaitForSeconds(lifetime);

        // A pickup that started before the deadline gets to finish atomically.
        // Failed pickups return the item to the ground, then it expires here.
        while (isCollecting)
            yield return null;

        lifetimeRoutine = null;
        if (gameObject != null)
            Destroy(gameObject);
    }

    private void StopLifetimeCountdown()
    {
        if (lifetimeRoutine != null)
        {
            StopCoroutine(lifetimeRoutine);
            lifetimeRoutine = null;
        }

        lifetimeExpiresAt = float.PositiveInfinity;
    }

    private void CacheReferences()
    {
        if (itemVisual == null)
        {
            Transform visual = transform.Find("ItemVisual");
            // Keep ItemShadow out of the fallback search so it can never be
            // mistaken for the item renderer and have its prefab settings changed.
            itemVisual = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        }

        if (itemShadow == null)
        {
            Transform shadow = transform.Find("ItemShadow");
            if (shadow != null)
                itemShadow = shadow.GetComponent<SpriteRenderer>();
        }

        if (pickupCollider == null)
            pickupCollider = GetComponent<CircleCollider2D>();
    }

    private bool HasValidItemData => IsValidItemData(itemData);

    private static bool IsValidItemData(ToolData data)
    {
        return data != null && !string.IsNullOrWhiteSpace(data.ItemId) &&
               !string.IsNullOrWhiteSpace(data.ItemName) && data.WorldSprite != null;
    }

    private void ApplyItemDataVisuals()
    {
        Sprite worldSprite = itemData.WorldSprite;
        SetItemVisualSprite(worldSprite);

        if (pickupCollider != null)
        {
            if (!pickupCollider.isTrigger)
                pickupCollider.isTrigger = true;
            bool shouldBeEnabled = worldSprite != null;
            if (pickupCollider.enabled != shouldBeEnabled)
                pickupCollider.enabled = shouldBeEnabled;
        }
    }

    private void ClearInvalidItemVisuals()
    {
        SetItemVisualSprite(null);

        if (pickupCollider != null && pickupCollider.enabled)
            pickupCollider.enabled = false;
    }

    private void SetItemVisualSprite(Sprite sprite)
    {
        if (itemVisual == null)
            return;

        // Avoid unnecessary renderer notifications when the intended sprite has
        // not changed (for example, repeated validation of the same ToolData).
        if (itemVisual.sprite != sprite)
            itemVisual.sprite = sprite;

        bool shouldBeEnabled = sprite != null;
        if (itemVisual.enabled != shouldBeEnabled)
            itemVisual.enabled = shouldBeEnabled;
    }

#if UNITY_EDITOR
    private void QueueEditorVisualRefresh()
    {
        if (editorVisualRefreshQueued)
            return;

        editorVisualRefreshQueued = true;
        // Remove first as a defensive duplicate guard in case Unity invoked
        // OnValidate more than once before the delayed callback ran.
        EditorApplication.delayCall -= ApplyEditorVisualPreview;
        EditorApplication.delayCall += ApplyEditorVisualPreview;
    }

    private void ApplyEditorVisualPreview()
    {
        editorVisualRefreshQueued = false;
        if (this == null || itemVisual == null)
            return;

        CacheReferences();
        if (itemVisual == null)
            return;

        if (Application.isPlaying)
        {
            // Inspector edits made during Play Mode still synchronize through a
            // deferred callback, after OnValidate has returned.
            if (HasValidItemData)
                ApplyItemDataVisuals();
            else
                ClearInvalidItemVisuals();
            return;
        }

        Sprite previewSprite = HasValidItemData ? itemData.WorldSprite : null;
        SetItemVisualSprite(previewSprite);
    }
#endif
}
