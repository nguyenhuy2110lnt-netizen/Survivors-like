using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class FarmTreeInstance : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] trunkVisuals = System.Array.Empty<SpriteRenderer>();
    [SerializeField] private SpriteRenderer[] foliageVisuals = System.Array.Empty<SpriteRenderer>();
    [SerializeField] private SortingGroup sortingGroup;
    [SerializeField] private BoxCollider2D trunkCollider;
    [SerializeField] private BoxCollider2D foliageTrigger;
    [SerializeField, Range(0.05f, 1f)] private float behindPlayerAlpha = 0.38f;
    [SerializeField, Min(0.01f)] private float alphaTransitionSpeed = 7f;
    [SerializeField, Min(0f)] private float behindThreshold = 0.04f;

    private readonly HashSet<Collider2D> playersInFoliage = new HashSet<Collider2D>();
    private readonly List<Collider2D> staleFoliageOccupants = new List<Collider2D>(4);
    private SpriteRenderer[] treeVisuals = System.Array.Empty<SpriteRenderer>();
    private Color[] treeOriginalColors = System.Array.Empty<Color>();
    private FarmTreeData treeData;
    private FarmTreeSpawnManager spawnManager;
    private ItemDropController itemDropController;
    private ToolData woodItem;
    private int remainingChops;
    private float targetAlpha = 1f;
    private float currentAlpha = 1f;
    private bool initialized;
    private bool destroyed;

    public FarmTreeData Data => treeData;
    public int RemainingChops => remainingChops;
    public bool IsAlive => initialized && !destroyed && gameObject.activeInHierarchy;
    public Collider2D TrunkCollider => trunkCollider;

    private void Awake()
    {
        CacheReferences();
    }

    private void Update()
    {
        UpdatePlayerRelativeSorting();
        UpdateTreeOpacity();
    }

    public bool Initialize(FarmTreeData data, FarmTreeSpawnManager owner,
        ToolData wood, ItemDropController dropController)
    {
        CacheReferences();
        if (initialized || data == null || !data.IsValid ||
            trunkVisuals == null || trunkVisuals.Length < data.TrunkPartCount ||
            foliageVisuals == null || foliageVisuals.Length < data.FoliagePartCount ||
            trunkCollider == null || foliageTrigger == null || owner == null ||
            wood == null || dropController == null)
            return false;

        treeData = data;
        spawnManager = owner;
        woodItem = wood;
        itemDropController = dropController;
        ApplySpriteParts();
        remainingChops = data.ChopsToDestroy;
        initialized = true;
        UpdatePlayerRelativeSorting();
        return true;
    }

    public bool TryApplyAxeHit()
    {
        if (!IsAlive || treeData == null || woodItem == null || spawnManager == null || itemDropController == null)
            return false;

        // Only count the hit after every configured reward has been created as
        // a WorldItem. A failed drop search must not silently consume a chop.
        if (!spawnManager.TryCreateWoodDrops(this, treeData.WoodPerChop, woodItem, itemDropController))
            return false;

        remainingChops = Mathf.Max(0, remainingChops - 1);
        if (remainingChops == 0)
            DestroyTree();

        return true;
    }

    public bool IsTrunkCollider(Collider2D collider)
    {
        return collider != null && collider == trunkCollider;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayerCollider(other))
            playersInFoliage.Add(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (IsPlayerCollider(other))
            playersInFoliage.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        playersInFoliage.Remove(other);
    }

    private void OnDisable()
    {
        playersInFoliage.Clear();
        staleFoliageOccupants.Clear();
        targetAlpha = 1f;
        SetTreeAlpha(1f);
    }

    private void ApplySpriteParts()
    {
        bool large = treeData.Size == FarmTreeSize.Large;
        for (int i = 0; i < trunkVisuals.Length; i++)
        {
            SpriteRenderer visual = trunkVisuals[i];
            if (visual == null)
                continue;

            bool hasPart = i < treeData.TrunkPartCount;
            visual.enabled = hasPart;
            visual.sortingOrder = 1;
            if (!hasPart)
                continue;

            visual.sprite = treeData.GetTrunkSprite(i);
            visual.transform.localPosition = GetPartPosition(i, large, false);
        }

        for (int i = 0; i < foliageVisuals.Length; i++)
        {
            SpriteRenderer visual = foliageVisuals[i];
            if (visual == null)
                continue;

            bool hasPart = i < treeData.FoliagePartCount;
            visual.enabled = hasPart;
            visual.sortingOrder = 0;
            if (!hasPart)
                continue;

            visual.sprite = treeData.GetFoliageSprite(i);
            visual.transform.localPosition = GetPartPosition(i, large, true);
        }

        treeOriginalColors = new Color[treeVisuals.Length];
        for (int i = 0; i < treeVisuals.Length; i++)
        {
            if (treeVisuals[i] != null)
                treeOriginalColors[i] = treeVisuals[i].color;
        }

        // The upper sprite row is one unit above the trunk row. This trigger is
        // non-blocking and only tracks entry into the foliage for the fade.
        foliageTrigger.offset = Vector2.up;
        foliageTrigger.size = new Vector2(large ? 1.98f : 0.98f, 0.98f);
        SetTreeAlpha(1f);
    }

    private static Vector3 GetPartPosition(int index, bool large, bool isFoliage)
    {
        float x = large ? (index == 0 ? -0.5f : 0.5f) : 0f;
        float y = isFoliage ? 1f : 0f;
        return new Vector3(x, y, 0f);
    }

    private void UpdatePlayerRelativeSorting()
    {
        Player player = Player.Instance;
        if (sortingGroup != null && player != null)
        {
            SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
            if (playerRenderer == null)
                playerRenderer = player.GetComponentInChildren<SpriteRenderer>(true);

            if (playerRenderer != null)
            {
                sortingGroup.sortingLayerID = playerRenderer.sortingLayerID;
                bool playerIsInFront = player.transform.position.y < transform.position.y;
                sortingGroup.sortingOrder = playerRenderer.sortingOrder + (playerIsInFront ? -1 : 1);
            }
        }

        targetAlpha = IsAnyPlayerBehindInFoliage() ? behindPlayerAlpha : 1f;
    }

    private void UpdateTreeOpacity()
    {
        float delta = Mathf.Max(0.01f, alphaTransitionSpeed) * Time.deltaTime;
        currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, delta);
        for (int i = 0; i < treeVisuals.Length; i++)
        {
            SpriteRenderer visual = treeVisuals[i];
            if (visual == null || !visual.enabled || i >= treeOriginalColors.Length)
                continue;

            Color color = visual.color;
            color.a = treeOriginalColors[i].a * currentAlpha;
            visual.color = color;
        }
    }

    private void SetTreeAlpha(float alphaMultiplier)
    {
        if (treeVisuals == null || treeOriginalColors == null)
            return;

        currentAlpha = alphaMultiplier;
        for (int i = 0; i < treeVisuals.Length; i++)
        {
            SpriteRenderer visual = treeVisuals[i];
            if (visual == null || i >= treeOriginalColors.Length)
                continue;

            Color color = visual.color;
            color.a = treeOriginalColors[i].a * alphaMultiplier;
            visual.color = color;
        }
    }

    private bool IsAnyPlayerBehindInFoliage()
    {
        staleFoliageOccupants.Clear();
        bool anyPlayerBehind = false;
        foreach (Collider2D occupant in playersInFoliage)
        {
            if (occupant == null || !occupant.enabled || !occupant.gameObject.activeInHierarchy)
            {
                staleFoliageOccupants.Add(occupant);
                continue;
            }

            Player occupantPlayer = occupant.GetComponentInParent<Player>();
            if (occupantPlayer != null && occupantPlayer.isActiveAndEnabled &&
                occupantPlayer.transform.position.y > transform.position.y + behindThreshold)
                anyPlayerBehind = true;
        }

        for (int i = 0; i < staleFoliageOccupants.Count; i++)
            playersInFoliage.Remove(staleFoliageOccupants[i]);

        return anyPlayerBehind;
    }

    private static bool IsPlayerCollider(Collider2D collider)
    {
        return collider != null && collider.GetComponentInParent<Player>() != null;
    }

    private void DestroyTree()
    {
        if (destroyed)
            return;

        destroyed = true;
        playersInFoliage.Clear();
        if (trunkCollider != null)
            trunkCollider.enabled = false;
        if (foliageTrigger != null)
            foliageTrigger.enabled = false;
        SetVisualsEnabled(false);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void SetVisualsEnabled(bool enabled)
    {
        if (trunkVisuals != null)
        {
            for (int i = 0; i < trunkVisuals.Length; i++)
            {
                if (trunkVisuals[i] != null)
                    trunkVisuals[i].enabled = enabled && i < (treeData != null ? treeData.TrunkPartCount : 0);
            }
        }

        if (foliageVisuals != null)
        {
            for (int i = 0; i < foliageVisuals.Length; i++)
            {
                if (foliageVisuals[i] != null)
                    foliageVisuals[i].enabled = enabled && i < (treeData != null ? treeData.FoliagePartCount : 0);
            }
        }
    }

    private void CacheReferences()
    {
        if (sortingGroup == null)
            sortingGroup = GetComponent<SortingGroup>();

        if (trunkCollider == null || foliageTrigger == null)
        {
            BoxCollider2D[] colliders = GetComponents<BoxCollider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] == null)
                    continue;

                if (colliders[i].isTrigger)
                    foliageTrigger ??= colliders[i];
                else
                    trunkCollider ??= colliders[i];
            }
        }

        int trunkCount = trunkVisuals != null ? trunkVisuals.Length : 0;
        int foliageCount = foliageVisuals != null ? foliageVisuals.Length : 0;
        treeVisuals = new SpriteRenderer[trunkCount + foliageCount];
        if (trunkCount > 0)
            System.Array.Copy(trunkVisuals, 0, treeVisuals, 0, trunkCount);
        if (foliageCount > 0)
            System.Array.Copy(foliageVisuals, 0, treeVisuals, trunkCount, foliageCount);
    }
}
