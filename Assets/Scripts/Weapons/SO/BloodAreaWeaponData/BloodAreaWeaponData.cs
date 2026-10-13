using UnityEngine;

[CreateAssetMenu(fileName = "newBloodAreaWeaponData", menuName = "Data/Weapon Data/Blood Area Weapon")]
public class BloodAreaWeaponData : ScriptableObject
{
    [Header("Attack")]
    [Min(0f)] public float damage = 10f;
    [Min(0.05f)] public float cooldown = 5f;
    [Min(0.01f)] public float targetRange = 8f;
    [Min(0.01f)] public float areaRadius = 2.5f;
    [Min(0.01f)] public float duration = 3f;
    [Min(0.01f)] public float damageInterval = 0.5f;
    [Range(0f, 0.8f)] public float slowPercent = 0.2f;
    [Min(1)] public int maxActiveAreas = 2;

    [Header("Effect")]
    [Min(0.02f)] public float overlapCheckInterval = 0.1f;
}
