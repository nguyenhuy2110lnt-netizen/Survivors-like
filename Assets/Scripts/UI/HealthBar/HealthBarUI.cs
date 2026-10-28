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
        BindPlayerHealth();

        if (playerHealth == null)
        {
            Debug.LogError("Không tìm thấy PlayerHealth!");
            return;
        }

        RefreshHealthUI();
    }

    private void OnEnable()
    {
        BindPlayerHealth();
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.HealthChanged -= RefreshHealthUI;
    }

    private void BindPlayerHealth()
    {
        PlayerHealth currentPlayerHealth = Player.Instance != null
            ? Player.Instance.GetComponent<PlayerHealth>()
            : null;
        if (currentPlayerHealth == playerHealth)
        {
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= RefreshHealthUI;
                playerHealth.HealthChanged += RefreshHealthUI;
            }
            return;
        }

        if (playerHealth != null)
            playerHealth.HealthChanged -= RefreshHealthUI;

        playerHealth = currentPlayerHealth;
        if (playerHealth != null)
            playerHealth.HealthChanged += RefreshHealthUI;
    }

    private void RefreshHealthUI()
    {
        if (playerHealth == null)
            return;

        if (healthSlider != null)
        {
            healthSlider.maxValue = playerHealth.GetMaxHealth();
            healthSlider.value = playerHealth.currentHealth;
        }

        UpdateHPText();
    }

    private void Update()
    {
        if (playerHealth == null)
            BindPlayerHealth();
        if (playerHealth == null)
            return;

        RefreshHealthUI();
    }

    private void UpdateHPText()
    {
        if (hpText != null)
            hpText.text = $"{Mathf.RoundToInt(playerHealth.currentHealth)} / {Mathf.RoundToInt(playerHealth.GetMaxHealth())}";
    }
}
