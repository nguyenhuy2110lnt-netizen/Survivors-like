using UnityEngine;

public class PlayerGroundStates : PlayerState
{
    protected int xInput;
    protected int yInput;

    public PlayerGroundStates(Player player, PlayerStateMachine stateMachine, PlayerData playerData) 
        : base(player, stateMachine, playerData) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        xInput = player.InputHandler.NormInputX;
        yInput = player.InputHandler.NormInputY;
    }
}