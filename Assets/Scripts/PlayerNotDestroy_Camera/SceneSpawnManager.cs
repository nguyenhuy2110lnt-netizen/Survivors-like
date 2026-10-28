using UnityEngine;

public class SceneSpawnManager : MonoBehaviour
{
    private void Start()
    {
        PlacePlayerAtSpawn();
    }

    public void PlacePlayerAtSpawn()
    {
        Player player = Player.Instance;
        if (player == null)
        {
            GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
            if (taggedPlayer != null)
                player = taggedPlayer.GetComponent<Player>();
        }

        if (player == null)
            return;

        player.transform.SetPositionAndRotation(transform.position, transform.rotation);
        player.SetVelocity(Vector2.zero);
    }
}
