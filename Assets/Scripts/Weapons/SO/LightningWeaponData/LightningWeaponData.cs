using UnityEngine;

[CreateAssetMenu(fileName = "newLightningWeaponData", menuName = "Data/Weapon Data/Lightning Weapon")]
public class LightningWeaponData : ScriptableObject
{
    [Header("Chain Attack")]
    [Min(0f)] public float damage = 10f;
    [Min(0.05f)] public float cooldown = 4f;
    [Min(0.01f)] public float targetRange = 8f;
    [Min(1)] public int maxTargets = 4;
    [Min(0f)] public float chainDelay = 0.2f;
    [Range(0f, 1f)] public float damageReductionPerJump = 0.2f;

    [Header("Effect")]
    [Min(0.01f)] public float effectDuration = 1f;
}
