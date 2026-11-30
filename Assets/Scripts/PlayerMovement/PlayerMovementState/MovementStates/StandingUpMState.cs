using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class StandingUpMState : PlayerMovementState
{
    public StandingUpMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.standingup;
        DetermineSpeedFric();
        Context.Si.DriftFrict = Context.GroundDriftF;
        Context.Pc.fwdLocked = true;
    }
    public override void ExitState(){}
    public override void UpdateState()
    {
        DetermineSpeedFric();
    }
    public override void LateUpdateState(){}
    public override thisEState GetNextState()
    {
        return DetermineNextMState();
    }
    public override void FixedUpdateState()
    {
        base.FixedUpdateState();

        Context.Pb.angFriction = Mathf.Lerp(Context.SFriction_standUp, Context.Friction_standUp, Context.Si.standUpRatio);
        Context.Pb.spdMult_ang = Mathf.Lerp(Context.SSpeedMult_standUp, Context.SpeedMult_standUp, Context.Si.standUpRatio);
        
        Context.Pb.desiRotation = Context.BodyDirection.rotation;
        Context.Pb.movementForces(1);
        Context.Pb.angularResistance();
    }

    private void DetermineSpeedFric()
    {
        float tempComp = 1 - Context.Si.standUpRatio;
        Context.Si.StatFDrag = Context.ProneFriction * tempComp + Context.GroundFriction * Context.Si.standUpRatio;
        Context.Si.MoveSpeed = Context.ProneSpeed * tempComp + MovSpeedEval() * Context.Si.standUpRatio;
    }
}
