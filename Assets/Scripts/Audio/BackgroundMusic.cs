using UnityEngine;

public sealed class BackgroundMusic : MonoBehaviour
{
    private const string ResourcePath = "BackgroundMusic";

    private static BackgroundMusic instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreatePersistentMusicPlayer()
    {
        if (instance != null)
            return;

        GameObject prefab = Resources.Load<GameObject>(ResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"Background music prefab was not found at Resources/{ResourcePath}.");
            return;
        }

        Instantiate(prefab);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        AudioSource audioSource = GetComponent<AudioSource>();
        if (audioSource == null || audioSource.clip == null)
        {
            Debug.LogError("Background music player needs an AudioSource with a music clip.", this);
            enabled = false;
            return;
        }

        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.playOnAwake = false;

        if (!audioSource.isPlaying)
            audioSource.Play();
    }
}
