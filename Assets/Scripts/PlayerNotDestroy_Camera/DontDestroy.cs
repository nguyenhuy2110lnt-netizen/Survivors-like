using UnityEngine;

public class DontDestroy : MonoBehaviour
{
    private static DontDestroy instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // Hủy ngay lập tức và dừng hàm Awake để tránh bị gọi nhầm reference
            Destroy(gameObject);
            return; 
        }
    }
}