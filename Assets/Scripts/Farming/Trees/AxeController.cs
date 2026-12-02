using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class AxeController : MonoBehaviour, IPlayerDeathHandler
{
    private const string FarmSceneName = "Famer";

    [SerializeField] private ToolHotbarManager hotbar;
    [SerializeField] private ToolData axeTool;
    [SerializeField, Min(0.2f)] private float maximumChopRange = 1.4f;
    [SerializeField, Min(0.01f)] private float swingRadius = 0.18f;
    [SerializeField, Min(0f)] private float rayOriginOffset = 0.28f;
    [SerializeField] private LayerMask obstructionLayers = -1;

    private Player player;
    private bool hasPendingSwing;
    private bool impactAttempted;
    private AxeDirection pendingDirection;

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != FarmSceneName || hotbar == null || axeTool == null ||
            hotbar.Role != ToolHotbarManager.HotbarRole.Farm || hotbar.IsDragging || hotbar.InteractionLocked ||
            hotbar.SelectedTool != axeTool || hasPendingSwing || Time.timeScale <= 0f)
            return;

        if (player == null)
            player = Player.Instance;
        if (player == null || player != Player.Instance || player.Health == null || player.Health.IsDead ||
            player.StateMachine == null || player.StateMachine.CurrentState == player.HoeState ||
            player.StateMachine.CurrentState == player.AxeState ||
            player.StateMachine.CurrentState == player.WaterState)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || PointerIsOverUI())
            return;

        BeginSwing(GetFacingDirection());
    }

    /// <summary>Called once by the impact Animation Event on each Axe direction clip.</summary>
    public void OnAxeAnimationImpact()
    {
        if (!hasPendingSwing || impactAttempted || player == null || player.Health == null || player.Health.IsDead ||
            player.StateMachine == null || player.StateMachine.CurrentState != player.AxeState)
            return;
        if (!FarmSkillAccess.RequireLearned(FarmSkillIds.Axe))
        {
            OnAxeAnimationComplete();
            return;
        }

        impactAttempted = true;
        FarmTreeInstance target = FindTreeInFacingDirection(pendingDirection);
        if (target != null && target.TryApplyAxeHit())
            GameSfxPlayer.PlayTreeChop();
    }

    public void OnAxeAnimationComplete()
    {
        hasPendingSwing = false;
        impactAttempted = false;
        if (hotbar != null && (player == null || player.Health == null || !player.Health.IsDead))
            hotbar.SetInteractionLocked(false);
    }

    public void StopForPlayerDeath()
    {
        hasPendingSwing = false;
        impactAttempted = false;
        if (hotbar != null)
            hotbar.SetInteractionLocked(true);
    }

    private void OnDisable()
    {
        hasPendingSwing = false;
        impactAttempted = false;
    }

    private void BeginSwing(AxeDirection direction)
    {
        if (hasPendingSwing || player == null || hotbar == null || player.Health == null || player.Health.IsDead)
            return;
        if (!FarmSkillAccess.RequireLearned(FarmSkillIds.Axe))
            return;

        hasPendingSwing = true;
        impactAttempted = false;
        pendingDirection = direction;
        hotbar.SetInteractionLocked(true);
        if (!player.TryStartAxe(direction))
            OnAxeAnimationComplete();
    }

    private FarmTreeInstance FindTreeInFacingDirection(AxeDirection direction)
    {
        Vector2 facing = DirectionToVector(direction);
        Vector2 playerPosition = player.transform.position;
        float originOffset = Mathf.Clamp(rayOriginOffset, 0f, maximumChopRange * 0.75f);
        Vector2 origin = playerPosition + facing * originOffset;
        float castDistance = Mathf.Max(0.05f, maximumChopRange - originOffset);
        RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, swingRadius, facing, castDistance,
            obstructionLayers);

        float nearestTreeDistance = float.PositiveInfinity;
        float nearestBlockerDistance = float.PositiveInfinity;
        FarmTreeInstance nearestTree = null;
        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit2D hit = hits[i];
            Collider2D collider = hit.collider;
            if (collider == null || collider.attachedRigidbody == player.RB ||
                collider.GetComponentInParent<Player>() == player || collider.isTrigger)
                continue;

            FarmTreeInstance tree = collider.GetComponentInParent<FarmTreeInstance>();
            if (tree != null && tree.IsTrunkCollider(collider))
            {
                if (hit.distance < nearestTreeDistance)
                {
                    nearestTreeDistance = hit.distance;
                    nearestTree = tree;
                }
            }
            else if (tree == null && hit.distance < nearestBlockerDistance)
            {
                nearestBlockerDistance = hit.distance;
            }
        }

        return nearestTree != null && nearestTreeDistance <= nearestBlockerDistance
            ? nearestTree
            : null;
    }

    private AxeDirection GetFacingDirection()
    {
        Vector2 facing = player != null && player.InputHandler != null
            ? player.InputHandler.FacingDirection
            : Vector2.down;
        if (facing.sqrMagnitude < 0.01f)
            facing = Vector2.down;

        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
            return facing.x < 0f ? AxeDirection.Left : AxeDirection.Right;
        return facing.y < 0f ? AxeDirection.Down : AxeDirection.Up;
    }

    private static Vector2 DirectionToVector(AxeDirection direction)
    {
        return direction switch
        {
            AxeDirection.Down => Vector2.down,
            AxeDirection.Up => Vector2.up,
            AxeDirection.Left => Vector2.left,
            _ => Vector2.right
        };
    }

    private static bool PointerIsOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
