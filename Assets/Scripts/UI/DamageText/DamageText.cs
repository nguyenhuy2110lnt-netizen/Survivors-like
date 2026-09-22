using UnityEngine;
using TMPro;

public class DamageText : MonoBehaviour
{
    [SerializeField] private TMP_Text damageText;

    [SerializeField] private float moveSpeed = 50f;
    [SerializeField] private float duration = 0.5f;

    private float timer;

    public void Setup(float damage)
    {
        damageText.text = Mathf.RoundToInt(damage).ToString();
    }

    private void Update()
    {
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;

        timer += Time.deltaTime;

        if (timer >= duration)
        {
            Destroy(gameObject);
        }
    }
}