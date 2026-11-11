using UnityEngine;

public enum FarmTreeSize
{
    Small,
    Large
}

[CreateAssetMenu(fileName = "FarmTreeData", menuName = "Farming/Tree Data")]
public sealed class FarmTreeData : ScriptableObject
{
    [SerializeField] private string treeName = "Tree";
    [SerializeField] private FarmTreeSize size;
    [SerializeField] private Sprite[] trunkSprites = System.Array.Empty<Sprite>();
    [SerializeField] private Sprite[] foliageSprites = System.Array.Empty<Sprite>();
    [SerializeField, Min(1)] private int chopsToDestroy = 3;
    [SerializeField, Min(1)] private int woodPerChop = 1;

    public string TreeName => treeName;
    public FarmTreeSize Size => size;
    public int ChopsToDestroy => Mathf.Max(1, chopsToDestroy);
    public int WoodPerChop => Mathf.Max(1, woodPerChop);
    public int TrunkPartCount => trunkSprites != null ? trunkSprites.Length : 0;
    public int FoliagePartCount => foliageSprites != null ? foliageSprites.Length : 0;
    public bool IsValid => HasCompleteSpriteSet(trunkSprites) && HasCompleteSpriteSet(foliageSprites);

    public Sprite GetTrunkSprite(int index)
    {
        return trunkSprites != null && index >= 0 && index < trunkSprites.Length
            ? trunkSprites[index]
            : null;
    }

    public Sprite GetFoliageSprite(int index)
    {
        return foliageSprites != null && index >= 0 && index < foliageSprites.Length
            ? foliageSprites[index]
            : null;
    }

    private bool HasCompleteSpriteSet(Sprite[] sprites)
    {
        int expectedPartCount = size == FarmTreeSize.Small ? 1 : 2;
        if (sprites == null || sprites.Length != expectedPartCount)
            return false;

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null)
                return false;
        }

        return true;
    }
}
