using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class FreezeMState : PlayerMovementState
{
    public FreezeMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.freeze;
        Context.Rb.linearVelocity = Vector3.zero;
        Context.Si.StatFDrag = 0;
        Context.Si.DriftFrict = 0;
        Context.Si.MoveSpeed = 0;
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

        Context.Rb.linearVelocity = Vector3.zero;
    }
} 