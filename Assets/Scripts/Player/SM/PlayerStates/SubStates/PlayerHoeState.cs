using UnityEngine;
using UnityEngine.SceneManagement;

public enum HoeDirection
{
    Down = 0,
    Up = 1,
    Left = 2,
    Right = 3
}

public sealed class PlayerHoeState : PlayerState
{
    private const float MissingAnimatorStateTimeout = 1.75f;
    private static readonly string[] AnimatorStateNames =
    {
        "Hoe Down",
        "Hoe Up",
        "Hoe Left",
        "Hoe Right"
    };

    private HoeDirection direction;
    private bool hasEnteredHoeState;

    public PlayerHoeState(Player player, PlayerStateMachine stateMachine, PlayerData playerData)
        : base(player, stateMachine, playerData)
    {
    }

    public void SetDirection(HoeDirection newDirection)
    {
        direction = newDirection;
    }

    public override void Enter()
    {
        base.Enter();
        hasEnteredHoeState = false;
        player.SetVelocity(Vector2.zero);

        if (player.Anim != null)
        {
            player.Anim.SetInteger("Hoe Direction", (int)direction);
            player.Anim.ResetTrigger("Hoe");
            player.Anim.SetTrigger("Hoe");
        }
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (player.Anim == null)
        {
            ReturnToGroundState();
            return;
        }

        AnimatorStateInfo animatorState = player.Anim.GetCurrentAnimatorStateInfo(0);
        bool isHoeState = animatorState.IsName(AnimatorStateNames[(int)direction]);
        if (isHoeState)
        {
            hasEnteredHoeState = true;
            return;
        }

        if ((hasEnteredHoeState && !player.Anim.IsInTransition(0)) ||
            (!hasEnteredHoeState && Time.time - startTime >= MissingAnimatorStateTimeout))
        {
            ReturnToGroundState();
        }
    }

    public override void PhysicsUpdate()
    {
        player.SetVelocity(Vector2.zero);
    }

    public override void Exit()
    {
        base.Exit();
        player.HoeController?.OnHoeAnimationComplete();
    }

    private void ReturnToGroundState()
    {
        bool hasMovementInput = player.InputHandler != null &&
                                player.InputHandler.RawMovementInput.sqrMagnitude > 0.01f;
        stateMachine.ChangeState(hasMovementInput ? (PlayerState)player.MoveState : player.IdleState);
    }
}

public sealed class PlayerWaterState : PlayerState
{
    private const float MissingAnimatorStateTimeout = 1.75f;
    private static readonly string[] AnimatorStateNames =
    {
        "PlayerToolWaterDown",
        "PlayerToolWaterTop",
        "PlayerToolWaterLeft",
        "PlayerToolWaterRight"
    };

    private CropInstance targetCrop;
    private ToolHotbarManager wateringHotbar;
    private HoeDirection direction;
    private bool hasEnteredWaterState;
    private bool waterOnExit;

    public PlayerWaterState(Player player, PlayerStateMachine stateMachine, PlayerData playerData)
        : base(player, stateMachine, playerData)
    {
    }

    public void Prepare(CropInstance crop, ToolHotbarManager hotbar, HoeDirection facingDirection)
    {
        targetCrop = crop;
        wateringHotbar = hotbar;
        direction = facingDirection;
    }

    public override void Enter()
    {
        base.Enter();
        hasEnteredWaterState = false;
        waterOnExit = false;
        player.SetVelocity(Vector2.zero);

        if (player.Anim != null)
            player.Anim.Play(AnimatorStateNames[(int)direction], 0, 0f);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (SceneManager.GetActiveScene().name != "Famer" ||
            (player.Health != null && player.Health.IsDead) || player.Anim == null)
        {
            FinishWatering(false);
            return;
        }

        AnimatorStateInfo animatorState = player.Anim.GetCurrentAnimatorStateInfo(0);
        if (animatorState.IsName(AnimatorStateNames[(int)direction]))
        {
            hasEnteredWaterState = true;
            if (animatorState.normalizedTime >= 1f && !player.Anim.IsInTransition(0))
                FinishWatering(true);
            return;
        }

        if ((hasEnteredWaterState && !player.Anim.IsInTransition(0)) ||
            (!hasEnteredWaterState && Time.time - startTime >= MissingAnimatorStateTimeout))
        {
            FinishWatering(false);
        }
    }

    public override void PhysicsUpdate()
    {
        player.SetVelocity(Vector2.zero);
    }

    public override void Exit()
    {
        base.Exit();
        if (waterOnExit && targetCrop != null)
        {
            if (targetCrop.TryWater())
                GameSfxPlayer.PlayWatering();
        }

        if (wateringHotbar != null && (player.Health == null || !player.Health.IsDead))
            wateringHotbar.SetInteractionLocked(false);

        targetCrop = null;
        wateringHotbar = null;
        waterOnExit = false;
    }

    private void FinishWatering(bool completed)
    {
        waterOnExit = completed;
        bool hasMovementInput = player.InputHandler != null &&
                                player.InputHandler.RawMovementInput.sqrMagnitude > 0.01f;
        stateMachine.ChangeState(hasMovementInput ? (PlayerState)player.MoveState : player.IdleState);
    }
}
