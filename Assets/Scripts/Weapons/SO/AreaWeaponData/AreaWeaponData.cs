using UnityEngine;

[CreateAssetMenu(fileName = "newAreaWeaponData", menuName = "Data/Weapon Data/Area Weapon")]
public class AreaWeaponData : ScriptableObject
{
    [Header("Damage")]
    [Min(0.01f)] public float duration = 3f;
    [Min(0f)] public float damage = 10f;
    [Min(0.01f)] public float damageInterval = 0.5f;

    [Header("Scale Animation")]
    [Min(0f)] public float scaleInTime = 0.3f;
    [Min(0f)] public float scaleOutTime = 0.3f;
}
