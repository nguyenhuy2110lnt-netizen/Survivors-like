using UnityEngine;

[CreateAssetMenu(fileName = "newBallProjectileData", menuName = "Data/Weapon Data/Ball Projectile")]
public class BallProjectileData : ScriptableObject
{
    [Header("Movement")]
    [Min(0.01f)] public float speed = 5f;
    [Min(0.01f)] public float lifetime = 5f;

    [Header("Damage")]
    [Min(0f)] public float damage = 10f;
    [Min(1)] public int maxHits = 2;
}
