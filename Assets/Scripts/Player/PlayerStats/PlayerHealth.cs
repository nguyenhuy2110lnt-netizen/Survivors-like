using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private PlayerData playerData;

    public float currentHealth { get; private set; }
    public bool IsDead { get; private set; }

    private void Start()
    {
        currentHealth = playerData.maxHealth;
        IsDead = false;
    }

    public float GetMaxHealth()
    {
        return playerData.maxHealth;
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