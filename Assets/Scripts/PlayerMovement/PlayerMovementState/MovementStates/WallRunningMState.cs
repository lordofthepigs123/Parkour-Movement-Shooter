using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class WallRunningMState : PlayerMovementState
{
    public WallRunningMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.wallrunning;
        Context.Si.StatFDrag = Context.WallRunFriction;
        Context.Si.DriftFrict = Context.WallRunDriftF;
        Context.Si.MoveSpeed = MovSpeedEval();
        Context.Pc.fwdLocked = true;

        Context.Pb.spdMult_ang = Context.SpeedMult_WallRun;
        Context.Pb.angFriction = Context.Friction_WallRun;
    }
    public override void ExitState(){}
    public override void UpdateState()
    {
        Context.Si.MoveSpeed = MovSpeedEval();
        Context.Si.AngularDif = Vector3.Angle(Context.Pb.desiRotation * Vector3.up, Context.Psm.transform.up);
    }
    public override void LateUpdateState(){}
    public override thisEState GetNextState()
    {
        return DetermineNextMState();
    }
    public override void FixedUpdateState()
    {
        base.FixedUpdateState();

        Vector3 tempForward = Vector3.Cross(Vector3.up, Context.Wr._wallNormal);
        Quaternion wallTilt = Quaternion.AngleAxis(Context.Angle_WallRun-90, tempForward);

        Context.Pb.desiRotation = Context.Pb.ResistAngDeflect() * Quaternion.FromToRotation(Vector3.up, Context.Wr._wallNormal) * wallTilt * Context.BodyDirection.rotation;
        Context.Pb.movementForces(1);
        Context.Pb.angularResistance();
    }
}
