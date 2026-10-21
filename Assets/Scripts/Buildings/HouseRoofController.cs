using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HouseRoofController : MonoBehaviour
{
    [SerializeField] private GameObject roofRoot;
    [SerializeField] private SpriteRenderer[] roofRenderers;
    [SerializeField] private BoxCollider2D interiorTrigger;
    [SerializeField, Range(0f, 1f)] private float outsideRoofAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float insideRoofAlpha;
    [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
    private Color[] originalColors;
    private Coroutine fadeRoutine;
    private bool hasCell;
    private Vector3Int cell;
    private Player currentPlayer;

    private void Awake()
    {
        CacheRenderers();
        ApplyAlpha(outsideRoofAlpha);
    }

    public void Configure(Vector3Int roofCell, SpriteRenderer roofRenderer, BoxCollider2D trigger)
    {
        cell = roofCell;
        hasCell = true;
        roofRoot = roofRenderer != null ? roofRenderer.gameObject : gameObject;
        roofRenderers = roofRenderer != null ? new[] { roofRenderer } : new SpriteRenderer[0];
        interiorTrigger = trigger;
        originalColors = null;
        CacheRenderers();
        if (interiorTrigger != null)
            interiorTrigger.isTrigger = true;
        ApplyAlpha(outsideRoofAlpha);
    }

    private void Update()
    {
        if (playerColliders.Count == 0)
            return;

        if (currentPlayer == null || !currentPlayer.gameObject.activeInHierarchy)
        {
            playerColliders.Clear();
            currentPlayer = null;
            SetInside();
            return;
        }

        int oldCount = playerColliders.Count;
        playerColliders.RemoveWhere(collider => collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy);
        if (oldCount != playerColliders.Count)
        {
            if (playerColliders.Count == 0)
                currentPlayer = null;
            SetInside();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null)
            return;

        currentPlayer = player;
        if (playerColliders.Add(other))
            SetInside();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playerColliders.Remove(other))
            return;

        if (playerColliders.Count == 0)
            currentPlayer = null;
        SetInside();
    }

    private void OnDisable()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        playerColliders.Clear();
        currentPlayer = null;
        ApplyAlpha(outsideRoofAlpha);
    }

    private void SetInside()
    {
        List<HouseRoofController> group = GetConnectedRoofGroup();
        bool groupHasPlayer = false;
        for (int i = 0; i < group.Count; i++)
        {
            if (group[i].playerColliders.Count > 0)
            {
                groupHasPlayer = true;
                break;
            }
        }

        for (int i = 0; i < group.Count; i++)
            group[i].TransitionTo(groupHasPlayer ? group[i].insideRoofAlpha : group[i].outsideRoofAlpha);
    }

    private List<HouseRoofController> GetConnectedRoofGroup()
    {
        HouseRoofController[] all = Object.FindObjectsByType<HouseRoofController>(FindObjectsSortMode.None);
        List<HouseRoofController> group = new List<HouseRoofController>();
        HashSet<HouseRoofController> included = new HashSet<HouseRoofController>();
        Queue<HouseRoofController> pending = new Queue<HouseRoofController>();
        included.Add(this);
        pending.Enqueue(this);

        while (pending.Count > 0)
        {
            HouseRoofController current = pending.Dequeue();
            group.Add(current);
            if (!current.hasCell)
                continue;

            for (int i = 0; i < all.Length; i++)
            {
                HouseRoofController candidate = all[i];
                if (candidate == null || candidate == current || !candidate.isActiveAndEnabled ||
                    !candidate.hasCell || included.Contains(candidate))
                    continue;

                Vector3Int delta = candidate.cell - current.cell;
                if (delta.z == 0 && Mathf.Abs(delta.x) + Mathf.Abs(delta.y) == 1)
                {
                    included.Add(candidate);
                    pending.Enqueue(candidate);
                }
            }
        }

        return group;
    }

    private void TransitionTo(float targetAlpha)
    {
        if (!isActiveAndEnabled)
            return;

        if (roofRoot != null && !roofRoot.activeSelf)
            roofRoot.SetActive(true);

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = fadeDuration <= 0f
            ? null
            : StartCoroutine(FadeTo(targetAlpha));
        if (fadeRoutine == null)
            ApplyAlpha(targetAlpha);
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        CacheRenderers();
        float[] startingAlpha = new float[roofRenderers.Length];
        for (int i = 0; i < roofRenderers.Length; i++)
            startingAlpha[i] = roofRenderers[i] != null ? roofRenderers[i].color.a : 0f;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            for (int i = 0; i < roofRenderers.Length; i++)
            {
                if (roofRenderers[i] == null)
                    continue;

                Color color = originalColors[i];
                color.a *= Mathf.Lerp(startingAlpha[i], targetAlpha, t);
                roofRenderers[i].color = color;
            }
            yield return null;
        }

        ApplyAlpha(targetAlpha);
        fadeRoutine = null;
    }

    private void ApplyAlpha(float alpha)
    {
        CacheRenderers();
        float target = Mathf.Clamp01(alpha);
        for (int i = 0; i < roofRenderers.Length; i++)
        {
            if (roofRenderers[i] == null)
                continue;

            Color color = originalColors[i];
            color.a *= target;
            roofRenderers[i].color = color;
        }
    }

    private void CacheRenderers()
    {
        if (roofRenderers == null || roofRenderers.Length == 0)
            roofRenderers = roofRoot != null ? roofRoot.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];

        if (originalColors == null || originalColors.Length != roofRenderers.Length)
        {
            originalColors = new Color[roofRenderers.Length];
            for (int i = 0; i < roofRenderers.Length; i++)
                originalColors[i] = roofRenderers[i] != null ? roofRenderers[i].color : Color.white;
        }
    }
}
