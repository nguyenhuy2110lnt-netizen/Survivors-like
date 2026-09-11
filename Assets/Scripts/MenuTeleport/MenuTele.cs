using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuTele : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private GameObject teleportUI; // Kéo GameObject 'Teleport' vào đây

    [Header("Scene Config")]
    [SerializeField] private string sceneToLoad = "GamePlay"; // Tên scene muốn chuyển đến

    private void Start()
    {
        // Ẩn UI chọn khi mới bắt đầu game
        SetUIActive(false);
    }

    // Khi Player bước vào cổng
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            SetUIActive(true);
        }
    }

    // Khi Player đi ra khỏi cổng
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            SetUIActive(false);
        }
    }

    // Hàm gán cho nút Start
    public void OnClickStart()
    {
        // Ẩn UI trước khi load scene để tránh đọng UI thừa
        SetUIActive(false); 
        SceneManager.LoadScene(sceneToLoad);
    }

    // Hàm gán cho nút Exit
    public void OnClickExit()
    {
        SetUIActive(false);
    }

    // Hàm hỗ trợ bật/tắt UI an toàn (Chống lỗi MissingReferenceException)
    private void SetUIActive(bool isActive)
    {
        if (teleportUI != null)
        {
            teleportUI.SetActive(isActive);
        }
    }
}