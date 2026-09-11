using UnityEngine;

public class PlayerState
{
    protected Player player;
    protected PlayerStateMachine stateMachine;
    protected PlayerData playerData;
    protected float startTime;
   

    public PlayerState(Player player, PlayerStateMachine stateMachine, PlayerData playerData)
    {
        this.player = player;
        this.stateMachine = stateMachine;
        this.playerData = playerData;
    
    }

    public virtual void Enter()
    {
        DoChecks();
        // player.Anim.SetBool(animBoolName, true);
        startTime = Time.time;
    }

    public virtual void Exit()
    {
        // player.Anim.SetBool(animBoolName, false);
    }

    public virtual void LogicUpdate() { }
    public virtual void PhysicsUpdate() { DoChecks(); }
    public virtual void DoChecks() { }
}