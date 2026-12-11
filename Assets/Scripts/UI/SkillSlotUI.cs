using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum PlayerSkillType
{
    Area,
    Ball,
    Blood,
    Lightning,
    Lightning2,
    Sword,
    BloodArea,
    Implosion
}

public class SkillSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text levelText;

    private Player owner;
    private PlayerSkillType skillType;
    private int level;
    private SkillTooltipUI tooltip;

    public PlayerSkillType SkillType => skillType;
    public Player Owner => owner;
    public int Level => level;

    private void Awake()
    {
        if (icon == null)
            icon = FindChildRecursive(transform, "Icon")?.GetComponent<Image>();

        if (levelText == null)
            levelText = FindChildRecursive(transform, "LevelText")?.GetComponent<TMP_Text>();

        // The root Image receives the pointer event; its children should not
        // intercept the raycast before the event reaches this component.
        if (icon != null)
            icon.raycastTarget = false;

        if (levelText != null)
            levelText.raycastTarget = false;
    }

    public void Configure(
        PlayerSkillType type,
        Player player,
        int skillLevel,
        SkillTooltipUI skillTooltip,
        Sprite iconSprite)
    {
        skillType = type;
        owner = player;
        level = Mathf.Max(1, skillLevel);
        tooltip = skillTooltip;

        if (levelText != null)
            levelText.text = $"Lv.{level}";

        if (icon != null && iconSprite != null)
            icon.sprite = iconSprite;

        gameObject.SetActive(true);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltip != null)
            tooltip.Show(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltip != null)
            tooltip.Hide(this);
    }

    private static Transform FindChildRecursive(Transform root, string childName)
    {
        if (root == null)
            return null;

        foreach (Transform child in root)
        {
            if (child.name == childName)
                return child;

            Transform match = FindChildRecursive(child, childName);
            if (match != null)
                return match;
        }

        return null;
    }
}
