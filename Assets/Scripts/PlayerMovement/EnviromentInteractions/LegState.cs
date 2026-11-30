using UnityEngine;

public abstract class LegState : BaseState<LegStateMachine.ELegState>
{
    //The Side variable of class instance is set as = LContext.Side
    protected LegContext LContext;
    protected EnviromentInteractionContext Co;//shorthand
    protected Vector3 ThisLNormal => LContext.ThisLegNormal;
    protected Vector3 Velocity => Co.Rb.linearVelocity;
    protected Vector3 CurrentNormal;
    protected Vector3 WallCheckRange;


    public LegState(LegContext lContext, LegStateMachine.ELegState stateKey) : base(stateKey)
    {
        LContext = lContext;
        //setup
        Co = LContext.Context;//shorthand
        CurrentNormal = ThisLNormal;
    }

    protected bool CheckInfrontWall(float inFront, out RaycastHit hitFromRoot)
    {
        //Gets walk reference normal
        //Check infront of leg stride for obstacle
        CurrentNormal = ThisLNormal;
        WallCheckRange = PreFlatVelocity() * Co.WallRayVelMult; // current normal velocity
        RaycastHit frontalCheck = Co.PointRaycast(WallCheckRange, LContext.ThisLegTransform.position - CurrentNormal * Co.WallRayLower); // #
        if (frontalCheck.collider != null)
        {
            //wall infront - change normal reference
            RaycastHit angled = new RaycastHit();
            if (LContext.FoundFootNormal)
                angled = AngledWallCheck(inFront, frontalCheck.normal, frontalCheck.point);

            if (angled.collider != null)
                hitFromRoot = angled;
            else
                hitFromRoot = frontalCheck;
            
            CurrentNormal = hitFromRoot.normal;
            return true;
        }
        if (CurrentNormal == Vector3.zero)
        {
            CurrentNormal = Co.RootBodyTransform.up;
        }
        hitFromRoot = default;
        return false;
    }

    private RaycastHit AngledWallCheck(float inFront, Vector3 wallNormal, Vector3 wallPoint) // bend raycast on curve towards wall for smooth transition
    {
        Vector3 dif = LContext.ThisLegTransform.position - wallPoint;
        Quaternion wallRot = Quaternion.FromToRotation(ThisLNormal, dif);
        Vector3 dir = -ThisLNormal + PreFlatVelocity().normalized * inFront;
        float transRatio = CalcTransRatio(wallPoint);
        Vector3 pdir = Vector3.Lerp(dir, wallRot * dir, Mathf.Pow(transRatio, Co.TransRatioMod)).normalized;

        //save dis
        SaveWallDistanceNormal(wallNormal, transRatio);

        float dis = dif.magnitude + 0.2f;
        RaycastHit angledCheck = Co.PointRaycast(pdir * dis, LContext.ThisLegTransform.position - CurrentNormal * Co.WallRayLower);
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
        riseNormal.Normalize();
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
        if (CurrentNormal == Vector3.zero) return Velocity;
        return Vector3.ProjectOnPlane(Velocity, CurrentNormal);
    }

    protected Vector3 FootFlatVelocity()
    {
        return Vector3.ProjectOnPlane(Velocity, ThisLNormal);
    }

    private Vector3 CalculateStepRaycastDirLength()
    {
        // # broken zero

        Vector3 rayDirLength = LContext.RayDirNormal * LContext.WaistToDownDist; //from waist to largest step down distance
        return rayDirLength;
    }

    protected void FindIkStepPosition(float inFront)
    {
        RaycastHit hitFromRoot;
        RaycastHit hitWall;

        LContext.StrideOnTransition = CheckInfrontWall(inFront, out hitWall);
        if (!LContext.StrideOnTransition)
        {
            //Search IK position
            hitFromRoot = Co.PointRaycast(CalculateStepRaycastDirLength(), CalculateStepRaycastPosition(inFront, PreFlatVelocity().normalized));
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
        hitFromRoot = Co.PointRaycast(CalculateResistRaycastDirLength(Co.CResistDirection), LContext.ThisLegTransform.position);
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

    private void FindIkToWalkPosition() // check along the root to tip axis for the ground to step to smoothly
    {
        RaycastHit hitFromRoot;

        Vector3 tipPoint = LContext.FoundFootNormal? LContext.ThisLegPoint : LContext.ThisIkConstraint.data.tip.position;
        Vector3 tipDir = (tipPoint - LContext.ThisLegTransform.position).normalized * LContext.WaistToDownDist;
            
        hitFromRoot = Co.PointRaycast(tipDir, LContext.ThisLegTransform.position);
        //Debug.DrawRay(LContext.ThisLegTransform.position, tipDir,Color.red,1);
        if (hitFromRoot.collider == null)
        {
            LContext.StrideInAir = true;
            LContext.LastStepPos = Vector3.zero;
            //when no hits
            // ledge/air behaviour check #

            return;
        }

        if (!LContext.FoundFootNormal) // Last Scenario for FootNormal
        {
            LContext.SetFootNormal(hitFromRoot);
        }
        LContext.StrideInAir = false;

        HitOffsetDecompose(hitFromRoot);
    }

    private Vector3 CalculateResistRaycastDirLength(Vector3 dir)
    {
        float length = LContext.Side == Co.MainResistSide? Co.FirstLength : Co.SecondLength; // check if this is the main side, select corresponding
        Vector3 hipToWall = Vector3.Project(LContext.LegRootToGround(), ThisLNormal);
        float adjacent = Mathf.Sqrt(length * length - hipToWall.sqrMagnitude); // a^2 = c^2 - b^2
        Vector3 rayDirLength = hipToWall * 1.05f + adjacent * dir;
        //Debug.DrawRay(LContext.ThisLegTransform.position, rayDirLength, Color.blue, 2);
        return rayDirLength;
    }


    protected void SetIkTarget(Vector3 position, Quaternion rotation)
    {
        LContext.LockedPosition = position;
        LContext.LockedRotation = rotation;
    }

    protected void HoldIkTarget()
    {
        LContext.ThisTargetTransform.position = LContext.LockedPosition;
        LContext.ThisTargetTransform.rotation = LContext.LockedRotation * LContext.OriginalFootRot;
    }

    protected void InstantIkTarget()
    {
        HoldIkTarget();
        Co.RigBuild.SyncLayers(); // Push new target position

        Co.RigBuild.graph.Evaluate(0f); // Resolve Ik data
        
    }

    private void HitOffsetDecompose(RaycastHit rayHit)
    {
        //save LastStepPos
        if (LContext.LastStepPos == Vector3.zero)
            LContext.LastStepPos = rayHit.point;
        else
            LContext.LastStepPos = LContext.StepPos; // Step Pos before updating it
        LContext.StepPos = rayHit.point;

        Co.StepNormal[LContext.Side] = rayHit.normal;
        LContext.StepCol = rayHit.collider;
    }
    protected void RefactorActiveRatio()
    {
        //When speed of StepPos slower than velocity, increase activeRatio & vice versa
        Vector3 lastRoute = LContext.LastStepPos - LContext.LastReferencePos;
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
        InstantIkTarget();
        if (Co.Tracking)
        {
            LContext.FindFootNormal(Co.TrackPoint - Co.FootDetectorTrans);
        }

        if (!Co.Tracking || !LContext.FoundFootNormal) // recheck if first rayspherecast zero
        {
            LContext.FindFootNormal(LContext.FindRayDirGeneric());
        }

        FindIkToWalkPosition();
    }

    protected void AirToWalkExitChecks()
    {
        LContext.StrideRotation = Quaternion.FromToRotation(Vector3.up, ThisLNormal) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, Vector3.up));
        LContext.StridePos = LContext.StepPos + CalcAntiClipRise(LContext.StrideRotation, ThisLNormal); // anti clip rise
        
        SetIkTarget(LContext.StridePos, LContext.StrideRotation);
        HoldIkTarget();
        LContext.LastStepPos = Vector3.zero;
        LContext.AirFrontLeg = LegContext.FrontLeg.UNSET;
        Co.Si.WallDistanceNormal = Vector3.zero;
    }

    protected void ResToWalkExitChecks()
    {
        Debug.Log("ResToWalk");
        SetIkTarget(LContext.StridePos, LContext.StrideRotation);
        HoldIkTarget();
        LContext.AirFrontLeg = LegContext.FrontLeg.UNSET;
        Co.Si.WallDistanceNormal = Vector3.zero;
    }

    protected void WalkToAirExitChecks()
    {
        Co.ResetPlayerNormal();
    }
}
