using UnityEngine;
using thisEState = LegStateMachine.ELegState; // shorthands
using EEnviroment = EnviromentInteractionStateMachine.EEnviromentInteractionState;

public class LegResistState : LegState
{
    private Vector3 localStridePos;
    private float strechDot;
    public LegResistState(LegContext lContext, thisEState estate) : base(lContext, estate)
    {
        
    }

    public override void EnterState()
    {
        localStridePos = Co.RootBodyTransform.InverseTransformPoint(LContext.StridePos);
        //Debug.Log("start resist");
    }
    public override void ExitState()
    {
        //Debug.Log("end resist ");
        Co.Si.resisting = false;
    }
    public override void UpdateState()
    {
        LContext.FindFootNormal(LContext.FindRayDirGeneric());
        Co.CalcResistVars();

        FindIkResistPosition();

        //find and set next IK target
        FindNextResistPosition();
        SetIkTarget(LContext.StridePos, LContext.StrideRotation);
        HoldIkTarget();
    }
    public override void LateUpdateState(){}
    public override thisEState GetNextState()
    {
        InstantIkTarget();
        // reset to air
        if (Co.Eism.CurrentStateKey == EEnviroment.Air || LContext.StrideInAir)
        {
            WalkToAirExitChecks();
            if (Co.LastStepSide != LContext.Side)
            {
                return thisEState.AirJump;
            }
            return thisEState.AirSearch;
        }

        //reset to walk
        if (!Co.Si.resisting)
        {
            return thisEState.Search;
        }
        return StateKey;
    }
    public override void FixedUpdateState(){}
    private void FindNextResistPosition()
    {
        Vector3 desiNormal = LContext.ThisIkConstraint.data.mid.forward;

        LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up, desiNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, Vector3.up));

        Vector3 desiPos = LContext.StepPos;
        desiPos += CalcAntiClipRise(LContext.StrideRotation, LContext.ThisLegNormal); // anti clip rise
        float tempDot = Vector3.Dot(desiPos - LContext.ThisLegTransform.position, Co.CResistDirection);
        Vector3 invDesi = Co.RootBodyTransform.InverseTransformPoint(desiPos);
        if (tempDot < strechDot - 0.01f) // if closer to back (possibly from wall infront)
            localStridePos = invDesi; // instant foot to desi
        else
            localStridePos = Vector3.Lerp(localStridePos, invDesi, Time.deltaTime * Co.FootSpdMult);
        strechDot = tempDot;
        LContext.StridePos = Co.RootBodyTransform.TransformPoint(localStridePos);
    }
}