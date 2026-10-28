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
    [Tooltip("One entry is chosen at random for each enemy death. Configure the current two material types here.")]
    public ToolData[] dropItemTypes = Array.Empty<ToolData>();
    [Min(1)] public int minimumDropCount = 1;
    [Min(1)] public int maximumDropCount = 1;

    private void OnValidate()
    {
        minimumDropCount = Mathf.Max(1, minimumDropCount);
        maximumDropCount = Mathf.Max(minimumDropCount, maximumDropCount);
    }
}
