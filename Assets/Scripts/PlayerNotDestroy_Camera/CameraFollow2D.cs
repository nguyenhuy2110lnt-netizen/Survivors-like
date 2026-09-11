using UnityEngine;
using Unity.Cinemachine;

public class CameraFollow2D : MonoBehaviour
{
    private CinemachineCamera vcam;

    private void Awake()
    {
        vcam = GetComponent<CinemachineCamera>();
    }

    private void Start()
    {
        // Tìm Player trong Scene khi chuyển Scene
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null && vcam != null)
        {
            vcam.Follow = player.transform;
        }
    }
}