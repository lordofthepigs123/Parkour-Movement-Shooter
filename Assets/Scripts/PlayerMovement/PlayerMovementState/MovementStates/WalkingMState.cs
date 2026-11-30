using UnityEngine;
using thisEState = PlayerStateMachine.EMovementState; // shorthand

public class WalkingMState : PlayerMovementState
{
    public WalkingMState(MovementContext _context, thisEState estate) : base(_context, estate)
    {

    }
    
    public override void EnterState()
    {
        Context.Si.CurrentMState = MovementStateInterface.EMovementState.walking;
        Context.Si.StatFDrag = Context.GroundFriction;
        Context.Si.DriftFrict = Context.GroundDriftF;
        Context.Si.MoveSpeed = MovSpeedEval();
        Context.Pc.fwdLocked = true;

        Context.Pb.spdMult_ang = Context.BaseSpdAng;
        Context.Pb.angFriction = Context.BaseFricAng;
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
        
        float velMult = -Vector3.Dot(Context.Si.WallDistanceNormal, Context.Pb.rb.linearVelocity.normalized);
        Quaternion tiltAway = Quaternion.identity;
        if (Context.Si.WallDistanceNormal.magnitude > 0 && velMult > 0)
        {
            //Debug.Log(WallDistanceNormal.magnitude);
            // tilt away from incoming collision/stepOn wall
            float progressRatio = Context.Si.WallDistanceNormal.magnitude; // how close to wall
            float aproachDot = Mathf.Abs(velMult);
            float finalAngle = Mathf.Lerp(Context.Angle_WallRun, Context.Angle_WallRunUp, aproachDot); // Final predicted angle when on wall
            float activeAngle = finalAngle * Context.WallTiltAway.Evaluate(progressRatio);

            Vector3 normalAxis = Vector3.Cross(Vector3.up, Context.Si.WallDistanceNormal);
            tiltAway = Quaternion.FromToRotation(Vector3.up, Context.Si.WallDistanceNormal) * Quaternion.AngleAxis(activeAngle-90, normalAxis);
        }

        Context.Pb.desiRotation = Context.Pb.ResistAngDeflect() * tiltAway * Context.BodyDirection.rotation;
        Context.Pb.movementForces(1);
        //pitchForces(1);
        Context.Pb.angularResistance();
    }
}
