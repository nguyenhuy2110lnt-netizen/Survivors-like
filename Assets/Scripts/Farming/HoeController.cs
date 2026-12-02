using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class HoeController : MonoBehaviour
{
    private const string FarmSceneName = "Famer";

    [SerializeField] private ToolHotbarManager hotbar;
    [SerializeField] private ToolData hoeTool;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private FarmSoilManager soilManager;
    [SerializeField, Min(0f)] private float maximumHoeRange = 1.5f;

    private Player player;
    private bool hasPendingCell;
    private bool impactApplied;
    private Vector3Int pendingCell;

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    private void Update()
    {
        bool hoeSelected = SceneManager.GetActiveScene().name == FarmSceneName &&
                           hotbar != null && !hotbar.IsDragging && !hotbar.InteractionLocked && hoeTool != null &&
                           hotbar.SelectedTool == hoeTool && soilManager != null && gameplayCamera != null;

        if (soilManager == null)
            return;

        soilManager.SetGridPreviewVisible(hoeSelected);
        if (!hoeSelected)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            soilManager.ClearHoverPreview();
            return;
        }

        if (!TryGetMouseWorldPosition(mouse.position.ReadValue(), out Vector3 worldPosition))
        {
            soilManager.ClearHoverPreview();
            return;
        }

        Vector3Int cellPosition = soilManager.WorldToCell(worldPosition);
        bool cellIsInRange = IsWithinHoeRange(cellPosition);
        bool actionIsAvailable = !hasPendingCell && player != null && player.StateMachine != null &&
                                 player.StateMachine.CurrentState != player.HoeState &&
                                 player.StateMachine.CurrentState != player.AxeState &&
                                 player.StateMachine.CurrentState != player.WaterState;
        bool cellCanBeHoed = actionIsAvailable && cellIsInRange && soilManager.CanTill(cellPosition);
        if (cellCanBeHoed)
            soilManager.ShowHoverPreview(cellPosition);
        else
            soilManager.ClearHoverPreview();

        if (mouse.leftButton.wasPressedThisFrame && cellCanBeHoed)
            BeginHoeAction(cellPosition);
    }

    /// <summary>Called by the strike Animation Event on each directional Hoe clip.</summary>
    public void OnHoeAnimationImpact()
    {
        if (!hasPendingCell || impactApplied || player == null || player.StateMachine == null ||
            player.StateMachine.CurrentState != player.HoeState)
            return;

        impactApplied = true;
        if (soilManager != null && soilManager.Till(pendingCell))
            GameSfxPlayer.PlayHoeImpact();
    }

    public void OnHoeAnimationComplete()
    {
        hasPendingCell = false;
        impactApplied = false;
        hotbar?.SetInteractionLocked(false);
    }

    private void OnDisable()
    {
        soilManager?.SetGridPreviewVisible(false);
        OnHoeAnimationComplete();
    }

    private void BeginHoeAction(Vector3Int cellPosition)
    {
        if (hasPendingCell || player == null || hotbar == null || player.StateMachine == null)
            return;
        if (!FarmSkillAccess.RequireLearned(FarmSkillIds.Hoe))
            return;

        pendingCell = cellPosition;
        hasPendingCell = true;
        impactApplied = false;
        hotbar.SetInteractionLocked(true);

        if (!player.TryStartHoe(GetHoeDirection(cellPosition)))
            OnHoeAnimationComplete();
    }

    private HoeDirection GetHoeDirection(Vector3Int cellPosition)
    {
        Vector2 offset = soilManager.GetCellCenterWorld(cellPosition) - transform.position;
        if (Mathf.Abs(offset.x) > Mathf.Abs(offset.y))
            return offset.x < 0f ? HoeDirection.Left : HoeDirection.Right;

        if (Mathf.Abs(offset.y) > 0.001f)
            return offset.y < 0f ? HoeDirection.Down : HoeDirection.Up;

        Vector2 facing = player != null && player.InputHandler != null
            ? player.InputHandler.FacingDirection
            : Vector2.down;
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
            return facing.x < 0f ? HoeDirection.Left : HoeDirection.Right;
        return facing.y < 0f ? HoeDirection.Down : HoeDirection.Up;
    }

    private bool IsWithinHoeRange(Vector3Int cellPosition)
    {
        Vector2 playerPosition = transform.position;
        Vector2 targetPosition = soilManager.GetCellCenterWorld(cellPosition);
        return Vector2.Distance(playerPosition, targetPosition) <= maximumHoeRange;
    }

    private bool TryGetMouseWorldPosition(Vector2 screenPosition, out Vector3 worldPosition)
    {
        Ray ray = gameplayCamera.ScreenPointToRay(screenPosition);
        float groundPlaneZ = soilManager.GroundObjects != null
            ? soilManager.GroundObjects.transform.position.z
            : soilManager.transform.position.z;
        Plane groundPlane = new Plane(Vector3.forward, new Vector3(0f, 0f, groundPlaneZ));

        if (groundPlane.Raycast(ray, out float distance))
        {
            worldPosition = ray.GetPoint(distance);
            return true;
        }

        worldPosition = default;
        return false;
    }
}
