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

    protected Vector3 CalcAntiClipRise(Quaternion footRotation, Vector3 riseNormal)
    {
        //components of current world rotation of foot box, extract displacement off of normal
        float projMag;
        projMag = Vector3.Project(footRotation * new Vector3(Co.FootRadius.x, 0, 0), riseNormal).magnitude; // x
        projMag += Vector3.Project(footRotation * new Vector3(0, Co.FootRadius.y, 0), riseNormal).magnitude; // y
        projMag += Vector3.Project(footRotation * new Vector3(0, 0, Co.FootRadius.z), riseNormal).magnitude; // z
        return riseNormal * projMag;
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

    private Vector3 CalculateStepRaycastDirLength()
    {
        Vector3 rayDirLength = LContext.RayDirNormal * LContext.WaistToDownDist; //from waist to largest step down distance
        return rayDirLength;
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


    protected void FindIkResistPosition()
    {
        RaycastHit hitFromRoot;

        //Search resist IK position
        hitFromRoot = LContext.GetStepPointRaycast(CalculateResistRaycastDirLength(Co.CResistDirection), LContext.ThisLegTransform.position);
        if (hitFromRoot.collider == null)
        {
            LContext.StrideInAir = true;
            LContext.LastStepPos = Vector3.zero;
            //when no hits
            // ledge/air behaviour check #

            return;
        }
        LContext.StrideInAir = false;

        HitOffsetDecompose(hitFromRoot);
    }

    private Vector3 CalculateResistRaycastDirLength(Vector3 dir)
    {
        float length = LContext.Side == Co.MainResistSide? Co.FirstLength : Co.SecondLength; // check if this is the main side, select corresponding
        Vector3 hipToWall = Vector3.Project(LContext.LegRootToGround(), LContext.ThisLegNormal);
        float adjacent = Mathf.Sqrt(length * length - hipToWall.sqrMagnitude); // a^2 = c^2 - b^2
        Vector3 rayDirLength = hipToWall * 1.05f + adjacent * dir;
        //Debug.DrawRay(LContext.ThisLegTransform.position, rayDirLength, Color.blue, 2);
        return rayDirLength;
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
        //save LastStepPos
        if (LContext.LastStepPos == Vector3.zero)
            LContext.LastStepPos = rayHit.point;
        else
            LContext.LastStepPos = LContext.StepPos; // Step Pos before update
        LContext.StepPos = rayHit.point;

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
            LContext.StridePos = LContext.ThisLegPoint;
            LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up,LContext.ThisLegNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootTransform.forward, Vector3.up));
        }
        SetIkTarget(LContext.StridePos, LContext.StrideRotation);
        LContext.LastStepPos = Vector3.zero;
        LContext.AirFrontLeg = LegContext.FrontLeg.UNSET;
        Co.Mr.WallDistanceNormal = Vector3.zero;
    }

    protected void ResToWalkExitChecks()
    {

        SetIkTarget(LContext.StridePos, LContext.StrideRotation);
        LContext.AirFrontLeg = LegContext.FrontLeg.UNSET;
        Co.Mr.WallDistanceNormal = Vector3.zero;
    }

    protected void WalkToAirExitChecks()
    {
        Co.ResetPlayerNormal();
    }

    protected void AirCollisionCast(Vector3 lerpWPos, out Vector3 applyWPos, out bool collision, out Vector3 collisionNormal)
    {
        RaycastHit hitFromRoot = LContext.GetStepPointRaycast(lerpWPos - LContext.ThisLegTransform.position, LContext.ThisLegTransform.position);
        
        collision = hitFromRoot.collider != null;
        collisionNormal = hitFromRoot.normal;
        if (!collision)
        {
            applyWPos = lerpWPos;
            return;
        }
        
        //Move apply pos up to surface
        Vector3 shiftToSurface = Vector3.Project(hitFromRoot.point - lerpWPos, collisionNormal);
        applyWPos = lerpWPos + shiftToSurface; // does not include antiClipRise
        Debug.Log("dis " + (hitFromRoot.point - lerpWPos));
        return;
        
    }
}
