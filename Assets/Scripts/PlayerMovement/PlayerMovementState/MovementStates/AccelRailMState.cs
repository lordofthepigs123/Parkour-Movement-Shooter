using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class AccelRailMState : PlayerMovementState
{
    public AccelRailMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.accelrail;
        Context.Si.StatFDrag = Context.GroundFriction;
        Context.Si.DriftFrict = Context.GroundDriftF;
        Context.Si.MoveSpeed = 0;
        Context.Pc.fwdLocked = true;

        Context.Pb.angFriction = Context.Friction_Grind;
        Context.Pb.spdMult_ang = Context.SpeedMult_Grind;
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

        var (tangentSpline, upSpline, leftSpline, worldPos) = Context.Pg.getVarsRail(Context.Pg.currentRailScript);
        Context.Pb.leanForces(tangentSpline, upSpline, leftSpline, worldPos, Context.Pg.angMult, Context.Pg.mouseDirStr);
        Context.Pb.angularResistance();
        //frictionAngDeflect() * #
    }
}
