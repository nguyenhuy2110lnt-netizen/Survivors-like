using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerStatsUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject statsPanel;
    [SerializeField] private InputActionReference toggleStatsAction;

    [Header("Text Fields")]
    [SerializeField] private TMP_Text attributesText;
    [SerializeField] private TMP_Text skillsText;

    [Header("Refresh")]
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.1f;

    private Player player;
    private PlayerHealth playerHealth;
    private PlayerExperience playerExperience;
    private PlayerData playerData;
    private Weapon areaWeapon;
    private BallWeapon ballWeapon;
    private AreaWeaponData areaWeaponData;
    private BallProjectileData ballProjectileData;
    private float refreshTimer;

    private void OnEnable()
    {
        if (toggleStatsAction != null)
            toggleStatsAction.action.Enable();
    }

    private void OnDisable()
    {
        if (toggleStatsAction != null)
            toggleStatsAction.action.Disable();
    }
    private void Start()
    {
        if (statsPanel != null)
            statsPanel.SetActive(false);
    }

    private void Update()
    {
        if (toggleStatsAction != null &&
            toggleStatsAction.action.WasPressedThisFrame() &&
            statsPanel != null)
        {
            statsPanel.SetActive(!statsPanel.activeSelf);
        }

        if (!TryResolvePlayerReferences())
            return;

        refreshTimer -= Time.unscaledDeltaTime;

        if (refreshTimer > 0f)
            return;

        refreshTimer = refreshInterval;
        RefreshDisplay();
    }

    private bool TryResolvePlayerReferences()
    {
        if (Player.Instance == null)
            return false;

        if (player != Player.Instance)
        {
            player = Player.Instance;
            playerHealth = player.GetComponent<PlayerHealth>();
            playerExperience = player.GetComponent<PlayerExperience>();
            playerData = player.Data;
            areaWeapon = player.GetComponentInChildren<Weapon>(true);
            ballWeapon = player.GetComponentInChildren<BallWeapon>(true);
        }

        if (areaWeaponData == null &&
            areaWeapon != null &&
            areaWeapon.AreaWeaponPrefab != null)
        {
            AreaWeapon areaPrefab =
                areaWeapon.AreaWeaponPrefab.GetComponent<AreaWeapon>();

            if (areaPrefab != null)
                areaWeaponData = areaPrefab.Data;
        }

        if (ballProjectileData == null &&
            ballWeapon != null &&
            ballWeapon.ProjectilePrefab != null)
        {
            BallProjectile ballPrefab =
                ballWeapon.ProjectilePrefab.GetComponent<BallProjectile>();

            if (ballPrefab != null)
                ballProjectileData = ballPrefab.Data;
        }

        return playerHealth != null &&
               playerExperience != null &&
               playerData != null;
    }

    private void RefreshDisplay()
    {
        if (attributesText != null)
        {
            attributesText.text =
                $"LEVEL {playerExperience.Level}\n" +
                $"HP: {Mathf.RoundToInt(playerHealth.currentHealth)} / " +
                $"{Mathf.RoundToInt(playerHealth.GetMaxHealth())}\n" +
                $"XP: {Mathf.FloorToInt(playerExperience.CurrentExperience)} / " +
                $"{Mathf.CeilToInt(playerExperience.ExperienceToNextLevel)}\n" +
                $"MOVE SPEED: {playerData.movementVelocity:0.0}";
        }

        if (skillsText != null)
        {
            string areaStats = areaWeaponData == null
                ? "AREA SKILL\nNot configured"
                : "AREA SKILL\n" +
                  $"Damage: {areaWeaponData.damage:0.0}\n" +
                  $"Duration: {areaWeaponData.duration:0.0}s\n" +
                  $"Hit Interval: {areaWeaponData.damageInterval:0.0}s\n" +
                  $"Cooldown: {GetAreaCooldown():0.0}s";

            string ballStats = ballProjectileData == null
                ? "BALL SKILL\nNot configured"
                : "BALL SKILL\n" +
                  $"Damage: {ballProjectileData.damage:0.0}\n" +
                  $"Speed: {ballProjectileData.speed:0.0}\n" +
                  $"Max Hits: {ballProjectileData.maxHits}\n" +
                  $"Cooldown: {GetBallCooldown():0.0}s\n" +
                  $"Projectiles: {GetBallProjectileCount()}\n" +
                  $"Target Range: {GetBallTargetRange():0.0}\n" +
                  $"Spread: {GetBallSpread():0.0}°";

            skillsText.text = areaStats + "\n\n" + ballStats;
        }
    }

    private float GetAreaCooldown()
    {
        return areaWeapon == null ? 0f : areaWeapon.Cooldown;
    }

    private float GetBallCooldown()
    {
        return ballWeapon == null ? 0f : ballWeapon.Cooldown;
    }

    private int GetBallProjectileCount()
    {
        return ballWeapon == null ? 0 : ballWeapon.ProjectileCount;
    }

    private float GetBallSpread()
    {
        return ballWeapon == null ? 0f : ballWeapon.SpreadAngle;
    }

    private float GetBallTargetRange()
    {
        return ballWeapon == null ? 0f : ballWeapon.TargetRange;
    }
}
