using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 30f;
    [SerializeField] private GameObject destroyEffect;

    [Header("Damage Text")]
    [SerializeField] private GameObject damageTextPrefab;

    private Canvas damageCanvas;

    public float CurrentHealth { get; private set; }

    private void Start()
    {
        CurrentHealth = maxHealth;

        damageCanvas = FindFirstObjectByType<Canvas>();
    }

    public void TakeDamage(float damage)
    {
        CurrentHealth -= damage;

        ShowDamage(damage);

        Debug.Log("Enemy HP: " + CurrentHealth);

        if (CurrentHealth <= 0)
        {
            Die();
        }
    }

    private void ShowDamage(float damage)
    {
        if (damageCanvas == null)
            return;

        GameObject damageObject = Instantiate(
            damageTextPrefab,
            damageCanvas.transform
        );

        Vector3 screenPosition = Camera.main.WorldToScreenPoint(
            transform.position + Vector3.up
        );

        damageObject.transform.position = screenPosition;

        DamageText damageText = damageObject.GetComponent<DamageText>();

        if (damageText != null)
        {
            damageText.Setup(damage);
        }
    }

    private void Die()
    {
        if (destroyEffect != null)
        {
            Instantiate(
                destroyEffect,
                transform.position,
                Quaternion.identity
            );
        }

        Destroy(gameObject);
    }
}