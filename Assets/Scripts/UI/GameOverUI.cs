using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button returnToFarmButton;

    private PlayerHealth playerHealth;
    private bool hasShownGameOver;
    private bool isReturningToFarm;

    private void Awake()
    {
        if (gameOverPanel == null)
        {
            Transform panel = transform.Find("GameOverPanel");
            if (panel != null)
                gameOverPanel = panel.gameObject;
        }

        if (returnToFarmButton == null && gameOverPanel != null)
        {
            Transform button = gameOverPanel.transform.Find("ReturnToFarmButton");
            if (button != null)
                returnToFarmButton = button.GetComponent<Button>();
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        else
            Debug.LogError("GameOverUI could not find the existing GameOverPanel.", this);

        if (returnToFarmButton != null)
            returnToFarmButton.onClick.AddListener(ReturnToFarm);
        else
            Debug.LogError("GameOverUI could not find the existing ReturnToFarmButton.", this);
    }

    private void Start()
    {
        ResolvePlayerHealth();
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.Died -= HandlePlayerDied;

        if (returnToFarmButton != null)
            returnToFarmButton.onClick.RemoveListener(ReturnToFarm);
    }

    private void ResolvePlayerHealth()
    {
        Player player = Player.Instance;
        if (player == null)
            return;

        PlayerHealth resolvedHealth = player.GetComponent<PlayerHealth>();
        if (resolvedHealth == playerHealth)
        {
            if (resolvedHealth != null && resolvedHealth.IsDead)
                HandlePlayerDied();
            return;
        }

        if (playerHealth != null)
            playerHealth.Died -= HandlePlayerDied;

        playerHealth = resolvedHealth;
        if (playerHealth == null)
            return;

        playerHealth.Died += HandlePlayerDied;
        if (playerHealth.IsDead)
            HandlePlayerDied();
    }

    private void HandlePlayerDied()
    {
        if (hasShownGameOver)
            return;

        hasShownGameOver = true;
        Time.timeScale = 0f;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
        }
    }

    private void ReturnToFarm()
    {
        if (isReturningToFarm)
            return;

        isReturningToFarm = true;
        if (returnToFarmButton != null)
            returnToFarmButton.interactable = false;

        Time.timeScale = 1f;

        if (playerHealth != null)
            playerHealth.RestoreAfterReturningToFarm();

        SceneManager.LoadScene(FarmSceneName);
    }
}
