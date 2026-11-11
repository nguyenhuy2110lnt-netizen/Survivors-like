using UnityEngine;

public sealed class PlayerAxeState : PlayerState
{
    private const float MissingAnimatorStateTimeout = 1.75f;
    private static readonly string[] AnimatorStateNames =
    {
        "Axe Down",
        "Axe Up",
        "Axe Left",
        "Axe Right"
    };

    private AxeDirection direction;
    private bool hasEnteredAxeState;

    public PlayerAxeState(Player player, PlayerStateMachine stateMachine, PlayerData playerData)
        : base(player, stateMachine, playerData)
    {
    }

    public void SetDirection(AxeDirection newDirection)
    {
        direction = newDirection;
    }

    public override void Enter()
    {
        base.Enter();
        hasEnteredAxeState = false;
        player.SetVelocity(Vector2.zero);
        player.Anim.SetInteger("Axe Direction", (int)direction);
        player.Anim.ResetTrigger("Axe");
        player.Anim.SetTrigger("Axe");
    }

    public override void LogicUpdate()
    {
        if (player.Anim == null)
        {
            ReturnToGroundState();
            return;
        }

        AnimatorStateInfo state = player.Anim.GetCurrentAnimatorStateInfo(0);
        bool isAxeState = state.IsName(AnimatorStateNames[(int)direction]);
        if (isAxeState)
        {
            hasEnteredAxeState = true;
            return;
        }

        if ((hasEnteredAxeState && !player.Anim.IsInTransition(0)) ||
            (!hasEnteredAxeState && Time.time - startTime >= MissingAnimatorStateTimeout))
            ReturnToGroundState();
    }

    public override void PhysicsUpdate()
    {
        player.SetVelocity(Vector2.zero);
    }

    public override void Exit()
    {
        base.Exit();
        player.GetComponent<AxeController>()?.OnAxeAnimationComplete();
    }

    private void ReturnToGroundState()
    {
        bool hasMovementInput = player.InputHandler != null &&
                                player.InputHandler.RawMovementInput.sqrMagnitude > 0.01f;
        stateMachine.ChangeState(hasMovementInput ? (PlayerState)player.MoveState : player.IdleState);
    }
}
