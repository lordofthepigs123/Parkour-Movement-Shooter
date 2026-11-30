using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class SlidingMState : PlayerMovementState
{
    public SlidingMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.sliding;
        Context.Si.StatFDrag = Context.SlideFriction;
        DetermineSDriftFric();
        Context.Si.MoveSpeed = 0;
        Context.Pc.fwdLocked = true;

        Context.Pb.spdMult_ang = Context.TurnMult_slide;
        Context.Pb.angFriction = Context.Friction_slide;
    }
    public override void ExitState(){}
    public override void UpdateState()
    {
        DetermineSDriftFric();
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

    private void DetermineSDriftFric()
    {
        if (Context.Si.slidingOnSlope)
        {
            Context.Si.DriftFrict = 0;
        }
        else
        {
            Context.Si.DriftFrict = Context.SlideDriftF;
        }
    }
}
