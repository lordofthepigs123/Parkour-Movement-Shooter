using UnityEngine;
using thisEState = LegStateMachine.ELegState; // shorthands
using EEnviroment = EnviromentInteractionStateMachine.EEnviromentInteractionState;

public class LegSearchState : LegState
{
    private float resetTimer;
    public LegSearchState(LegContext lContext, thisEState estate) : base(lContext, estate)
    {

    }

    public override void EnterState()
    {
        Co.StaticNormal[LContext.Side] = LContext.ThisStepNormal;
        resetTimer = Co.ResetDur;
    }
    public override void ExitState(){}
    public override void UpdateState()
    {
        if (resetTimer > 0)
        {
            resetTimer -= Time.deltaTime * Mathf.Pow(Co.ResetDurMod, Co.Rb.linearVelocity.magnitude);
        }
        
        LContext.FindFootNormal(LContext.FindRayDirGeneric());
        Co.CalculateStride();

        //set IK target
        HoldIkTarget();
    }
    public override void LateUpdateState(){}
    public override thisEState GetNextState()
    {
        InstantIkTarget();
        //
        if (Co.Eism.CurrentStateKey == EEnviroment.Air || LContext.StrideInAir)
        {
            WalkToAirExitChecks();
            if (Co.LastStepSide != LContext.Side)
            {
                return thisEState.AirJump;
            }
            return thisEState.AirSearch;
        }

        if (Co.Si.resisting)
        {
            return thisEState.Resist;
        }

        Vector3 pVel = PreFlatVelocity();
        float pSpeed = pVel.magnitude;
        float displace = LContext.DistanceToCenterFlat(LContext.ThisLegTransform.position, LContext.TranslateAdjustOnNormal(LContext.ThisTargetTransform.position, Co.TranslateMult));
        float activeSigDisplace = Mathf.Clamp(Co.MinCenterDisplacement - pSpeed * Co.MinCDisDecay, Co.MinCenterDisplacement, 0);
        float angDis = Vector3.Angle(LContext.LockedRotation * Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, LContext.LockedRotation * Vector3.up));
        float otherDisplace = LContext.DistanceToCenterFlat(Co.LegTransform[LContext.OtherSide].position, LContext.TranslateAdjustOnNormal(Co.LegIkConstraint[LContext.OtherSide].data.target.position, Co.TranslateMult));
        float faceDirVelDot = Vector3.Dot(Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, CurrentNormal).normalized, pVel.normalized);
        bool steppingFwd = faceDirVelDot >= Co.StepDirThresholdBuf * (Co.LastStepDir == EnviromentInteractionContext.EStepDir.BACKWARD ? 1 : -1); // Step fwd or back, with margin bias towards last direction
        
        bool strideDisPassed, maxAnglePassed, significantDis, hitStepPointValid, otherFootValidPosition, overStreched, otherOverStreched, otherFootForward, otherFootFired, reseted, reverse, aReverse, rearFoot;
        
        //active estimate of final landing step point
        
        aReverse = false;
        if (steppingFwd)
        {
            FindIkStepPosition(Co.FrontalStride); // find StrideOnTransition and StrideInAir
            strideDisPassed = displace > Co.BackStride;
            otherFootForward = otherDisplace < 0;

            reverse = displace < -Co.FrontalStride;
            bool slow = pSpeed < Co.MaxReverseSpeed;
            if (!LContext.StrideOnTransition && reverse && slow) // reverse when overshot and going slowly
            {
                steppingFwd = false;
                aReverse = true;
            }
        }
        else
        {
            FindIkStepPosition(Co.BackStride); // find StrideOnTransition and StrideInAir
            strideDisPassed = displace > Co.FrontalStride;
            otherFootForward = otherDisplace < -Co.BackStride / Co.BackRunDivisor;

            reverse = displace < -Co.BackStride;
            bool slow = pSpeed < Co.MaxReverseSpeed;
            if (!LContext.StrideOnTransition && reverse && slow) // reverse when overshot and going slowly
            {
                steppingFwd = true;
                aReverse = true;
            }
        }
        
        maxAnglePassed = angDis > Co.MaxAngleChange; // yaw angle significant, shuffle
        significantDis = displace > activeSigDisplace || (reverse && displace < -activeSigDisplace);
        rearFoot = displace < otherDisplace ^ reverse; // is this the foot furthest from movement dir
        hitStepPointValid = LContext.StepCol != null;
        otherFootFired = Co.LastStepSide != LContext.Side; // in alternating order
        reseted = resetTimer <= 0; // or reset time has passed
        otherFootValidPosition = !LContext.ThisOppositeInvalidState[LContext.OtherSide]; // walking
        float give = LContext.LegLength + Co.StrechGive;
        overStreched = (LContext.ThisLegTransform.position - LContext.ThisTargetTransform.position).magnitude > give; // vs running 
        otherOverStreched = (Co.LegTransform[LContext.OtherSide].position - Co.LegTargetTransform[LContext.OtherSide].position).magnitude > give;

        // foot behind stride dis || foot infront leg significantly || Both feet down and is back foot || foot off angle
        bool inputFootPosSig = ((strideDisPassed || aReverse || (otherFootValidPosition && rearFoot)) && significantDis) || maxAnglePassed;
        //Debug.Log(strideDisPassed + " " + aReverse + " " + (otherFootValidPosition && rearFoot));
        bool valid = hitStepPointValid && !LContext.StrideInAir;
        bool alternate = otherFootFired || reseted;
        bool walkOrRunCon = otherFootValidPosition || (overStreched && (otherFootForward || otherOverStreched));
        
        bool conditions = inputFootPosSig && valid && alternate && walkOrRunCon;
    
        if (steppingFwd && conditions)
        {
            //Debug.Log(LContext.Side + " " + reverse + " " + maxAnglePassed + " " + otherFootFired + " " + otherFootValidPosition);
            //Debug.Log("Search -> Step");
            return thisEState.Step;
        }

        if (conditions)
        {
            //Debug.Log("Search -> BackStep");
            return thisEState.BackStep;
        }
        
        LContext.ThisOppositeInvalidState[LContext.Side] = false; //redund

        return StateKey;
    }        
    public override void FixedUpdateState(){}
    
} 