using UnityEngine;

public class PlayerMoveState : PlayerGroundStates
{
    public PlayerMoveState(Player player, PlayerStateMachine stateMachine, PlayerData playerData)
        : base(player, stateMachine, playerData) { }

    // PlayerMoveState.cs
    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (xInput != 0 || yInput != 0)
        {
            player.Anim.SetFloat("Move X", xInput);
            player.Anim.SetFloat("Move Y", yInput);
        }
        else
        {
            stateMachine.ChangeState(player.IdleState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        Vector2 moveDirection = new Vector2(xInput, yInput).normalized;
        player.SetVelocity(moveDirection * playerData.movementVelocity);
    }
    public override void Enter()
    {
        base.Enter();
        player.Anim.CrossFade("move", 0.1f);

    }
}