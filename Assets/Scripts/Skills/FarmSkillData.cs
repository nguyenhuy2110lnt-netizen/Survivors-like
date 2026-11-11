using UnityEngine;

[CreateAssetMenu(fileName = "FarmSkill", menuName = "Skills/Farm Skill")]
public sealed class FarmSkillData : ScriptableObject
{
    [SerializeField] private string skillId;
    [SerializeField] private string skillName;
    [SerializeField] private Sprite icon;
    [TextArea(2, 5)]
    [SerializeField] private string description;
    [SerializeField, Min(0f)] private float cost = 1f;

    public string SkillId => skillId;
    public string SkillName => skillName;
    public Sprite Icon => icon;
    public string Description => description;
    public float Cost => Mathf.Max(0f, cost);
}
