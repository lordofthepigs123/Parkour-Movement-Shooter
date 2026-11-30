using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class DashingMState : PlayerMovementState
{
    public DashingMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.dashing;
        Context.Si.StatFDrag = 0;
        Context.Si.DriftFrict = 0;
        Context.Si.MoveSpeed = Context.AirSpeed;
        Context.Pc.fwdLocked = true;
    }
    public override void ExitState(){}
    public override void UpdateState(){}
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
