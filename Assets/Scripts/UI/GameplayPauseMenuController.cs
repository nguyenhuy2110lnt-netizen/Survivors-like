using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameplayPauseMenuController : MonoBehaviour
{
    private const string GameplaySceneName = "GamePlay";

    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button backToFarmButton;
    [SerializeField] private Button exitButton;

    private GameObject levelUpPanel;
    private GameObject gameOverPanel;
    private bool isReturningToFarm;

    private void Awake()
    {
        if (menuPanel == null)
            menuPanel = FindChild(transform, "MenuPanel")?.gameObject;

        if (menuPanel != null)
        {
            if (resumeButton == null)
                resumeButton = FindButton(menuPanel.transform, "ResumeButton");
            if (backToFarmButton == null)
                backToFarmButton = FindButton(menuPanel.transform, "BackToFarmButton");
            if (exitButton == null)
                exitButton = FindButton(menuPanel.transform, "ExitButton");
            menuPanel.SetActive(false);
        }
        else
        {
            Debug.LogError("GameplayPauseMenuController could not find MenuPanel.", this);
        }

        levelUpPanel = FindChild(transform, "LevelUp Panel")?.gameObject;
        gameOverPanel = FindChild(transform, "GameOverPanel")?.gameObject;

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);
        else
            Debug.LogError("GameplayPauseMenuController could not find ResumeButton.", this);

        if (backToFarmButton != null)
            backToFarmButton.onClick.AddListener(BackToFarm);
        else
            Debug.LogError("GameplayPauseMenuController could not find BackToFarmButton.", this);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);
        else
            Debug.LogError("GameplayPauseMenuController could not find ExitButton.", this);
    }

    private void OnDestroy()
    {
        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);
        if (backToFarmButton != null)
            backToFarmButton.onClick.RemoveListener(BackToFarm);
        if (exitButton != null)
            exitButton.onClick.RemoveListener(ExitGame);
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != GameplaySceneName ||
            Keyboard.current == null ||
            !Keyboard.current.escapeKey.wasPressedThisFrame ||
            isReturningToFarm)
        {
            return;
        }

        if (menuPanel != null && menuPanel.activeSelf)
        {
            ResumeGame();
            return;
        }

        if (Time.timeScale <= 0f || IsOtherModalOpen())
            return;

        menuPanel.SetActive(true);
        menuPanel.transform.SetAsLastSibling();
        Time.timeScale = 0f;
    }

    private void ResumeGame()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    private void BackToFarm()
    {
        if (isReturningToFarm)
            return;

        isReturningToFarm = true;
        if (backToFarmButton != null)
            backToFarmButton.interactable = false;

        GameSfxPlayer.PlayBackToFarm();
        Time.timeScale = 1f;
        SceneTransitionFlow.ReturnToFarm(HandleFarmTransitionCompleted);
    }

    private void HandleFarmTransitionCompleted(bool succeeded)
    {
        if (succeeded)
            return;

        isReturningToFarm = false;
        if (backToFarmButton != null)
            backToFarmButton.interactable = true;

        if (SceneManager.GetActiveScene().name == GameplaySceneName)
        {
            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
                menuPanel.transform.SetAsLastSibling();
            }

            Time.timeScale = 0f;
        }

        Debug.LogError("Could not return to the Famer scene.", this);
    }

    private void ExitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool IsOtherModalOpen()
    {
        return (levelUpPanel != null && levelUpPanel.activeInHierarchy) ||
               (gameOverPanel != null && gameOverPanel.activeInHierarchy);
    }

    private static Button FindButton(Transform root, string childName)
    {
        Transform child = FindChild(root, childName);
        return child != null ? child.GetComponent<Button>() : null;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        if (root == null)
            return null;

        if (root.name == childName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChild(root.GetChild(i), childName);
            if (found != null)
                return found;
        }

        return null;
    }
}
