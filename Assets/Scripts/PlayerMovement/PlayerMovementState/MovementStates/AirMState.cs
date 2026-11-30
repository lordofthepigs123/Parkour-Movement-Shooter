using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class AirMState : PlayerMovementState
{
    public AirMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.air;
        Context.Si.StatFDrag = 0;
        Context.Si.DriftFrict = 0;
        Context.Si.MoveSpeed = Context.AirSpeed;
        Context.Pc.fwdLocked = true;

        Context.Pb.spdMult_ang = Context.SpeedMult_Air;
        Context.Pb.angFriction = Context.Friction_Air;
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

        Quaternion tempRot;
        // tilt towards velocity direction
        float tempYvel = -Context.Pb.rb.linearVelocity.y / Context.MaxYTiltSpeed;
        tempYvel = Mathf.Clamp(tempYvel, -1, 1);
        float mixDegreeRatio = Context.YTiltIntenistyRatio.Evaluate(tempYvel);

        float flatSpeed = new Vector2(Context.Pb.rb.linearVelocity.x,Context.Pb.rb.linearVelocity.z).magnitude;
        mixDegreeRatio *= Mathf.Clamp(Mathf.Pow(flatSpeed / Context.MaxMultSpeed, 0.5f),0,1);
        Vector3 velCross = Vector3.Cross(Context.Pb.rb.linearVelocity, Vector3.up).normalized; // axis to rotate around
        tempRot = Quaternion.AngleAxis(mixDegreeRatio * Context.DegreeMax, velCross);
        //Debug.Log("g " + mixDegreeRatio * degreeMax);

        //GeneralLegDirLength Mult by alignment
        float generalLMult = Mathf.Lerp(Context.MinlegDirectionMult, Context.MaxlegDirectionMult, Vector3.Dot(Context.Si.GeneralLegDirLength, Context.Pb.rb.linearVelocity) / Context.VelExtendDiv);

        // merge with GeneralLegDirection
        Vector3 mergedDirection = tempRot * Vector3.up - Context.Si.GeneralLegDirLength * generalLMult;

        //apply
        tempRot = Quaternion.FromToRotation(Vector3.up, mergedDirection) * Context.Pb.orientation.rotation;
        Context.Pb.desiRotation = tempRot;
        //Debug.DrawRay(rb.worldCenterOfMass, mergedDirection * 3, Color.maroon, 1);
        Context.Pb.movementForces(0.03f);
    }
}
