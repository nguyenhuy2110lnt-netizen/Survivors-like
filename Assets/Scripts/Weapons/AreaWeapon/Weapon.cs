using UnityEngine;
using UnityEngine.SceneManagement;

public class Weapon : MonoBehaviour
{
    [SerializeField] private GameObject areaWeaponPrefab;
    [SerializeField] private float cooldown = 5f;

    public GameObject AreaWeaponPrefab => areaWeaponPrefab;
    public float Cooldown => cooldown;

    private float spawnCounter;

    private void Update()
    {
        // Chỉ hoạt động ở GamePlay
        if (SceneManager.GetActiveScene().name != "GamePlay")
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
        Instantiate(
            areaWeaponPrefab,
            transform.position,
            Quaternion.identity,
            transform
        );
    }
}
