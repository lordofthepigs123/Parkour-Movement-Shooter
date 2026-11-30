using UnityEngine;
using thisEState = LegStateMachine.ELegState; // shorthands
using EEnviroment = EnviromentInteractionStateMachine.EEnviromentInteractionState;

public class LegStepState : LegState
{
    public LegStepState(LegContext lContext, thisEState estate) : base(lContext, estate)
    {

    }

    public override void EnterState()
    {
        Co.LastStepDir = EnviromentInteractionContext.EStepDir.FORWARD;
        Co.LastStepSide = LContext.Side;
        Co.StaticNormal[LContext.Side] = Vector3.zero;
        LContext.ThisOppositeInvalidState[LContext.Side] = true;
        LContext.ReferencePos = LContext.PointOnGround(LContext.ThisLegTransform.position); //save current root pos
        LContext.StartPos = LContext.LockedPosition; //save current target
        LContext.StartNormal = LContext.LockedRotation * Vector3.up;
        LContext.ActiveRatio = 0;
    }
    public override void ExitState()
    {
        //resets
        LContext.ThisOppositeInvalidState[LContext.Side] = false;
    }
    public override void UpdateState()
    {
        LContext.FindFootNormal(LContext.FindRayDirGeneric());
        Co.CalculateStride();

        //active estimate of final landing step point
        FindIkStepPosition(Co.FrontalStride);

        //Adjust for player rotation
        LContext.RotationAdjust();

        //find and set next IK target
        FindNextIkStridePosition();
        SetIkTarget(LContext.StridePos, LContext.StrideRotation); //#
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

        bool fullCycle = LContext.ActiveRatio == 1;
        bool hitStepPointValid = LContext.StepCol != null;
        if (fullCycle && hitStepPointValid)
        {
            //home in on contact position, frozen
            Vector3 footNormal = LContext.BlendBoolNormal(LContext.ThisStepNormal, Co.RootBodyTransform.up);

            //lock in to final pos and rot
            LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up,footNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, Vector3.up));
            LContext.StridePos = LContext.StepPos + CalcAntiClipRise(LContext.StrideRotation, LContext.ThisLegNormal); // anti clip rise
            SetIkTarget(LContext.StridePos, LContext.StrideRotation); //#
            HoldIkTarget();
            return thisEState.Search;
        }

        return StateKey;
    }
    public override void FixedUpdateState(){}

    private void FindNextIkStridePosition()
    { 
        //get ratio _ traveled dis : ToMoveDisStride
        float progressRatio = LContext.DistanceToCenterProjected(LContext.ThisLegTransform.position, LContext.ReferencePos, LContext.StepPos); // distance from reference to leg
        float tempToMove;
        if (LContext.StrideOnTransition)
        {
            float wallHitDis = LContext.DistanceToCenterFlat(LContext.StepPos, LContext.ReferencePos);
            // set tempToMove to wallHitDis scaled towards Co.ToMoveDisStride
            tempToMove = ScaleToTarget(Co.ToMoveDisStride, wallHitDis, Co.WallStrideRatioMod);
        }
        else
        {
            tempToMove = Co.ToMoveDisStride;
        }
        progressRatio /= tempToMove;

        if (float.IsNaN(progressRatio) || tempToMove < 0.001f)
            progressRatio = 1;
        progressRatio = Mathf.Clamp(progressRatio, 0, 1);
        
        RefactorActiveRatio(); // account for sudden movements in step pos

        if (progressRatio > LContext.ActiveRatio) // initiate break if decreasing ratio
        {
            //Determine if current progressRatio speed is too fast compared to player velocity
            float fFlatSpeed = FootFlatVelocity().magnitude;
            float speedClamped = Mathf.Clamp(fFlatSpeed, Co.MinAproxerVel, Mathf.Infinity);
            float approxDis = speedClamped * Co.SpeedLimiterThreshold * Time.deltaTime; // distance allowed to travel before modifying
            float ratioDif = progressRatio - LContext.ActiveRatio;
            float ratioDis = ratioDif * tempToMove; // distance between active and progress
            float distanceOvershoot = ratioDis - approxDis;
            if (distanceOvershoot <= 0 && fFlatSpeed > Co.MinAproxerVel)
            {
                LContext.ActiveRatio = progressRatio;
            }
            else
            { // (slows down speed)
                LContext.ActiveRatio += approxDis / tempToMove;
            }
        }
        else
        { // legs break speed
            LContext.ActiveRatio += Co.BreakMult * Time.deltaTime;
        }

        LContext.ActiveRatio = Mathf.Clamp(LContext.ActiveRatio, 0, 1);

        Vector3 transitionNormal = Vector3.Lerp(LContext.StartNormal, LContext.ThisStepNormal, LContext.ActiveRatio).normalized; // Lerped normal between start surface and final
        Vector3 footNormal = LContext.BlendBoolNormal(transitionNormal, Co.RootBodyTransform.up);
    
        //calc animation graph forward stride progress horizontal
        float horizontalPosRatio = Co.StrideCurve.Evaluate(LContext.ActiveRatio);

        float footRotAngle = Co.FootRotCurve.Evaluate(horizontalPosRatio) * 90 * Co.FootLiftMult; // scale rotation magnitude based on foot lift mult
        LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up, footNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, Vector3.up)) * Quaternion.AngleAxis(footRotAngle, Vector3.right);
        
        //calc animation graph height
        float normalMult = Co.StrideHeightCurve.Evaluate(horizontalPosRatio);
        Vector3 normalAdd = Co.FootLiftMult * normalMult * footNormal + CalcAntiClipRise(LContext.StrideRotation, LContext.ThisLegNormal); // anti clip rise

        Vector3 toStepDif = LContext.StepPos - LContext.StartPos;
        LContext.StridePos = LContext.StartPos + toStepDif * horizontalPosRatio + normalAdd;
        //Debug.DrawRay(LContext.StridePos, Vector3.up * 2, Color.green);
    }
}
