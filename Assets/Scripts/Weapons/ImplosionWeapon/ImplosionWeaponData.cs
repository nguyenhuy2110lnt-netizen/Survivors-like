using UnityEngine;

[CreateAssetMenu(fileName = "newImplosionWeaponData", menuName = "Data/Weapon Data/Implosion Weapon")]
public class ImplosionWeaponData : ScriptableObject
{
    private static Sprite defaultIcon;

    [Header("Attack")]
    [Min(0f)] public float damage = 28f;
    [Min(0.05f)] public float cooldown = 7f;
    [Min(0.1f)] public float targetRange = 9f;
    [Min(0.1f)] public float areaRadius = 2.7f;
    [Min(0f)] public float pullStrength = 5f;
    [Min(0.1f)] public float suctionDuration = 0.8f;
    [Min(0.05f)] public float stillDuration = 0.22f;
    [Min(0.05f)] public float burstDuration = 0.5f;
    [Min(1)] public int implosionsPerCast = 1;

    [Header("Display")]
    public Sprite icon;

    public Sprite Icon => icon != null ? icon : GetDefaultIcon();

    public static Sprite GetDefaultIcon()
    {
        if (defaultIcon != null)
            return defaultIcon;

        const int size = 32;
        const float center = (size - 1) * 0.5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[size * size];
        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 deepViolet = new Color32(28, 18, 54, 255);
        Color32 violet = new Color32(58, 36, 112, 255);
        Color32 brightViolet = new Color32(106, 68, 192, 255);
        Color32 lavender = new Color32(160, 128, 240, 255);
        Color32 pale = new Color32(216, 200, 255, 255);
        Color32 voidColor = new Color32(5, 4, 10, 255);
        Color32 white = new Color32(255, 255, 255, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) + Mathf.PI;
                Color32 color = clear;

                if (distance <= 14.5f)
                {
                    color = deepViolet;
                    if (distance >= 11.5f)
                    {
                        int segment = Mathf.FloorToInt(angle * 8f);
                        color = segment % 5 == 0 ? violet : brightViolet;
                        if (distance >= 13.5f && segment % 4 != 0)
                            color = pale;
                    }
                    else if (distance <= 8.5f)
                    {
                        color = voidColor;
                    }
                    else if (distance <= 10f)
                    {
                        color = Mathf.Sin(angle * 3f) > 0f ? lavender : brightViolet;
                    }

                    bool diagonalStreak = Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy)) < 0.75f;
                    if (diagonalStreak && distance > 9f && distance < 13.5f)
                        color = pale;
                    if (Mathf.Abs(dx) < 0.6f && Mathf.Abs(dy) < 0.6f)
                        color = white;
                }

                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        defaultIcon = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            size);
        defaultIcon.hideFlags = HideFlags.HideAndDontSave;
        return defaultIcon;
    }

    private void OnValidate()
    {
        damage = Mathf.Max(0f, damage);
        cooldown = Mathf.Max(0.05f, cooldown);
        targetRange = Mathf.Max(0.1f, targetRange);
        areaRadius = Mathf.Max(0.1f, areaRadius);
        pullStrength = Mathf.Max(0f, pullStrength);
        suctionDuration = Mathf.Max(0.1f, suctionDuration);
        stillDuration = Mathf.Max(0.05f, stillDuration);
        burstDuration = Mathf.Max(0.05f, burstDuration);
        implosionsPerCast = Mathf.Max(1, implosionsPerCast);
    }
}
