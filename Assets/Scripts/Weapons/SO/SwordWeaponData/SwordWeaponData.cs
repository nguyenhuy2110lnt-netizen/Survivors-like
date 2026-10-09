using UnityEngine;

[CreateAssetMenu(fileName = "newSwordWeaponData", menuName = "Data/Weapon Data/Sword Weapon")]
public class SwordWeaponData : ScriptableObject
{
    [Header("Attack Stats")]
    [Min(0f)] public float damage = 15f;
    [Min(0.01f)] public float attackRange = 2.5f;
    [Tooltip("Cooldown applied after the four-hit combo completes.")]
    [Min(0.05f)] public float comboCooldown = 3f;
    [Tooltip("Optional short gap between successive slashes; set to 0 for immediate chaining.")]
    [Min(0f)] public float slashInterval = 0.15f;
    [Range(1f, 360f)] public float slashArc = 120f;

    [Header("Finisher")]
    [Min(0f)] public float knockbackStrength = 1f;
    [Tooltip("Damage multiplier applied to Slash4 only.")]
    [Min(1f)] public float finalSlashDamageMultiplier = 1.5f;

    [Header("Animation and Placement")]
    [Min(0.1f)] public float animationSpeed = 1f;
    [Tooltip("Distance the slash visual is placed in front of the Player, clamped to stay between the Player and target.")]
    [Min(0f)] public float slashForwardOffset = 0.75f;
    [Tooltip("Rotation correction in degrees if the sword art's default facing differs from the target direction.")]
    public float spriteAngleOffset;
}
