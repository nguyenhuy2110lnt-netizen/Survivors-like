using UnityEngine;

[CreateAssetMenu(fileName = "newBloodWeaponData", menuName = "Data/Weapon Data/Blood Weapon")]
public class BloodWeaponData : ScriptableObject
{
    [Header("Attack")]
    [Min(0f)] public float damage = 8f;
    [Min(0.05f)] public float cooldown = 6f;
    [Min(0.01f)] public float damageInterval = 0.5f;
    [Min(0.01f)] public float duration = 3f;
    [Min(0.01f)] public float radius = 2.5f;

    [Header("Crowd Control")]
    [Min(0f)] public float pullStrength = 2.5f;
    [Min(0.01f)] public float minimumDistance = 0.35f;

    [Header("Projectile")]
    [Min(0.01f)] public float projectileSpeed = 8f;
    [Min(0.01f)] public float targetRange = 12f;

    [Header("Animation Timing")]
    [Min(0f)] public float startAnimationDuration = 0.25f;
    [Min(0f)] public float endAnimationDuration = 0.25f;
}
