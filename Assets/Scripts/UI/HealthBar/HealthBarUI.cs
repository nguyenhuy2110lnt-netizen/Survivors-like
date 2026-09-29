using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text hpText;

    private PlayerHealth playerHealth;

    private void Start()
    {
        if (Player.Instance != null)
        {
            playerHealth = Player.Instance.GetComponent<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            Debug.LogError("Không tìm thấy PlayerHealth!");
            return;
        }

        healthSlider.maxValue = playerHealth.GetMaxHealth();
        healthSlider.value = playerHealth.currentHealth;

        UpdateHPText();
    }

    private void Update()
    {
        if (playerHealth == null)
            return;

        healthSlider.maxValue = playerHealth.GetMaxHealth();
        healthSlider.value = playerHealth.currentHealth;

        UpdateHPText();
    }

    private void UpdateHPText()
    {
        hpText.text = $"{Mathf.RoundToInt(playerHealth.currentHealth)} / {Mathf.RoundToInt(playerHealth.GetMaxHealth())}";
    }
}
