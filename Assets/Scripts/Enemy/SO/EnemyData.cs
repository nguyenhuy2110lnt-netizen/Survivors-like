using System;
using UnityEngine;

[CreateAssetMenu(fileName = "newEnemyData", menuName = "Data/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Health")]
    [Min(0.01f)] public float maxHealth = 30f;

    [Header("Combat")]
    [Min(0f)] public float contactDamage = 5f;
    [Min(0f)] public float experienceReward = 1f;

    [Header("Movement")]
    [Min(0f)] public float moveSpeed = 1f;

    [Header("Visuals")]
    public bool isSpriteFacingRight = false;
    public GameObject destroyEffect;

    [Header("Material Drops")]
    [Tooltip("Percentage chance that this enemy drops materials when it dies.")]
    [Range(0f, 100f)] public float dropChance = 30f;
    [Tooltip("After the drop chance succeeds, one valid entry is chosen at random. Configure the current material types here.")]
    public ToolData[] dropItemTypes = Array.Empty<ToolData>();
    [Min(1)] public int minimumDropCount = 1;
    [Min(1)] public int maximumDropCount = 1;

    private void OnValidate()
    {
        dropChance = Mathf.Clamp(dropChance, 0f, 100f);
        minimumDropCount = Mathf.Max(1, minimumDropCount);
        maximumDropCount = Mathf.Max(minimumDropCount, maximumDropCount);
    }
}
