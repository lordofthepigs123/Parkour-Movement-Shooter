using UnityEngine;
using EEnviroment = EnviromentInteractionStateMachine.EEnviromentInteractionState;

public abstract class LegState : BaseState<LegStateMachine.ELegState>
{
    //The Side variable of class instance is set as = LContext.Side
    protected LegContext LContext;
    protected EnviromentInteractionContext Co;//shorthand
    protected Vector3 ColNormal => LContext.ThisLegNormal;
    protected Vector3 Velocity => Co.Rb.linearVelocity;
    protected Vector3 CurrentNormal;
    protected Vector3 WallCheckRange;


    public LegState(LegContext lContext, LegStateMachine.ELegState stateKey) : base(stateKey)
    {
        LContext = lContext;
        //setup
        Co = LContext.Context;//shorthand
        CurrentNormal = ColNormal;
    }

    protected bool CheckInfrontWall(float inFront, out RaycastHit hitFromRoot)
    {
        //Gets walk reference normal
        //Check infront of leg stride for obstacle
        CurrentNormal = ColNormal;
        WallCheckRange = PreFlatVelocity() * Co.WallRayVelMult; // current normal velocity
        RaycastHit frontalCheck = LContext.GetStepPointRaycast(WallCheckRange, LContext.ThisLegTransform.position - CurrentNormal * Co.WallRayLower); // #
        if (frontalCheck.collider != null)
        {
            //wall infront - change normal reference
            RaycastHit angled = AngledWallCheck(inFront, frontalCheck.normal, frontalCheck.point);
            if (angled.collider != null)
                hitFromRoot = angled;
            else
                hitFromRoot = frontalCheck;
            CurrentNormal = hitFromRoot.normal;
            return true;
        }
        if (CurrentNormal.magnitude == 0)
        {
            CurrentNormal = Co.RootTransform.up;
        }
        hitFromRoot = default;
        return false;
    }

    private RaycastHit AngledWallCheck(float inFront, Vector3 wallNormal, Vector3 wallPoint)
    {
        Vector3 dif = LContext.ThisLegTransform.position - wallPoint;
        Quaternion wallRot = Quaternion.FromToRotation(LContext.ThisLegNormal, dif);
        Vector3 dir = -LContext.ThisLegNormal + PreFlatVelocity().normalized * inFront;
        float transRatio = CalcTransRatio(wallPoint);
        Vector3 pdir = Vector3.Lerp(dir, wallRot * dir, Mathf.Pow(transRatio, Co.TransRatioMod)).normalized;

        //save dis
        SaveWallDistanceNormal(wallNormal, transRatio);

        float dis = dif.magnitude + 0.2f;
        RaycastHit angledCheck = LContext.GetStepPointRaycast(pdir * dis, LContext.ThisLegTransform.position - CurrentNormal * Co.WallRayLower);
        //Debug.DrawRay(LContext.ThisLegTransform.position - CurrentNormal * Co.WallRayLower, dir * dis, Color.red, 0.5f);
        //Debug.DrawRay(angledCheck.point, angledCheck.normal, Color.red, 0.5f);
        return angledCheck;
    }

    private void SaveWallDistanceNormal(Vector3 wallNormal, float transRatio)
    {
        // makes output magnitude scale  0 - 1
        Vector3 disNormal = wallNormal * transRatio;
        Co.WallDistanceNormal[LContext.Side] = disNormal;
    }

    protected void ResetIkTargetPositionTracking()
    {
        LContext.StepPos = Vector3.zero;
        Co.StepNormal[LContext.Side] = Vector3.zero;
        LContext.StepCol = null;
        LContext.LockedPosition = Vector3.zero;
        LContext.LockedRotation = LContext.OriginalFootRot;
    }

    private Vector3 CalculateStepRaycastDirLength()
    {
        //blend slope normal (high speed) and up vector
        float tempMod = Co.Eism.CurrentStateKey == EEnviroment.Wall? Co.RayNWallFac : Co.RayNormalFac;
        LContext.RayDirNormal = -BlendDotPowVec(CurrentNormal, Co.RootTransform.up, tempMod);
        Vector3 rayDirLength = LContext.RayDirNormal * LContext.WaistToDownDist; //from waist to largest step down distance
        return rayDirLength;
    }

    protected Vector3 BlendDotPowVec(Vector3 from, Vector3 to, float pow)
    {
        float blend = (Vector3.Dot(from, to) + 1) / 2;
        blend = Mathf.Pow(blend, pow); // lower pow value -> bias towards "to"
        return Vector3.Lerp(from, to, blend).normalized;
    }
    
    private Vector3 CalculateStepRaycastPosition(float infront, Vector3 fwdDir)
    {
        Vector3 rayCastPos = LContext.ThisLegTransform.position + fwdDir * infront;
        return rayCastPos;
    }

    protected Vector3 PreFlatVelocity()
    {
        return Vector3.ProjectOnPlane(Velocity, CurrentNormal);
    }

    protected Vector3 FootFlatVelocity()
    {
        return Vector3.ProjectOnPlane(Velocity, LContext.ThisLegNormal);
    }

    protected void FindIkStepPosition(float inFront)
    {
        RaycastHit hitFromRoot;
        RaycastHit hitWall;

        LContext.StrideOnWall = CheckInfrontWall(inFront, out hitWall);
        if (!LContext.StrideOnWall)
        {
            //Search IK position
            hitFromRoot = LContext.GetStepPointRaycast(CalculateStepRaycastDirLength(), CalculateStepRaycastPosition(inFront, PreFlatVelocity().normalized));
            if (hitFromRoot.collider == null)
            {
                LContext.StrideInAir = true;
                LContext.LastStepPos = Vector3.zero;
                //when no hits
                // ledge/air behaviour check #

                return;
            }
            //when step hit
        }
        else
        {
            hitFromRoot = hitWall;
        }
        LContext.StrideInAir = false;

        //wall infront of desired stride forward location so stride up wall
        HitOffsetDecompose(hitFromRoot);
    }

    protected void SetIkTarget(Vector3 position, Quaternion rotation)
    {
        //LContext.ThisLegTransform.position
        LContext.LockedPosition = position;
        LContext.LockedRotation = rotation;
    }

    protected void HoldIkTarget()
    {
        LContext.ThisTargetTransform.position = LContext.LockedPosition;
        LContext.ThisTargetTransform.rotation = LContext.LockedRotation * LContext.OriginalFootRot;
    }

    private void HitOffsetDecompose(RaycastHit rayHit)
    {
        Vector3 tempPos = rayHit.point + rayHit.normal * Co.PlaceOffsetDis;//away from surface, clipping
        
        //save LastStepPos
        if (LContext.LastStepPos == Vector3.zero)
            LContext.LastStepPos = tempPos;
        else
            LContext.LastStepPos = LContext.StepPos; // Step Pos before update
        LContext.StepPos = tempPos;

        Co.StepNormal[LContext.Side] = rayHit.normal;
        LContext.StepCol = rayHit.collider;
    }
    protected void RefactorActiveRatio()
    {
        Vector3 lastRoute = LContext.LastStepPos - LContext.ReferencePos;
        Vector3 route = LContext.StepPos - LContext.ReferencePos - FootFlatVelocity() * Time.deltaTime;
        float ratio = lastRoute.magnitude / route.magnitude;
        LContext.ActiveRatio *= ratio;
    }
    private float CalcTransRatio(Vector3 wallPoint)
    {
        float ratio = 1 - (LContext.ThisLegTransform.position - wallPoint).magnitude / WallCheckRange.magnitude;
        return ratio;
    }

    protected float ScaleToTarget(float target, float input, float scale)
    {
        float ratio = input / target;
        float eq = (Mathf.Pow(ratio, 2) + ratio * scale) / scale;
        float scaled = 1 - Mathf.Pow(2.718f, -eq);
        return scaled * target;
    }
    protected void SetFDetectorEnabled(bool enabled)
    {
        Co.Fd.Fdh.StateHasEnabled = enabled;
    }

    protected void AirToWalkExitPrep()
    {
        Vector3 aproachTrackDir;
        if (Co.Tracking)
            aproachTrackDir = Co.TrackPoint - Co.FootDetectorTrans;
        else
            aproachTrackDir = -Co.RootTransform.up;
        LContext.FindFootNormal(aproachTrackDir);
        Co.CalculateStride();
        FindIkStepPosition(Co.FrontalStride);
    }

    protected void AirToWalkExitChecks()
    {
        if (LContext.ThisLegNormal != Vector3.zero)
            {
                LContext.StridePos = LContext.ThisLegPoint + LContext.ThisLegNormal * Co.PlaceOffsetDis;
                LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up,LContext.ThisLegNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootTransform.forward, Vector3.up));
            }
        SetIkTarget(LContext.StridePos, LContext.StrideRotation);
        LContext.LastStepPos = Vector3.zero;
        LContext.AirFrontLeg = LegContext.FrontLeg.UNSET;
        Co.Mr.WallDistanceNormal = Vector3.zero;
    }

    protected void WalkToAirExitChecks()
    {
        Co.ResetPlayerNormal();
    }
}
