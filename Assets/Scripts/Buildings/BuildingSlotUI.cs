using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BuildingSlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private BuildingData buildingData;
    [SerializeField] private Image buildingIcon;

    private BuildingMenuUI menu;

    private void Awake()
    {
        CacheReferences();
        RefreshIcon();
    }

    private void OnValidate()
    {
        CacheReferences();
        RefreshIcon();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && buildingData != null)
            menu?.RequestPlacement(buildingData);
    }

    public void Configure(BuildingData data)
    {
        CacheReferences();
        buildingData = data;
        RefreshIcon();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (buildingData != null)
            menu?.ShowTooltip(buildingData, transform as RectTransform);
        else
            menu?.HideTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        menu?.HideTooltip();
    }

    private void CacheReferences()
    {
        if (buildingIcon == null)
        {
            Transform iconTransform = transform.Find("BuildingIcon");
            if (iconTransform != null)
                buildingIcon = iconTransform.GetComponent<Image>();
        }

        if (menu == null)
            menu = GetComponentInParent<BuildingMenuUI>();

        if (buildingIcon != null)
            buildingIcon.raycastTarget = true;
    }

    private void RefreshIcon()
    {
        if (buildingIcon == null)
            return;

        buildingIcon.preserveAspect = true;

        // Scene prefab instances store the exact sliced sprite on their Image
        // as well as on BuildingData so the menu is inspectable before Play.
        // Do not erase that serialized icon when an asset reference is briefly
        // unresolved during import or when an intentionally incomplete slot is
        // being edited.
        if (buildingData != null && buildingData.BuildingIcon != null)
            buildingIcon.sprite = buildingData.BuildingIcon;

        if (buildingIcon.sprite != null)
        {
            buildingIcon.enabled = true;
            if (buildingIcon.color.a <= 0f)
            {
                Color visibleColor = buildingIcon.color;
                visibleColor.a = 1f;
                buildingIcon.color = visibleColor;
            }
        }
        else if (buildingData == null || buildingData.BuildingIcon == null)
        {
            buildingIcon.enabled = false;
        }
    }
}
