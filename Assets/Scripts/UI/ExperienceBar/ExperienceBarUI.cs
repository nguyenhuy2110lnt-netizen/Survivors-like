using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExperienceBarUI : MonoBehaviour
{
    [SerializeField] private Slider experienceSlider;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private TMP_Text levelText;

    private PlayerExperience playerExperience;

    private void Start()
    {
        if (Player.Instance != null)
        {
            playerExperience =
                Player.Instance.GetComponent<PlayerExperience>();
        }

        if (playerExperience == null)
        {
            Debug.LogError("PlayerExperience was not found.");
        }
    }

    private void Update()
    {
        if (playerExperience == null)
            return;

        if (experienceSlider != null)
        {
            experienceSlider.minValue = 0f;
            experienceSlider.maxValue =
                playerExperience.ExperienceToNextLevel;

            experienceSlider.value =
                playerExperience.CurrentExperience;
        }

        if (experienceText != null)
        {
            experienceText.text =
                $"{Mathf.FloorToInt(playerExperience.CurrentExperience)} / " +
                $"{Mathf.CeilToInt(playerExperience.ExperienceToNextLevel)}";
        }

        if (levelText != null)
        {
            levelText.text = $"Level {playerExperience.Level - 1}";
        }
    }
}
