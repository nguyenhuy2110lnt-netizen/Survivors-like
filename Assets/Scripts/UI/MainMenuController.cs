using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private AudioClip buttonClickSound;

    private bool actionPending;

    private void Awake()
    {
        if (playButton != null)
            playButton.onClick.AddListener(PlayGame);
        else
            Debug.LogError("MainMenuController is missing its PlayButton reference.", this);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
        else
            Debug.LogError("MainMenuController is missing its QuitButton reference.", this);
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(PlayGame);

        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitGame);
    }

    private void PlayGame()
    {
        if (actionPending)
            return;

        actionPending = true;
        float soundDuration = PlayButtonClickSound();
        if (soundDuration <= 0f)
        {
            SceneManager.LoadScene(FarmSceneName);
            return;
        }

        StartCoroutine(LoadFarmAfterClick(soundDuration));
    }

    private void QuitGame()
    {
        if (actionPending)
            return;

        actionPending = true;
        float soundDuration = PlayButtonClickSound();
        if (soundDuration <= 0f)
        {
            QuitApplication();
            return;
        }

        StartCoroutine(QuitAfterClick(soundDuration));
    }

    private float PlayButtonClickSound()
    {
        if (buttonClickSound == null)
            return 0f;

        GameObject soundObject = new GameObject("Menu Button Click Sound");
        DontDestroyOnLoad(soundObject);

        AudioSource source = soundObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0.65f;
        source.PlayOneShot(buttonClickSound);

        float duration = buttonClickSound.length;
        Destroy(soundObject, duration);
        return duration;
    }

    private IEnumerator LoadFarmAfterClick(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        SceneManager.LoadScene(FarmSceneName);
    }

    private IEnumerator QuitAfterClick(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        QuitApplication();
    }

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
