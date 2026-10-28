using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

public class CameraFollow2D : MonoBehaviour
{
    private CinemachineCamera vcam;

    private void OnEnable()
    {
        CacheCamera();
        SceneManager.sceneLoaded += HandleSceneLoaded;
        RefreshFollowTarget();
    }

    private void Start()
    {
        RefreshFollowTarget();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void LateUpdate()
    {
        // Retry only while the target differs. The Farm scene's serialized
        // target can point at its temporary Player duplicate, which is
        // destroyed after the persistent Player adopts the Farm spawn point.
        if (vcam == null || vcam.Follow != GetActivePlayerTransform())
            RefreshFollowTarget();
    }

    private void RefreshFollowTarget()
    {
        CacheCamera();
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy || vcam == null ||
            !vcam.isActiveAndEnabled)
        {
            return;
        }

        Transform currentPlayer = GetActivePlayerTransform();
        if (vcam.Follow != currentPlayer)
            vcam.Follow = currentPlayer;
    }

    private Transform GetActivePlayerTransform()
    {
        Player player = Player.Instance;
        return player != null && player.isActiveAndEnabled && player.gameObject.activeInHierarchy
            ? player.transform
            : null;
    }

    private void CacheCamera()
    {
        if (vcam == null)
            vcam = GetComponent<CinemachineCamera>();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshFollowTarget();
    }
}
