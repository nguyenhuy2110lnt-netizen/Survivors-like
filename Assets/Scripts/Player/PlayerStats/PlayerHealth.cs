using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private PlayerData playerData;

    public float currentHealth { get; private set; }
    public bool IsDead { get; private set; }

    private float maxHealth;

    private void Start()
    {
        if (playerData == null)
        {
            Debug.LogError("PlayerHealth is missing PlayerData.", this);
            enabled = false;
            return;
        }

        maxHealth = playerData.maxHealth;
        currentHealth = maxHealth;
        IsDead = false;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }

    public void IncreaseMaxHealth(float amount, bool healByIncrease)
    {
        if (amount <= 0f)
            return;

        maxHealth += amount;

        if (healByIncrease)
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;

        Debug.Log("Player Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            IsDead = true;

            Debug.Log("Player Dead");

            gameObject.SetActive(false);
        }
    }
}
