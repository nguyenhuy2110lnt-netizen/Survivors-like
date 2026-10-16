using UnityEngine;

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
