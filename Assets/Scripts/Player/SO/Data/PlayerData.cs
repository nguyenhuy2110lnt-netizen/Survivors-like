using UnityEngine;

[CreateAssetMenu(fileName = "newPlayerData", menuName = "Data/Player Data/Base Data")]
public class PlayerData : ScriptableObject
{
    [Header("Movement")]
    public float movementVelocity = 5f;

    [Header("Health")]
    public float maxHealth = 100;

    [Header("Experience")]
    public float firstLevelExperienceRequirement = 10f;
    public float experienceRequirementMultiplier = 1.3f;
}