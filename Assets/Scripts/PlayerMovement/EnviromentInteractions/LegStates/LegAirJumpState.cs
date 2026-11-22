using UnityEngine;
using thisEState = LegStateMachine.ELegState; // shorthands
using EEnviroment = EnviromentInteractionStateMachine.EEnviromentInteractionState;

public class LegAirJumpState : LegState
{
    private float tipRatio;
    public LegAirJumpState(LegContext lContext, thisEState estate) : base(lContext, estate)
    {
        
    }

    public override void EnterState()
    {

    }
    public override void ExitState()
    {

    }
    public override void UpdateState()
    {
        LContext.FindFootNormal(LContext.FindRayDirGeneric());

        //find and set next IK target
        FindNextIkAirPosition();
        SetIkTarget(LContext.StridePos, LContext.StrideRotation); //#
        HoldIkTarget();
    }
    public override void LateUpdateState(){}
    public override thisEState GetNextState()
    {
        InstantIkTarget();
        // transition to normal air state 
        float tipDis = (LContext.StridePos - LContext.ThisLegTransform.position).magnitude;
        tipRatio = tipDis / (LContext.LegLength + 0.3f);
        if (tipRatio > 1) // check when push off leg is overstreched
        {
            return thisEState.AirSearch;
        }

        //reset to walk
        if (Co.Eism.CurrentStateKey == EEnviroment.Walk || Co.Eism.CurrentStateKey == EEnviroment.Wall)
        {
            AirToWalkExitPrep(); // constant step check until LContext.StrideInAir false
            if (!LContext.StrideInAir) 
            {
                AirToWalkExitChecks();
                return thisEState.Search;
            }
        }
        return StateKey;
    }

    private void FindNextIkAirPosition()
    {
        Vector3 desiPos = LContext.StepPos;
        Vector3 applyNormal = Vector3.Lerp(LContext.ThisLegNormal, LContext.ThisIkConstraint.data.mid.forward, tipRatio);
        Vector3 clipRise = CalcAntiClipRise(LContext.StrideRotation, LContext.ThisLegNormal);

        LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up, applyNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, Vector3.up));
        
        desiPos += clipRise; // anti clip rise for start pos

        Vector3 applyWPos = Vector3.Lerp(LContext.StridePos, desiPos, Time.deltaTime * 10);
        Vector3 collisionNormal;
        bool collision;
        Co.ClipCast(applyWPos, LContext.ThisLegTransform.position, out applyWPos, out collision, out collisionNormal, -clipRise);
        if (collision)
            applyWPos += CalcAntiClipRise(LContext.StrideRotation, collisionNormal); // anti clip rise
        LContext.StridePos = applyWPos;
    }
}