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
        LContext.ReferencePos = LContext.PointOnGround(LContext.ThisIkConstraint.data.root.position); //save current root pos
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
        Vector3 footSearchNormal = -Co.RootTransform.up - Co.Cm.wallNormal * 2;
        LContext.FindFootNormal(footSearchNormal);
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
        if (Co.Eism.CurrentStateKey == EEnviroment.Air || LContext.StrideInAir)
        {
            WalkToAirExitChecks();
            if (Co.LastStepSide != LContext.Side)
            {
                return thisEState.AirJump;
            }
            return thisEState.AirSearch;
        }

        bool fullCycle = LContext.ActiveRatio > Co.MinCompleteRatio;
        bool hitStepPointValid = LContext.StepCol != null;
        if (fullCycle && hitStepPointValid)
        {
            //home in on contact position, frozen
            float tempMod = Co.Eism.CurrentStateKey == EEnviroment.Wall? Co.RayNWallFac : Co.RayNormalFac;
            Vector3 footNormal = BlendDotPowVec(LContext.ThisStepNormal, Co.RootTransform.up, tempMod);

            //lock in to final pos and rot
            LContext.StridePos = LContext.StepPos + (1 - Vector3.Dot(LContext.ThisLegNormal, footNormal)) * Co.FootLength * LContext.ThisLegNormal; // anti clip rise

            LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up,footNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootTransform.forward, Vector3.up));
            SetIkTarget(LContext.StridePos, LContext.StrideRotation); //#
            HoldIkTarget();
            return thisEState.Search;
        }

        //altarnative into air/jump

        return StateKey;
    }

    private void FindNextIkStridePosition()
    { 
        //get ratio _ traveled dis : ToMoveDisStride
        float progressRatio = LContext.DistanceToCenterProjected(LContext.ThisLegTransform.position, LContext.ReferencePos, LContext.StepPos);
        float tempToMove;
        if (LContext.StrideOnWall)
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
            float approxDis = FootFlatVelocity().magnitude * Co.SpeedLimiterThreshold * Time.deltaTime; // distance allowed to travel before modifying
            float ratioDif = progressRatio - LContext.ActiveRatio;
            float ratioDis = ratioDif * tempToMove; // distance between active and progress
            float distanceOvershoot = ratioDis - approxDis;
            if (distanceOvershoot <= 0)
            {
                LContext.ActiveRatio = progressRatio;
                //Debug.Log(LContext.Side + " d " + LContext.ActiveRatio);
            }
            else
            { // clamp to removeovershoot (slows down speed)
                LContext.ActiveRatio += approxDis / tempToMove;
                //Debug.Log(LContext.Side + " a " + LContext.ActiveRatio);
            }
        }
        else
        { // legs break speed
            LContext.ActiveRatio = Mathf.Clamp(LContext.ActiveRatio + Co.BreakMult * Time.deltaTime, 0, 1);
            //Debug.Log(LContext.Side + " bc " + LContext.ActiveRatio);
        }

        Vector3 transitionNormal = Vector3.Lerp(LContext.StartNormal, LContext.ThisStepNormal, LContext.ActiveRatio).normalized; // Lerped normal between start surface and final
        float tempMod = Co.Eism.CurrentStateKey == EEnviroment.Wall? Co.RayNWallFac : Co.RayNormalFac;
        Vector3 footNormal = BlendDotPowVec(transitionNormal, Co.RootTransform.up, tempMod);

        //calc animation graph forward stride progress horizontal
        float horizontalPosRatio = Co.StrideCurve.Evaluate(LContext.ActiveRatio);
        //calc animation graph height
        float normalMult = Co.StrideHeightCurve.Evaluate(LContext.ActiveRatio);
        Vector3 normalAdd = Co.FootLiftMult * normalMult * footNormal + (1 - Vector3.Dot(LContext.ThisLegNormal, footNormal)) * Co.FootLength * LContext.ThisLegNormal; // anti clip rise

        Vector3 toStepDif = LContext.StepPos - LContext.StartPos;
        LContext.StridePos = LContext.StartPos + toStepDif * horizontalPosRatio + normalAdd;
        //Debug.DrawRay(LContext.StridePos, Vector3.up * 2, Color.green);

        float footRotAngle = Co.FootRotCurve.Evaluate(LContext.ActiveRatio) * 90 * Co.FootLiftMult; // scale rotation magnitude based on foot lift mult
        LContext.StrideRotation = Quaternion.AngleAxis(footRotAngle, Vector3.right) * Quaternion.FromToRotation(Vector3.up, footNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootTransform.forward, Vector3.up));
    }
}
