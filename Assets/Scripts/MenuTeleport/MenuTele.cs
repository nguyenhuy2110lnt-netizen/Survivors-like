using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

public class MenuTele : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private GameObject teleportUI; // Kéo GameObject 'Teleport' vào đây

    [Header("Scene Config")]
    [SerializeField] private string sceneToLoad = "GamePlay"; // Tên scene muốn chuyển đến
    private bool transitionRequested;

    private void Start()
    {
        // Ẩn UI chọn khi mới bắt đầu game
        SetUIActive(false);
    }

    // Khi Player bước vào cổng
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (SceneManager.GetActiveScene().name == "Famer" && collision.CompareTag("Player"))
        {
            SetUIActive(true);
        }
    }

    // Khi Player đi ra khỏi cổng
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (SceneManager.GetActiveScene().name == "Famer" && collision.CompareTag("Player"))
        {
            SetUIActive(false);
        }
    }

    // Hàm gán cho nút Start
    public void OnClickStart()
    {
        if (transitionRequested || SceneTransitionFlow.IsTransitionInProgress)
            return;

        transitionRequested = true;
        GameSfxPlayer.PlayTeleportStart();
        SetUIActive(false);
        SceneTransitionFlow.EnterGameplay(sceneToLoad, OnGameplayTransitionCompleted);
    }

    // Hàm gán cho nút Exit
    public void OnClickExit()
    {
        if (!transitionRequested)
        {
            GameSfxPlayer.PlayTeleportExit();
            SetUIActive(false);
        }
    }

    private void OnGameplayTransitionCompleted(bool succeeded)
    {
        transitionRequested = false;
        if (!succeeded && SceneManager.GetActiveScene().name == "Famer")
            SetUIActive(true);
    }

    /// <summary>
    /// Uses this Farm portal's existing trigger bounds to place the persistent
    /// Player immediately below it without adding a duplicate spawn object.
    /// </summary>
    public bool TryGetFarmReturnSpawnPosition(Player player, out Vector3 position, out Quaternion rotation)
    {
        position = default;
        rotation = player != null ? player.transform.rotation : Quaternion.identity;
        if (player == null || SceneManager.GetSceneByName("Famer") != gameObject.scene)
            return false;

        BoxCollider2D portalCollider = GetComponent<BoxCollider2D>();
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        if (portalCollider == null || playerCollider == null)
            return false;

        // The portal collider is disabled while GamePlay is active, so derive
        // its world-space bounds from its Transform and BoxCollider data.
        Vector3 center = portalCollider.transform.TransformPoint(portalCollider.offset);
        Vector2 halfSize = portalCollider.size * 0.5f;
        Vector3 horizontal = portalCollider.transform.TransformVector(new Vector3(halfSize.x, 0f, 0f));
        Vector3 vertical = portalCollider.transform.TransformVector(new Vector3(0f, halfSize.y, 0f));
        float bottom = Mathf.Min(
            center.y - horizontal.y - vertical.y,
            center.y - horizontal.y + vertical.y,
            center.y + horizontal.y - vertical.y,
            center.y + horizontal.y + vertical.y);

        Bounds playerBounds = playerCollider.bounds;
        Vector3 playerColliderOffset = playerBounds.center - player.transform.position;
        position = player.transform.position;
        position.x = center.x - playerColliderOffset.x;
        position.y = bottom - playerBounds.extents.y - 0.05f - playerColliderOffset.y;
        return true;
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


/// <summary>
/// Loads GamePlay additively so the live Farm scene remains the source of truth
/// for crops, soil, buildings, world drops, and its eight-slot hotbar.
/// </summary>
public static class SceneTransitionFlow
{
    private const string FarmSceneName = "Famer";
    private const string GameplaySceneName = "GamePlay";

    private enum TransitionPhase
    {
        Idle,
        EnteringGameplay,
        ReturningToFarm
    }

    private static readonly Dictionary<GameObject, bool> farmCanvasChildStates =
        new Dictionary<GameObject, bool>();
    private static readonly Dictionary<Renderer, bool> farmRendererStates =
        new Dictionary<Renderer, bool>();
    private static readonly Dictionary<Collider2D, bool> farmColliderStates =
        new Dictionary<Collider2D, bool>();
    private static readonly Dictionary<Canvas, bool> farmWorldCanvasStates =
        new Dictionary<Canvas, bool>();
    private static readonly Dictionary<Light2D, bool> farmLightStates =
        new Dictionary<Light2D, bool>();
    private static bool farmWorldStateCaptured;
    private static TransitionPhase transitionPhase;
    private static bool farmReturnQueued;
    private static Action<bool> queuedFarmReturnCompleted;

    public static bool IsTransitionInProgress => transitionPhase != TransitionPhase.Idle;

    public static void EnterGameplay(string sceneName, Action<bool> completed)
    {
        if (transitionPhase != TransitionPhase.Idle)
        {
            completed?.Invoke(false);
            return;
        }

        if (SceneManager.GetActiveScene().name != FarmSceneName || string.IsNullOrWhiteSpace(sceneName))
        {
            completed?.Invoke(false);
            return;
        }

        transitionPhase = TransitionPhase.EnteringGameplay;
        SaveAndHideFarmUi();
        SetSceneCamerasEnabled(SceneManager.GetSceneByName(FarmSceneName), false);

        Scene gameplay = SceneManager.GetSceneByName(sceneName);
        if (gameplay.isLoaded)
        {
            ActivateGameplayScene(gameplay, completed);
            return;
        }

        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (load == null)
        {
            FailGameplayEntry(completed);
            return;
        }

        load.completed += _ =>
        {
            Scene loadedGameplay = SceneManager.GetSceneByName(sceneName);
            if (!loadedGameplay.isLoaded)
            {
                FailGameplayEntry(completed);
                return;
            }

            if (farmReturnQueued)
            {
                // The load cannot be canceled, but a queued Return must win:
                // never activate or initialize this GamePlay scene.
                transitionPhase = TransitionPhase.ReturningToFarm;
                completed?.Invoke(true);
                BeginQueuedFarmReturn();
                return;
            }

            ActivateGameplayScene(loadedGameplay, completed);
        };
    }

    public static void ReturnToFarm(Action<bool> completed)
    {
        if (transitionPhase == TransitionPhase.ReturningToFarm)
            return;

        Time.timeScale = 1f;

        if (transitionPhase == TransitionPhase.EnteringGameplay)
        {
            // The Game Over button can be clicked while the additive load's
            // completion callback is still pending. Keep the first request so
            // that it wins over activating GamePlay when that callback runs.
            if (!farmReturnQueued)
            {
                farmReturnQueued = true;
                queuedFarmReturnCompleted = completed;
            }
            return;
        }

        transitionPhase = TransitionPhase.ReturningToFarm;
        BeginFarmReturn(completed);
    }

    private static void BeginFarmReturn(Action<bool> completed)
    {
        Scene farm = SceneManager.GetSceneByName(FarmSceneName);
        if (farm.isLoaded)
        {
            ActivateFarmScene(farm, completed);
            return;
        }

        AsyncOperation load = SceneManager.LoadSceneAsync(FarmSceneName, LoadSceneMode.Additive);
        if (load == null)
        {
            transitionPhase = TransitionPhase.Idle;
            completed?.Invoke(false);
            return;
        }

        load.completed += _ =>
        {
            Scene loadedFarm = SceneManager.GetSceneByName(FarmSceneName);
            if (!loadedFarm.isLoaded)
            {
                transitionPhase = TransitionPhase.Idle;
                completed?.Invoke(false);
                return;
            }

            ActivateFarmScene(loadedFarm, completed);
        };
    }

    private static void ActivateGameplayScene(Scene gameplay, Action<bool> completed)
    {
        if (farmReturnQueued)
        {
            transitionPhase = TransitionPhase.ReturningToFarm;
            completed?.Invoke(true);
            BeginQueuedFarmReturn();
            return;
        }

        if (!gameplay.IsValid() || !gameplay.isLoaded || !SceneManager.SetActiveScene(gameplay))
        {
            SetFarmWorldVisible(true);
            RestoreFarmUi();
            SetSceneCamerasEnabled(SceneManager.GetSceneByName(FarmSceneName), true);
            SetEventSystemsForActiveScene(SceneManager.GetSceneByName(FarmSceneName));
            transitionPhase = TransitionPhase.Idle;
            completed?.Invoke(false);
            BeginQueuedFarmReturn();
            return;
        }

        SetSceneCamerasEnabled(SceneManager.GetSceneByName(FarmSceneName), false);
        SetSceneCamerasEnabled(gameplay, true);
        SetEventSystemsForActiveScene(gameplay);
        ResetPlayerForNewRun(gameplay);
        SetFarmWorldVisible(false);
        HideFarmUiExceptGameplayHotbar();
        transitionPhase = TransitionPhase.Idle;
        completed?.Invoke(true);
        BeginQueuedFarmReturn();
    }

    private static void FailGameplayEntry(Action<bool> completed)
    {
        SetFarmWorldVisible(true);
        RestoreFarmUi();
        Scene farm = SceneManager.GetSceneByName(FarmSceneName);
        SetSceneCamerasEnabled(farm, true);
        SetEventSystemsForActiveScene(farm);
        transitionPhase = TransitionPhase.Idle;
        completed?.Invoke(false);
        BeginQueuedFarmReturn();
    }

    private static void ResetPlayerForNewRun(Scene gameplay)
    {
        Player player = Player.Instance;
        if (player == null)
        {
            Debug.LogError("Cannot reset the new GamePlay run because the persistent Player is missing.");
        }
        else
        {
            player.GetComponent<PlayerExperience>()?.ResetForNewRun();
            player.GetComponent<PlayerUpgradeStats>()?.ResetForNewRun();
            player.GetComponent<PlayerHealth>()?.ResetForNewRun();
        }

        if (!gameplay.IsValid() || !gameplay.isLoaded)
            return;

        GameObject[] roots = gameplay.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            LevelUpManager[] managers = roots[i].GetComponentsInChildren<LevelUpManager>(true);
            for (int j = 0; j < managers.Length; j++)
                managers[j].ResetForNewRun();
        }
    }

    private static void ActivateFarmScene(Scene farm, Action<bool> completed)
    {
        if (!farm.IsValid() || !farm.isLoaded || !SceneManager.SetActiveScene(farm))
        {
            transitionPhase = TransitionPhase.Idle;
            completed?.Invoke(false);
            return;
        }

        Scene gameplay = SceneManager.GetSceneByName(GameplaySceneName);
        if (gameplay.isLoaded)
            SetSceneCamerasEnabled(gameplay, false);
        SetSceneCamerasEnabled(farm, true);
        SetEventSystemsForActiveScene(farm);
        PlacePlayerAtFarmSpawn(farm);
        SetFarmWorldVisible(true);
        Physics2D.SyncTransforms();
        RestoreFarmUi();
        Time.timeScale = 1f;

        if (gameplay.isLoaded)
        {
            AsyncOperation unload = SceneManager.UnloadSceneAsync(gameplay);
            if (unload != null)
            {
                unload.completed += _ => CompleteFarmReturn(completed);
                return;
            }
        }

        CompleteFarmReturn(completed);
    }

    private static void CompleteFarmReturn(Action<bool> completed)
    {
        ToolHotbarManager.SetAllInteractionLocked(false);
        transitionPhase = TransitionPhase.Idle;
        FarmTreeSpawnManager.EnsureTreesAfterFarmReturn();
        completed?.Invoke(true);
    }

    private static void BeginQueuedFarmReturn()
    {
        if (!farmReturnQueued)
            return;

        Action<bool> completed = queuedFarmReturnCompleted;
        farmReturnQueued = false;
        queuedFarmReturnCompleted = null;
        if (transitionPhase == TransitionPhase.Idle)
            transitionPhase = TransitionPhase.ReturningToFarm;

        if (transitionPhase == TransitionPhase.ReturningToFarm)
            BeginFarmReturn(completed);
    }

    private static void SaveAndHideFarmUi()
    {
        Scene farm = SceneManager.GetSceneByName(FarmSceneName);
        GameObject canvasObject = FindRootObject(farm, "FamerCanvas");
        if (canvasObject != null)
        {
            farmCanvasChildStates.Clear();
            Transform canvasTransform = canvasObject.transform;
            for (int i = 0; i < canvasTransform.childCount; i++)
            {
                GameObject child = canvasTransform.GetChild(i).gameObject;
                farmCanvasChildStates[child] = child.activeSelf;
            }
        }

        SetFarmWorldVisible(false);
        HideFarmUiExceptGameplayHotbar();
    }

    /// <summary>
    /// Keeps the live Farm scene loaded as the source of truth, while removing
    /// its world rendering and colliders from the active Gameplay scene.
    /// GameObjects stay active so their runtime state and ongoing animations
    /// are not reset by OnDisable handlers.
    /// </summary>
    private static void SetFarmWorldVisible(bool isVisible)
    {
        Scene farm = SceneManager.GetSceneByName(FarmSceneName);
        if (!farm.IsValid() || !farm.isLoaded)
            return;

        if (isVisible)
        {
            if (!farmWorldStateCaptured)
                return;

            foreach (KeyValuePair<Renderer, bool> state in farmRendererStates)
            {
                if (state.Key != null)
                    state.Key.enabled = state.Value;
            }
            foreach (KeyValuePair<Collider2D, bool> state in farmColliderStates)
            {
                if (state.Key != null)
                    state.Key.enabled = state.Value;
            }
            foreach (KeyValuePair<Canvas, bool> state in farmWorldCanvasStates)
            {
                if (state.Key != null)
                    state.Key.enabled = state.Value;
            }
            foreach (KeyValuePair<Light2D, bool> state in farmLightStates)
            {
                if (state.Key != null)
                    state.Key.enabled = state.Value;
            }

            ClearFarmWorldComponentStates();
            return;
        }

        if (farmWorldStateCaptured)
            return;

        farmWorldStateCaptured = true;
        GameObject[] roots = farm.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null || root.name == "FamerCanvas" ||
                root.GetComponentInChildren<Player>(true) != null)
                continue;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Length; j++)
            {
                Renderer renderer = renderers[j];
                if (renderer == null)
                    continue;
                farmRendererStates[renderer] = renderer.enabled;
                renderer.enabled = false;
            }

            Collider2D[] colliders = root.GetComponentsInChildren<Collider2D>(true);
            for (int j = 0; j < colliders.Length; j++)
            {
                Collider2D collider = colliders[j];
                if (collider == null)
                    continue;
                farmColliderStates[collider] = collider.enabled;
                collider.enabled = false;
            }

            Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
            for (int j = 0; j < canvases.Length; j++)
            {
                Canvas canvas = canvases[j];
                if (canvas == null)
                    continue;
                farmWorldCanvasStates[canvas] = canvas.enabled;
                canvas.enabled = false;
            }

            Light2D[] lights = root.GetComponentsInChildren<Light2D>(true);
            for (int j = 0; j < lights.Length; j++)
            {
                Light2D light = lights[j];
                if (light == null)
                    continue;
                farmLightStates[light] = light.enabled;
                light.enabled = false;
            }
        }
    }

    private static void ClearFarmWorldComponentStates()
    {
        farmRendererStates.Clear();
        farmColliderStates.Clear();
        farmWorldCanvasStates.Clear();
        farmLightStates.Clear();
        farmWorldStateCaptured = false;
    }

    private static void HideFarmUiExceptGameplayHotbar()
    {
        Scene farm = SceneManager.GetSceneByName(FarmSceneName);
        GameObject canvasObject = FindRootObject(farm, "FamerCanvas");
        if (canvasObject == null)
            return;

        Transform canvasTransform = canvasObject.transform;
        for (int i = 0; i < canvasTransform.childCount; i++)
        {
            Transform child = canvasTransform.GetChild(i);
            child.gameObject.SetActive(child.name == "ToolGamePlay");
        }
    }

    private static void RestoreFarmUi()
    {
        Scene farm = SceneManager.GetSceneByName(FarmSceneName);
        GameObject canvasObject = FindRootObject(farm, "FamerCanvas");
        if (canvasObject == null)
            return;

        Transform canvasTransform = canvasObject.transform;
        for (int i = 0; i < canvasTransform.childCount; i++)
        {
            GameObject child = canvasTransform.GetChild(i).gameObject;
            if (farmCanvasChildStates.TryGetValue(child, out bool wasActive))
                child.SetActive(wasActive);
            else if (child.name == "ToolGamePlay")
                child.SetActive(true);
        }

        farmCanvasChildStates.Clear();
    }

    private static void SetSceneCamerasEnabled(Scene scene, bool isEnabled)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Camera[] cameras = roots[i].GetComponentsInChildren<Camera>(true);
            for (int j = 0; j < cameras.Length; j++)
                cameras[j].enabled = isEnabled;

            CinemachineBrain[] brains = roots[i].GetComponentsInChildren<CinemachineBrain>(true);
            for (int j = 0; j < brains.Length; j++)
                brains[j].enabled = isEnabled;

            CinemachineCamera[] virtualCameras = roots[i].GetComponentsInChildren<CinemachineCamera>(true);
            for (int j = 0; j < virtualCameras.Length; j++)
                virtualCameras[j].enabled = isEnabled;
        }
    }

    private static void SetEventSystemsForActiveScene(Scene activeScene)
    {
        for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
        {
            Scene scene = SceneManager.GetSceneAt(sceneIndex);
            if (!scene.isLoaded)
                continue;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                EventSystem[] systems = roots[i].GetComponentsInChildren<EventSystem>(true);
                for (int j = 0; j < systems.Length; j++)
                    systems[j].enabled = scene == activeScene;
            }
        }
    }

    private static void PlacePlayerAtFarmSpawn(Scene farm)
    {
        Player player = Player.Instance;
        if (player == null)
        {
            GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
            if (taggedPlayer != null)
                player = taggedPlayer.GetComponent<Player>();
        }

        if (player == null)
        {
            Debug.LogError("Cannot return to the Famer scene because the persistent Player is missing.");
            return;
        }

        GameObject[] roots = farm.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            MenuTele[] portals = roots[i].GetComponentsInChildren<MenuTele>(true);
            for (int j = 0; j < portals.Length; j++)
            {
                MenuTele portal = portals[j];
                if (portal == null || portal.gameObject.scene != farm ||
                    !portal.TryGetFarmReturnSpawnPosition(player, out Vector3 spawnPosition, out Quaternion spawnRotation))
                    continue;

                player.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
                if (player.RB != null)
                {
                    player.RB.position = spawnPosition;
                    player.RB.rotation = spawnRotation.eulerAngles.z;
                    player.SetVelocity(Vector2.zero);
                }

                Physics2D.SyncTransforms();
                return;
            }
        }

        Debug.LogError("Cannot return the persistent Player to Farm: no valid MenuTele portal with a BoxCollider2D was found.");
    }

    private static GameObject FindRootObject(Scene scene, string objectName)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return null;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
                return roots[i];
        }

        return null;
    }
}
