using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUpChoiceUI : MonoBehaviour
{
    // The existing Choice prefab supplies these four references at runtime.
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button choiceButton;

    private UpgradeData upgrade;
    private Action<UpgradeData> onSelected;
    private Sprite defaultIcon;

    private void Awake()
    {
        if (nameText == null)
            nameText = FindText("NameText");

        if (descriptionText == null)
            descriptionText = FindText("DescriptionText ") ?? FindText("DescriptionText");

        if (iconImage == null)
        {
            Transform icon = transform.Find("Weapon Icon");
            if (icon != null)
                iconImage = icon.GetComponent<Image>();
        }

        if (choiceButton == null)
            choiceButton = GetComponent<Button>();

        if (iconImage != null)
            defaultIcon = iconImage.sprite;

        if (choiceButton != null)
            choiceButton.onClick.AddListener(HandleClicked);
    }

    public void Configure(UpgradeData newUpgrade, Action<UpgradeData> selectedCallback)
    {
        upgrade = newUpgrade;
        onSelected = selectedCallback;

        if (nameText != null)
            nameText.text = newUpgrade == null ? string.Empty : newUpgrade.upgradeName;

        if (descriptionText != null)
            descriptionText.text = newUpgrade == null ? string.Empty : newUpgrade.description;

        if (iconImage != null)
        {
            iconImage.sprite = newUpgrade == null
                ? defaultIcon
                : (newUpgrade.icon == null ? defaultIcon : newUpgrade.icon);
            iconImage.enabled = newUpgrade != null;
        }

        if (choiceButton != null)
            choiceButton.interactable = newUpgrade != null;
    }

    public void Clear()
    {
        Configure(null, null);
    }

    private void HandleClicked()
    {
        if (upgrade != null)
            onSelected?.Invoke(upgrade);
    }

    private TMP_Text FindText(string childName)
    {
        Transform child = transform.Find(childName);
        return child == null ? null : child.GetComponent<TMP_Text>();
    }
}
