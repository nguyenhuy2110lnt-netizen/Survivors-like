using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class HouseDoorController : MonoBehaviour
{
    private static readonly HashSet<HouseDoorController> activeDoors = new HashSet<HouseDoorController>();

    [Header("Door Visual")]
    [SerializeField] private SpriteRenderer doorVisual;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Sprite[] animationFrames = new Sprite[0];
    [SerializeField, Min(0.01f)] private float frameDuration = 0.09f;

    [Header("Interaction")]
    [SerializeField] private BoxCollider2D entranceCollider;
    [SerializeField] private BoxCollider2D doorwayPresenceCollider;
    [SerializeField, Min(0f)] private float interactionRange = 1.5f;
    [SerializeField] private bool startsOpen;
    [SerializeField] private DoorInteractionPrompt promptPrefab;

    private readonly HashSet<Collider2D> doorwayPlayers = new HashSet<Collider2D>();
    private Coroutine animationRoutine;
    private DoorInteractionPrompt interactionPrompt;
    private bool isOpen;
    private bool isPlacementPreview;
    private bool animationTargetOpen;
    private int currentFrameIndex;

    public bool IsPlayerInDoorway
    {
        get
        {
            doorwayPlayers.RemoveWhere(collider => collider == null || !collider.enabled ||
                                                    !collider.gameObject.activeInHierarchy);
            return doorwayPlayers.Count > 0;
        }
    }

    public bool IsPlacementPreview => isPlacementPreview;

    private void Awake()
    {
        CacheReferences();
        isOpen = startsOpen;
        animationTargetOpen = isOpen;
        ApplyStableDoorState();
        ConfigurePrompt(false);
    }

    private void OnEnable()
    {
        activeDoors.Add(this);
        SceneManager.activeSceneChanged += HandleActiveSceneChanged;
    }

    public void Configure(
        SpriteRenderer visual,
        BoxCollider2D solidCollider,
        BoxCollider2D presenceCollider,
        Sprite[] orderedFrames,
        float secondsPerFrame,
        float range,
        DoorInteractionPrompt promptAsset,
        bool preview)
    {
        isPlacementPreview = preview;
        doorVisual = visual;
        entranceCollider = solidCollider;
        doorwayPresenceCollider = presenceCollider;
        animationFrames = orderedFrames != null ? orderedFrames : new Sprite[0];
        frameDuration = Mathf.Max(0.01f, secondsPerFrame);
        interactionRange = Mathf.Max(0f, range);
        promptPrefab = promptAsset;

        if (animationFrames.Length >= 2)
        {
            closedSprite = animationFrames[0];
            openSprite = animationFrames[animationFrames.Length - 1];
        }

        isOpen = startsOpen;
        animationTargetOpen = isOpen;
        ApplyStableDoorState(!preview);
        ConfigurePrompt(preview);
    }

    public static void ProcessPlayerFrame(Player inputPlayer, bool pointerOverUI, int interactRequests)
    {
        if (!pointerOverUI && inputPlayer != null)
        {
            // Re-evaluate for each queued press. This preserves multiple
            // performed events while allowing a press during an animation to
            // reverse the Door from its current frame.
            for (int i = 0; i < interactRequests; i++)
            {
                HouseDoorController nearest = FindNearestDoor(inputPlayer);
                if (nearest == null)
                    break;

                nearest.TryInteract(inputPlayer);
            }
        }

        HouseDoorController promptDoor = !pointerOverUI && inputPlayer != null
            ? FindNearestDoor(inputPlayer)
            : null;

        // The active-door registry avoids allocating a scene-wide search
        // result array every frame while keeping prompt state in sync.
        foreach (HouseDoorController door in activeDoors)
        {
            if (door == null)
                continue;

            if (door.gameObject.scene != SceneManager.GetActiveScene())
            {
                if (door.interactionPrompt != null)
                    door.interactionPrompt.SetPrompt(false, door.isOpen);
                continue;
            }

            if (door.interactionPrompt == null)
                continue;

            bool promptOpenState = door.animationRoutine != null
                ? door.animationTargetOpen
                : door.isOpen;
            door.interactionPrompt.SetPrompt(door == promptDoor, promptOpenState);
        }
    }

    public void SetDoorwayPresence(Collider2D playerCollider, bool present)
    {
        if (isPlacementPreview || playerCollider == null)
            return;

        if (present)
            doorwayPlayers.Add(playerCollider);
        else
            doorwayPlayers.Remove(playerCollider);
    }

    public void PrepareForRemoval()
    {
        StopDoorAnimation();
        if (interactionPrompt != null)
            interactionPrompt.SetPrompt(false, isOpen);
        doorwayPlayers.Clear();
    }

    private void TryInteract(Player inputPlayer)
    {
        if (inputPlayer == null || !CanInteract(inputPlayer, out _))
            return;

        bool targetOpen = animationRoutine != null ? !animationTargetOpen : !isOpen;
        if (targetOpen)
            GameSfxPlayer.PlayDoorOpen();
        else
            GameSfxPlayer.PlayDoorClose();

        StartDoorAnimation(targetOpen);
    }

    private void StartDoorAnimation(bool opening)
    {
        if (animationRoutine != null)
        {
            StopCoroutine(animationRoutine);
            animationRoutine = null;
        }

        animationTargetOpen = opening;
        animationRoutine = StartCoroutine(AnimateDoor(opening));
    }

    private IEnumerator AnimateDoor(bool opening)
    {
        CacheReferences();
        Sprite[] frames = GetOrderedFrames();
        if (doorVisual == null || frames.Length < 2)
        {
            isOpen = opening;
            ApplyStableDoorState();
            animationRoutine = null;
            yield break;
        }

        currentFrameIndex = Mathf.Clamp(currentFrameIndex, 0, frames.Length - 1);
        int passableFrame = Mathf.CeilToInt((frames.Length - 1) * 0.5f);
        int targetFrameIndex = opening ? frames.Length - 1 : 0;
        while (currentFrameIndex != targetFrameIndex)
        {
            int nextFrameIndex = currentFrameIndex + (opening ? 1 : -1);
            if (!opening && nextFrameIndex == 0 && IsPlayerInDoorway)
            {
                // If someone enters as the closing animation reaches its final
                // frame, reverse toward open in this same coroutine. The solid
                // collider never closes on the Player and no second routine is
                // started.
                opening = true;
                animationTargetOpen = true;
                targetFrameIndex = frames.Length - 1;
                continue;
            }

            currentFrameIndex = nextFrameIndex;
            doorVisual.sprite = frames[currentFrameIndex];
            if (opening && currentFrameIndex >= passableFrame && entranceCollider != null)
                entranceCollider.enabled = false;
            else if (!opening && currentFrameIndex == 0 && entranceCollider != null)
                entranceCollider.enabled = true;

            yield return new WaitForSeconds(frameDuration);
        }

        isOpen = opening;
        animationTargetOpen = opening;
        ApplyStableDoorState();
        animationRoutine = null;
    }

    private void ApplyStableDoorState(bool enableColliders = true)
    {
        CacheReferences();
        Sprite[] frames = GetOrderedFrames();
        int stableFrame = isOpen ? frames.Length - 1 : 0;
        currentFrameIndex = frames.Length > 0 ? stableFrame : 0;
        Sprite stateSprite = isOpen
            ? (openSprite != null ? openSprite : (frames.Length > 0 ? frames[stableFrame] : null))
            : (closedSprite != null ? closedSprite : (frames.Length > 0 ? frames[0] : null));
        if (doorVisual != null && stateSprite != null && doorVisual.sprite != stateSprite)
            doorVisual.sprite = stateSprite;
        if (entranceCollider != null)
            entranceCollider.enabled = enableColliders && !isOpen;
        if (doorwayPresenceCollider != null)
            doorwayPresenceCollider.enabled = enableColliders;
    }

    private Sprite[] GetOrderedFrames()
    {
        if (animationFrames != null && animationFrames.Length >= 2 &&
            animationFrames[0] != null && animationFrames[animationFrames.Length - 1] != null)
            return animationFrames;
        if (closedSprite != null && openSprite != null)
            return new[] { closedSprite, openSprite };
        return new Sprite[0];
    }

    private void ConfigurePrompt(bool preview)
    {
        if (interactionPrompt != null)
        {
            Destroy(interactionPrompt.gameObject);
            interactionPrompt = null;
        }

        if (preview || isPlacementPreview || promptPrefab == null)
            return;

        interactionPrompt = Instantiate(promptPrefab, transform, false);
        if (interactionPrompt != null)
            interactionPrompt.SetPrompt(false, isOpen);
    }

    private bool CanInteract(Player candidatePlayer, out float distanceSquared)
    {
        distanceSquared = float.PositiveInfinity;
        if (!isActiveAndEnabled || isPlacementPreview || candidatePlayer == null ||
            BuildingPlacementController.PlacementModeActive ||
            (candidatePlayer.InputHandler != null && candidatePlayer.InputHandler.IsMovementSuppressed))
            return false;

        bool requestedActionWouldClose = animationRoutine != null ? animationTargetOpen : isOpen;
        if (requestedActionWouldClose && IsPlayerInDoorway)
            return false;

        Vector2 playerPosition = candidatePlayer.transform.position;
        Vector2 targetPoint = GetNearestInteractionPoint(playerPosition);
        distanceSquared = (playerPosition - targetPoint).sqrMagnitude;
        return distanceSquared <= interactionRange * interactionRange;
    }

    private static HouseDoorController FindNearestDoor(Player candidatePlayer)
    {
        if (candidatePlayer == null)
            return null;

        HouseDoorController nearestDoor = null;
        float nearestDistanceSquared = float.PositiveInfinity;
        foreach (HouseDoorController door in activeDoors)
        {
            if (door == null || door.gameObject.scene != SceneManager.GetActiveScene() ||
                !door.CanInteract(candidatePlayer, out float distanceSquared))
                continue;

            if (distanceSquared < nearestDistanceSquared)
            {
                nearestDistanceSquared = distanceSquared;
                nearestDoor = door;
            }
        }

        return nearestDoor;
    }

    private Vector2 GetNearestInteractionPoint(Vector2 playerPosition)
    {
        BoxCollider2D targetCollider = doorwayPresenceCollider != null
            ? doorwayPresenceCollider
            : entranceCollider;
        if (targetCollider == null)
            return transform.position;

        // Compute the closest point from the collider's local box so range
        // stays valid even while its collider is disabled during animation.
        Transform colliderTransform = targetCollider.transform;
        Vector2 localPlayer = colliderTransform.InverseTransformPoint(playerPosition);
        Vector2 center = targetCollider.offset;
        Vector2 halfSize = targetCollider.size * 0.5f;
        Vector2 localClosest = new Vector2(
            Mathf.Clamp(localPlayer.x, center.x - halfSize.x, center.x + halfSize.x),
            Mathf.Clamp(localPlayer.y, center.y - halfSize.y, center.y + halfSize.y));
        return colliderTransform.TransformPoint(localClosest);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isPlacementPreview && other.GetComponentInParent<Player>() != null)
            doorwayPlayers.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!isPlacementPreview)
            doorwayPlayers.Remove(other);
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        activeDoors.Remove(this);
        PrepareForRemoval();
    }

    private void HandleActiveSceneChanged(Scene previousScene, Scene activeScene)
    {
        if (gameObject.scene == activeScene)
            return;

        doorwayPlayers.Clear();
        interactionPrompt?.SetPrompt(false, isOpen);
    }

    private void StopDoorAnimation()
    {
        if (animationRoutine == null)
            return;

        StopCoroutine(animationRoutine);
        animationRoutine = null;
        animationTargetOpen = isOpen;
    }

    private void CacheReferences()
    {
        if (doorVisual == null)
            doorVisual = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>(true);
        if (entranceCollider == null)
        {
            BoxCollider2D[] colliders = GetComponentsInChildren<BoxCollider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && !colliders[i].isTrigger)
                {
                    entranceCollider = colliders[i];
                    break;
                }
            }
        }
        if (doorwayPresenceCollider == null)
        {
            BoxCollider2D[] colliders = GetComponentsInChildren<BoxCollider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && colliders[i].isTrigger)
                {
                    doorwayPresenceCollider = colliders[i];
                    break;
                }
            }
        }
    }
}
