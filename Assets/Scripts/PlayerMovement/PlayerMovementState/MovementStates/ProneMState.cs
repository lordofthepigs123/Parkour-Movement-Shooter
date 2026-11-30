using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class ProneMState : PlayerMovementState
{
    public ProneMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.prone;
        Context.Si.StatFDrag = Context.ProneFriction;
        Context.Si.DriftFrict = Context.ProneDriftF;
        Context.Si.MoveSpeed = Context.ProneSpeed;
        Context.Pc.fwdLocked = true;

        Context.Pb.spdMult_ang = Context.SpeedMult_Prone;
        Context.Pb.angFriction = Context.Friction_Prone;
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
        
        // possibly frictionAngDeflect() #
        Context.Pb.desiRotation = Quaternion.AngleAxis(90, Context.BodyDirection.right) * Quaternion.FromToRotation(Vector3.up, Context.Pm.slopeNormal+Context.Pb.cm.SurfaceNormal) * Context.BodyDirection.rotation;
        Context.Pb.movementForces(0.6f);
        Context.Pb.angularResistance();
    }
}
