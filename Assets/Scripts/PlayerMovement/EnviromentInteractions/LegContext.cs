using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using Side = EnviromentInteractionContext.EBodySide;

public class LegContext
{
    private LegStateMachine _lsm;
    private Side _side;
    private Side _otherSide;
    private TwoBoneIKConstraint _thisIkConstraint;
    private Transform _thisLegTransform;
    private Transform _thisTargetTransform;
    private float _legLength;
    public LegContext(LegStateMachine lsm, EnviromentInteractionContext context, Side side, Side otherSide)
    {
        _lsm = lsm;
        Context = context;

        _side = side;
        _otherSide = otherSide;
        _thisIkConstraint = Context.LegIkConstraint[Side];
        _thisLegTransform = Context.LegTransform[Side];
        _thisTargetTransform = Context.LegTargetTransform[Side];
        _legLength = CalculatelegLength();
        Context.LegLength = _legLength;
        OriginalFootRot = _thisIkConstraint.data.tip.rotation;
    }
    //read only
    public LegStateMachine Lsm => _lsm;
    public Side Side => _side;
    public Side OtherSide => _otherSide;
    public TwoBoneIKConstraint ThisIkConstraint => _thisIkConstraint;
    public Transform ThisLegTransform => _thisLegTransform;//hip
    public Transform ThisTargetTransform => _thisTargetTransform;
    public Vector3 ThisLegNormal => Context.StrideNormal[Side]; // normal of ground below current foot
    public Vector3 ThisLegPoint {get; private set;} // point of hit below foot
    public Vector3 ThisStepNormal => Context.StepNormal[Side];
    public Quaternion OriginalFootRot {get; private set;}
    public float LegLength => _legLength;
    public float WaistToDownDist => LegLength + Context.MaxStepDownDis; //from waist to largest step down distance

    //Set-able 
    public EnviromentInteractionContext Context {get; private set;}
    public Dictionary<Side, bool> ThisOppositeInvalidState => Context.OppositeInvalidState;
    public Vector3 StepPos; //current estimate final pos
    public Vector3 LastStepPos;
    public Collider StepCol;
    public Vector3 StridePos; //lerped position based on pos body og vs current / fwd stride
    public Quaternion StrideRotation;
    public Vector3 ReferencePos; //body position at stride start - Modified around body by RotationAdjust
    public Vector3 LastReferencePos;
    public Vector3 StartPos; //foot position at stride start
    public Vector3 StartNormal; //foot position at stride start
    public Vector3 RayDirNormal; //direction used for raycast check step position, blend between currentNormal and root.up
    public bool FoundFootNormal;
    public bool StrideInAir;
    public bool StrideOnTransition;
    public Vector3 LockedPosition; //target postion on current frame
    public Quaternion LockedRotation;
    public enum FrontLeg
    {
        TRUE,
        FLASE,
        UNSET
    }
    public FrontLeg AirFrontLeg;
    public Vector3 LocalAirPos; //Position of target while in air that tracks body
    public Vector3 OGLocalAirPos;

    public float ActiveRatio;

    private float CalculatelegLength()
    {
        float total;
        total = (ThisLegTransform.position - ThisIkConstraint.data.mid.position).magnitude;
        total += (ThisIkConstraint.data.mid.position - ThisIkConstraint.data.tip.position).magnitude;
        return total;
    }

    public void FindFootNormal(Vector3 RayDir) // make sure to run InstantIkTarget() before using ThisIkConstraint.data.tip.position
    {
        RaycastHit temp = Context.PointRaycast(WaistToDownDist * RayDir.normalized, ThisIkConstraint.data.tip.position);
        if (temp.normal == Vector3.zero) // redo if fail
            temp = Context.PointSpherecast(WaistToDownDist * RayDir.normalized, ThisIkConstraint.data.tip.position, Context.FootNormalSphereRad);
        
        FoundFootNormal = temp.normal != Vector3.zero;
        if (FoundFootNormal)
        { // if foot raycast hit, set vars
            Context.StrideNormal[Side] = temp.normal;
            ThisLegPoint = temp.point;
        } // use previous if still fail

        RayDirNormal = -BlendBoolNormal(Context.StrideNormal[Side], Context.RootBodyTransform.up); // Used mainly in FindIkStepPosition as Raycast from StepRaycastPosition
    }

    public void SetFootNormal(RaycastHit hit)
    {
        Context.StrideNormal[Side] = hit.normal; // zero if still no hit
        ThisLegPoint = hit.point; // zero if still no hit
        RayDirNormal = -BlendBoolNormal(hit.normal, Context.RootBodyTransform.up); // Used mainly in FindIkStepPosition as Raycast from StepRaycastPosition
    }

    public Vector3 FindRayDirGeneric()
    {
        return -Context.RootBodyTransform.up - Context.Cm.SurfaceNormal * 2;
    }

    public Vector3 BlendBoolNormal(Vector3 from, Vector3 to)
    {
        float blendMod;
        if (Context.Si.CurrentMState == MovementStateInterface.EMovementState.wallrunningup)
            blendMod = Context.RayUpWallFac;
        else if (Context.Si.CurrentMState == MovementStateInterface.EMovementState.wallrunning)
            blendMod = Context.RayHorWallFac;
        else if (Context.Si.CurrentMState == MovementStateInterface.EMovementState.wallrunningdown)
            blendMod = Context.RayDwnWallFac;
        else
            blendMod = Context.RayNormalFac;
        return BlendDotPowVec(from, to, blendMod);
    }

    public Vector3 BlendDotPowVec(Vector3 from, Vector3 to, float pow)
    {
        float blend = (Vector3.Dot(from, to) + 1) / 2; // up & normal: oppose 0 - 1 align
        blend = Mathf.Pow(blend, pow); // lower pow value -> bias towards "to"
        return Vector3.Lerp(from, to, blend).normalized;
    }

    public Vector3 LegRootToGround()
    {
        //displacement between direct tracking pos below hips and hips
        RaycastHit temp = Context.PointRaycast(WaistToDownDist * RayDirNormal, ThisLegTransform.position);
        Vector3 tempDif = temp.point - ThisLegTransform.position;
        return tempDif;
    }

    public Vector3 PointOnGround(Vector3 point)
    {
        Vector3 pGround = point + Vector3.Project(ThisLegPoint - point, ThisLegNormal); // zero if no hit
        return pGround;
    }   

    public float DistanceToCenterFlat(Vector3 center, Vector3 reference)
    {
        //when center behind is negative, infront positive
        Vector3 velNormal = Vector3.ProjectOnPlane(Context.Rb.linearVelocity + Context.RootBodyTransform.forward * 0.1f, ThisLegNormal).normalized;
        Vector3 distance = center - reference;
        Vector3 flatDis = Vector3.ProjectOnPlane(distance, ThisLegNormal);
        float sign = Vector3.Dot(velNormal, Vector3.Project(distance.normalized,velNormal).normalized);
        return flatDis.magnitude * sign;
    }

    public float DistanceToCenterProjected(Vector3 center, Vector3 reference, Vector3 step) // used when in step
    {
        Vector3 displace = PointOnGround(center) - reference;
        Vector3 route = step - reference;
        Vector3 projectDis = Vector3.Project(displace, route);
        return projectDis.magnitude;
    }
    
    public Vector3 TranslateAdjustOnNormal(Vector3 point, float mult) // mult 0 - 1
    {
        if (mult <= 0.01f) return point;
        // translate foot tip pos to equivalent point on floor that simulates realistic gravitational stabilize on slopes
        Vector3 rootToground = LegRootToGround();
        float targetMag = Mathf.Cos(Vector3.Angle(rootToground, -ThisLegNormal) * Mathf.Deg2Rad) * rootToground.magnitude; // a = cos() * h
        Vector3 hitToTarget = -targetMag * ThisLegNormal - rootToground; // calc translation along ground plane
        return point + hitToTarget * mult; // apply translation
    }

    public void RotationAdjust()
    {
        LastReferencePos = ReferencePos;
        // move the set reference positions for start of stride when turning camera to remain behind camera
        Quaternion adjustRot = Quaternion.FromToRotation(Vector3.ProjectOnPlane(Context.LastRootDir, StartNormal), Vector3.ProjectOnPlane(Context.RootBodyTransform.forward, StartNormal));
        ReferencePos = RotateAroundPoint(ReferencePos, Context.RootBodyTransform.position, adjustRot);
        StartPos = RotateAroundPoint(StartPos, Context.RootBodyTransform.position, adjustRot);
    }

    public Vector3 RotateAroundPoint(Vector3 point, Vector3 pivot, Quaternion rotation)
    {
        Vector3 direction = point - pivot; 
        Vector3 rotatedDirection = rotation * direction; 
    
        return pivot + rotatedDirection; 
    }
    
}
