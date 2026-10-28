using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    private readonly Dictionary<SpriteRenderer, Color> additionalOriginalColors =
        new Dictionary<SpriteRenderer, Color>();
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

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
    }

    public void Configure(Vector3Int roofCell, SpriteRenderer roofRenderer, BoxCollider2D trigger)
    {
        cell = roofCell;
        hasCell = true;
        roofRoot = roofRenderer != null ? roofRenderer.gameObject : gameObject;
        roofRenderers = roofRenderer != null ? new[] { roofRenderer } : new SpriteRenderer[0];
        interiorTrigger = trigger;
        originalColors = null;
        additionalOriginalColors.Clear();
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
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        playerColliders.Clear();
        currentPlayer = null;
        ApplyAlpha(outsideRoofAlpha);
    }

    private void HandleActiveSceneChanged(Scene previousScene, Scene activeScene)
    {
        if (gameObject.scene == activeScene)
            return;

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

        Dictionary<HouseRoofController, List<SpriteRenderer>> additionalRenderers =
            new Dictionary<HouseRoofController, List<SpriteRenderer>>();
        for (int i = 0; i < group.Count; i++)
            additionalRenderers[group[i]] = new List<SpriteRenderer>();

        BuildingPiece[] pieces = Object.FindObjectsByType<BuildingPiece>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
        {
            BuildingPiece piece = pieces[i];
            if (piece == null || !piece.gameObject.activeInHierarchy || piece.SourceData == null ||
                !piece.SourceData.FadeWithConnectedRoof || piece.Visual == null)
                continue;

            HouseRoofController owner = FindNearestRoofOwner(piece.Cell, group);
            if (owner != null)
                additionalRenderers[owner].Add(piece.Visual);
        }

        for (int i = 0; i < group.Count; i++)
        {
            HouseRoofController roof = group[i];
            float targetAlpha = groupHasPlayer ? roof.insideRoofAlpha : roof.outsideRoofAlpha;
            roof.TransitionTo(targetAlpha, additionalRenderers[roof]);
        }
    }

    private static HouseRoofController FindNearestRoofOwner(Vector3Int pieceCell,
        List<HouseRoofController> group)
    {
        HouseRoofController nearest = null;
        int nearestDistance = int.MaxValue;
        for (int i = 0; i < group.Count; i++)
        {
            HouseRoofController roof = group[i];
            if (roof == null || !roof.hasCell || roof.cell.z != pieceCell.z)
                continue;

            int distance = Mathf.Max(Mathf.Abs(roof.cell.x - pieceCell.x),
                Mathf.Abs(roof.cell.y - pieceCell.y));
            // Same-cell accessories and directly adjacent roof accessories belong
            // to this connected roof group. More distant Building 26 pieces remain
            // fully visible and cannot be affected by another house.
            if (distance <= 1 && distance < nearestDistance)
            {
                nearest = roof;
                nearestDistance = distance;
            }
        }

        return nearest;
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

    private void TransitionTo(float targetAlpha, List<SpriteRenderer> additionalRenderers)
    {
        if (!isActiveAndEnabled)
            return;

        if (roofRoot != null && !roofRoot.activeSelf)
            roofRoot.SetActive(true);

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        SpriteRenderer[] transitionRenderers = GetTransitionRenderers(additionalRenderers,
            out Color[] transitionOriginalColors);
        fadeRoutine = fadeDuration <= 0f
            ? null
            : StartCoroutine(FadeTo(targetAlpha, transitionRenderers, transitionOriginalColors));
        if (fadeRoutine == null)
            ApplyAlpha(transitionRenderers, transitionOriginalColors, targetAlpha);
    }

    private IEnumerator FadeTo(float targetAlpha, SpriteRenderer[] renderers, Color[] baseColors)
    {
        float[] startingAlpha = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            startingAlpha[i] = renderers[i] != null ? renderers[i].color.a : 0f;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;

                Color color = baseColors[i];
                color.a *= Mathf.Lerp(startingAlpha[i], targetAlpha, t);
                renderers[i].color = color;
            }
            yield return null;
        }

        ApplyAlpha(renderers, baseColors, targetAlpha);
        fadeRoutine = null;
    }

    private void ApplyAlpha(float alpha)
    {
        CacheRenderers();
        ApplyAlpha(roofRenderers, originalColors, alpha);
        foreach (KeyValuePair<SpriteRenderer, Color> entry in additionalOriginalColors)
        {
            if (entry.Key == null)
                continue;

            Color color = entry.Value;
            color.a *= Mathf.Clamp01(alpha);
            entry.Key.color = color;
        }
    }

    private SpriteRenderer[] GetTransitionRenderers(List<SpriteRenderer> additionalRenderers,
        out Color[] baseColors)
    {
        CacheRenderers();
        List<SpriteRenderer> renderers = new List<SpriteRenderer>(roofRenderers.Length +
            (additionalRenderers != null ? additionalRenderers.Count : 0));
        for (int i = 0; i < roofRenderers.Length; i++)
        {
            if (roofRenderers[i] != null && !renderers.Contains(roofRenderers[i]))
                renderers.Add(roofRenderers[i]);
        }

        if (additionalRenderers != null)
        {
            for (int i = 0; i < additionalRenderers.Count; i++)
            {
                SpriteRenderer renderer = additionalRenderers[i];
                if (renderer == null || renderers.Contains(renderer))
                    continue;

                if (!additionalOriginalColors.ContainsKey(renderer))
                    additionalOriginalColors.Add(renderer, renderer.color);
                renderers.Add(renderer);
            }
        }

        baseColors = new Color[renderers.Count];
        for (int i = 0; i < renderers.Count; i++)
        {
            int roofIndex = System.Array.IndexOf(roofRenderers, renderers[i]);
            baseColors[i] = roofIndex >= 0
                ? originalColors[roofIndex]
                : additionalOriginalColors[renderers[i]];
        }

        return renderers.ToArray();
    }

    private static void ApplyAlpha(SpriteRenderer[] renderers, Color[] baseColors, float alpha)
    {
        float target = Mathf.Clamp01(alpha);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            Color color = baseColors[i];
            color.a *= target;
            renderers[i].color = color;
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
