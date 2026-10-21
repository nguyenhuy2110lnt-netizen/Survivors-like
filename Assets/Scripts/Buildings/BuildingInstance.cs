using UnityEngine;

[DisallowMultipleComponent]
public sealed class BuildingInstance : MonoBehaviour
{
    private SpriteRenderer[] spriteRenderers;
    private Collider2D[] colliders;
    private Color[] originalRendererColors;
    private HouseRoofController roofController;
    private HouseDoorController doorController;
    private HouseDoorwayTrigger[] doorwayTriggers;

    private void Awake()
    {
        CachePreviewComponents();
    }

    public void PreparePlacementPreview()
    {
        // Parts may add a doorway/interior trigger while being configured, so
        // refresh the collider list before disabling interaction on a preview.
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        colliders = GetComponentsInChildren<Collider2D>(true);
        CachePreviewComponents();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                colliders[i].enabled = false;
        }

        if (roofController != null)
            roofController.enabled = false;
        if (doorController != null)
            doorController.enabled = false;
        for (int i = 0; i < doorwayTriggers.Length; i++)
        {
            if (doorwayTriggers[i] != null)
                doorwayTriggers[i].enabled = false;
        }
    }

    public void RefreshPreviewComponents()
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        colliders = GetComponentsInChildren<Collider2D>(true);
        originalRendererColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            originalRendererColors[i] = spriteRenderers[i] != null ? spriteRenderers[i].color : Color.white;
    }

    public void SetPlacementPreviewTint(Color tint, float alpha)
    {
        CachePreviewComponents();
        float clampedAlpha = Mathf.Clamp01(alpha);
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer renderer = spriteRenderers[i];
            if (renderer == null)
                continue;

            Color original = originalRendererColors[i];
            renderer.color = new Color(
                original.r * tint.r,
                original.g * tint.g,
                original.b * tint.b,
                original.a * clampedAlpha);
        }
    }

    private void CachePreviewComponents()
    {
        if (spriteRenderers == null)
        {
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            originalRendererColors = new Color[spriteRenderers.Length];
            for (int i = 0; i < spriteRenderers.Length; i++)
                originalRendererColors[i] = spriteRenderers[i] != null ? spriteRenderers[i].color : Color.white;
        }

        if (colliders == null)
            colliders = GetComponentsInChildren<Collider2D>(true);
        if (roofController == null)
            roofController = GetComponentInChildren<HouseRoofController>(true);
        if (doorController == null)
            doorController = GetComponentInChildren<HouseDoorController>(true);
        if (doorwayTriggers == null)
            doorwayTriggers = GetComponentsInChildren<HouseDoorwayTrigger>(true);
    }
}
