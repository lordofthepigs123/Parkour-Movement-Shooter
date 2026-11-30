using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class InHopMState : PlayerMovementState
{
    public InHopMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.inhop;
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

        //detector needs rework#
        /*
        desiRotation = orientation.rotation * Quaternion.FromToRotation(transform.rotation * Vector3.up, pg.triggerNormal);
        movementForces(0.5f);
        angularResistance();
        */
    }
}
