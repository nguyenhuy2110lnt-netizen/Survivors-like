using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private EnemyData enemyData;

    [Header("Damage Text")]
    [SerializeField] private GameObject damageTextPrefab;

    private float maxHealth;
    private GameObject destroyEffect;
    private float experienceReward;
    private bool isDead;
    private Canvas damageCanvas;

    public float CurrentHealth { get; private set; }

    private void Start()
    {
        if (enemyData == null)
        {
            Debug.LogError("EnemyHealth is missing EnemyData.", this);
            return;
        }

        maxHealth = enemyData.maxHealth;
        destroyEffect = enemyData.destroyEffect;
        experienceReward = enemyData.experienceReward;
        CurrentHealth = maxHealth;

        damageCanvas = FindFirstObjectByType<Canvas>();
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
    return;
        CurrentHealth -= damage;

        ShowDamage(damage);

        Debug.Log("Enemy HP: " + CurrentHealth);

       if (CurrentHealth <= 0f)
{
    Kill();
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
    public void Kill()
{
    if (isDead)
        return;

    isDead = true;

    if (Player.Instance != null)
    {
        PlayerExperience playerExperience =
            Player.Instance.GetComponent<PlayerExperience>();

        if (playerExperience != null)
        {
            playerExperience.AddExperience(experienceReward);
        }
    }

    Die();
}
}
