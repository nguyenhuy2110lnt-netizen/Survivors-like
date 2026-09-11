using UnityEngine;

public class PlayerIdleState : PlayerGroundStates
{
    public PlayerIdleState(Player player, PlayerStateMachine stateMachine, PlayerData playerData) 
        : base(player, stateMachine, playerData) { }

    public override void Enter()
    {
        base.Enter();
        player.SetVelocity(Vector2.zero);
        player.Anim.CrossFade("Idle", 0.1f);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        // Phát hiện bấm phím hướng bất kỳ -> Đổi sang MoveState
        if (xInput != 0 || yInput != 0)
        {
            stateMachine.ChangeState(player.MoveState);
        }
    }
  
}