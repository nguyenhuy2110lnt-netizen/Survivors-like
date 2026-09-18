using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private GameObject destroyEffect;

    public float CurrentHealth { get; private set; }

    private void Start()
    {
        CurrentHealth = maxHealth;

    }

    public void TakeDamage(float damage)
    {
        CurrentHealth -= damage;

        Debug.Log("Enemy HP: " + CurrentHealth);

        if (CurrentHealth <= 0)
        {
            Die();
        }
    }
    private void Die()
    {
        if (destroyEffect != null)
        {
            Instantiate(destroyEffect, transform.position, Quaternion.identity);

        }
        Destroy(gameObject);
    }
}
