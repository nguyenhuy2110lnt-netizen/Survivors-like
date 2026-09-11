using UnityEngine;

public class SceneSpawnManager : MonoBehaviour
{
    private void Start()
    {
        // Tìm Player đã được mang từ Scene 1 sang
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            // Đưa Player về vị trí SpawnPoint này
            player.transform.position = transform.position;
        }
    }
}