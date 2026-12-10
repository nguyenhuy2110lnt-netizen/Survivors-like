using UnityEngine;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    [System.Serializable]
    public class Wave
    {
        public GameObject enemyPrefab;
        public float spawnTimer;
        public float spawnInterval = 1f;
        public int enemiesPerWave = 20;
        public int spawnedEnemyCount;
    }

    public List<Wave> waves;
    public int waveNumber;

    [Header("Difficulty Scaling")]
    [SerializeField, Min(1f)] private float secondsPerDifficultyStep = 60f;
    [SerializeField, Min(0f)] private float healthIncreasePerStep = 0.15f;
    [SerializeField, Min(0f)] private float damageIncreasePerStep = 0.08f;
    [SerializeField, Min(0f)] private float moveSpeedIncreasePerStep = 0.03f;
    [SerializeField, Min(1f)] private float maximumMoveSpeedMultiplier = 1.5f;

    private float elapsedActiveTime;

    [Header("Spawn Points")]
    public Transform topLeft;
    public Transform topRight;
    public Transform bottomLeft;
    public Transform bottomRight;

    void Update()
    {
        if (Player.Instance == null) return;

        PlayerHealth playerHealth = Player.Instance.GetComponent<PlayerHealth>();

        if (playerHealth != null && playerHealth.IsDead)
        {
            return;
        }

        elapsedActiveTime += Time.deltaTime;

        waves[waveNumber].spawnTimer += Time.deltaTime;

        if (waves[waveNumber].spawnTimer >= waves[waveNumber].spawnInterval)
        {
            waves[waveNumber].spawnTimer = 0f;
            SpawnEnemy();
        }

        if (waves[waveNumber].spawnedEnemyCount >= waves[waveNumber].enemiesPerWave)
        {
            waves[waveNumber].spawnedEnemyCount = 0;

            // Tăng tốc độ spawn
            if (waves[waveNumber].spawnInterval > 0.2f)
            {
                waves[waveNumber].spawnInterval *= 0.95f;
            }

            waveNumber++;
        }

        if (waveNumber >= waves.Count)
        {
            waveNumber = 0;
        }
    }

    private void SpawnEnemy()
    {
        GameObject spawnedEnemy = Instantiate(
            waves[waveNumber].enemyPrefab,
            RandomSpawnPoint(),
            Quaternion.identity
        );

        int difficultyStep = Mathf.FloorToInt(
            elapsedActiveTime / Mathf.Max(1f, secondsPerDifficultyStep)
        );
        float healthMultiplier = 1f + difficultyStep * Mathf.Max(0f, healthIncreasePerStep);
        float damageMultiplier = 1f + difficultyStep * Mathf.Max(0f, damageIncreasePerStep);
        float moveSpeedMultiplier = Mathf.Min(
            1f + difficultyStep * Mathf.Max(0f, moveSpeedIncreasePerStep),
            Mathf.Max(1f, maximumMoveSpeedMultiplier)
        );

        Enemy enemy = spawnedEnemy.GetComponent<Enemy>();
        if (enemy != null)
            enemy.ApplyDifficultyScaling(damageMultiplier, moveSpeedMultiplier);

        EnemyHealth enemyHealth = spawnedEnemy.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
            enemyHealth.ApplyHealthMultiplier(healthMultiplier);

        waves[waveNumber].spawnedEnemyCount++;
    }

    private Vector2 RandomSpawnPoint()
    {
        int side = Random.Range(0, 4);

        Vector2 spawnPoint;

        if (side == 0)
        {
            // TOP
            spawnPoint.x = Random.Range(
                topLeft.position.x,
                topRight.position.x
            );

            spawnPoint.y = topLeft.position.y;
        }
        else if (side == 1)
        {
            // BOTTOM
            spawnPoint.x = Random.Range(
                bottomLeft.position.x,
                bottomRight.position.x
            );

            spawnPoint.y = bottomLeft.position.y;
        }
        else if (side == 2)
        {
            // LEFT
            spawnPoint.x = topLeft.position.x;

            spawnPoint.y = Random.Range(
                bottomLeft.position.y,
                topLeft.position.y
            );
        }
        else
        {
            // RIGHT
            spawnPoint.x = topRight.position.x;

            spawnPoint.y = Random.Range(
                bottomRight.position.y,
                topRight.position.y
            );
        }

        return spawnPoint;
    }
}
