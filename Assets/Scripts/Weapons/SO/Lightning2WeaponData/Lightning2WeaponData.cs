using UnityEngine;

[CreateAssetMenu(fileName = "newLightning2WeaponData", menuName = "Data/Weapon Data/Lightning2 Weapon")]
public class Lightning2WeaponData : ScriptableObject
{
    [Header("Thunder Strike")]
    [Min(0f)] public float damage = 30f;
    [Min(0.05f)] public float cooldown = 4f;
    [Min(0.01f)] public float targetRange = 10f;
    [Min(0.01f)] public float impactRadius = 2f;
    [Min(1)] public int strikeCount = 1;
    [Min(0f)] public float strikeInterval = 0.25f;
}
