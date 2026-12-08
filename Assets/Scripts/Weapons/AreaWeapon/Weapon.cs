using UnityEngine;
using UnityEngine.SceneManagement;

public class Weapon : MonoBehaviour, IPlayerDeathHandler
{
    [SerializeField] private GameObject areaWeaponPrefab;
    [SerializeField] private float cooldown = 5f;

    public GameObject AreaWeaponPrefab => areaWeaponPrefab;
    public float Cooldown => cooldown;

    private float spawnCounter;
    private PlayerHealth playerHealth;

    private void Awake()
    {
        playerHealth = GetComponentInParent<PlayerHealth>();
    }

    private void Update()
    {
        // Chỉ hoạt động ở GamePlay
        if (SceneManager.GetActiveScene().name != "GamePlay" || Time.timeScale <= 0f ||
            !IsPlayerAlive())
            return;
        spawnCounter += Time.deltaTime;

        if (spawnCounter >= cooldown)
        {
            spawnCounter -= cooldown;
            SpawnAreaWeapon();
        }
    }

    private void SpawnAreaWeapon()
    {
        if (!IsPlayerAlive() || areaWeaponPrefab == null)
            return;

        GameObject areaEffect = Instantiate(
            areaWeaponPrefab,
            transform.position,
            Quaternion.identity,
            transform
        );

        if (areaEffect != null)
            GameSfxPlayer.PlayAreaWeaponPulse();
    }

    public void StopForPlayerDeath()
    {
        spawnCounter = 0f;

        AreaWeapon[] activeEffects = GetComponentsInChildren<AreaWeapon>(true);
        for (int i = 0; i < activeEffects.Length; i++)
        {
            AreaWeapon effect = activeEffects[i];
            if (effect == null)
                continue;

            effect.gameObject.SetActive(false);
            Destroy(effect.gameObject);
        }
    }

    private bool IsPlayerAlive()
    {
        return playerHealth == null || !playerHealth.IsDead;
    }
}
