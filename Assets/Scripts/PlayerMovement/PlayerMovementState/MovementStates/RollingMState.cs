using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class RollingMState : PlayerMovementState
{
    public RollingMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.rolling;
        Context.Si.StatFDrag = Context.RollFriction;
        Context.Si.DriftFrict = Context.RollDriftF;
        Context.Si.MoveSpeed = MovSpeedEval();
        Context.Pc.fwdLocked = true;
    }
    public override void ExitState(){}
    public override void UpdateState()
    {
        Context.Si.MoveSpeed = MovSpeedEval();
    }
    public override void LateUpdateState(){}
    public override thisEState GetNextState()
    {
        return DetermineNextMState();
    }
    public override void FixedUpdateState()
    {
        base.FixedUpdateState();
    }
}
