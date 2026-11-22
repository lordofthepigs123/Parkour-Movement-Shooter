using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class EnviromentInteractionContext
{
    public enum EBodySide
    {
        LEFT,
        RIGHT
    }

    [Header("Specialized state machine control")]
    private EnviromentInteractionSettings _settings;
    private EnviromentInteractionStateMachine _eism;

    private Dictionary<EBodySide, TwoBoneIKConstraint> _legIkConstraint = new Dictionary<EBodySide, TwoBoneIKConstraint>();
    private Dictionary<EBodySide, TwoBoneIKConstraint> _armIkConstraint = new Dictionary<EBodySide, TwoBoneIKConstraint>();
    private Dictionary<EBodySide, Transform> _legTransform = new Dictionary<EBodySide, Transform>();    
    private Dictionary<EBodySide, Transform> _legTargetTransform = new Dictionary<EBodySide, Transform>();
    private Dictionary<EBodySide, Transform> _footTransform = new Dictionary<EBodySide, Transform>();
    private Dictionary<EBodySide, Transform> _armTargetTransform = new Dictionary<EBodySide, Transform>();

    //constructor
    public EnviromentInteractionContext(EnviromentInteractionStateMachine eism, EnviromentInteractionSettings settings)
    {
        _settings = settings;
        _eism = eism;

        //hips
        OriginalHipPos = settings.HipsConstraint.data.sourceObjects[0].transform.localPosition;
        OriginalHipRot = settings.HipsConstraint.data.constrainedObject.localRotation;

        //legs
        _legIkConstraint.Add(EBodySide.LEFT, settings.LeftLegIkConstraint);
        _legIkConstraint.Add(EBodySide.RIGHT, settings.RightLegIkConstraint);
        
        _legTransform.Add(EBodySide.LEFT, settings.LeftLegIkConstraint.data.root.transform);
        _legTransform.Add(EBodySide.RIGHT, settings.RightLegIkConstraint.data.root.transform);
        _legTargetTransform.Add(EBodySide.LEFT, settings.LeftLegIkConstraint.data.target.transform);
        _legTargetTransform.Add(EBodySide.RIGHT, settings.RightLegIkConstraint.data.target.transform);
        _footTransform.Add(EBodySide.LEFT, settings.LeftLegIkConstraint.data.tip.transform);
        _footTransform.Add(EBodySide.RIGHT, settings.RightLegIkConstraint.data.tip.transform);

        OppositeInvalidState.Add(EBodySide.LEFT, false);
        OppositeInvalidState.Add(EBodySide.RIGHT, false);
        StepNormal.Add(EBodySide.LEFT, Vector3.zero);
        StepNormal.Add(EBodySide.RIGHT, Vector3.zero);
        StaticNormal.Add(EBodySide.LEFT, Vector3.zero);
        StaticNormal.Add(EBodySide.RIGHT, Vector3.zero);
        StrideNormal.Add(EBodySide.LEFT, Vector3.zero);
        StrideNormal.Add(EBodySide.RIGHT, Vector3.zero);

        LocalDesiStore.Add(EBodySide.LEFT, Vector3.zero);
        LocalDesiStore.Add(EBodySide.RIGHT, Vector3.zero);

        LocalDesiComplete.Add(EBodySide.LEFT, false);
        LocalDesiComplete.Add(EBodySide.RIGHT, false);

        WallDistanceNormal.Add(EBodySide.LEFT, Vector3.zero);
        WallDistanceNormal.Add(EBodySide.RIGHT, Vector3.zero);

        LastStepDir = EStepDir.FORWARD;//Default
        ResOverride = true;

        //arms
        _armIkConstraint.Add(EBodySide.LEFT, settings.LeftArmIkConstraint);
        _armIkConstraint.Add(EBodySide.RIGHT, settings.RightArmIkConstraint);
        _armTargetTransform.Add(EBodySide.LEFT, settings.LeftArmIkConstraint.data.target.transform);
        _armTargetTransform.Add(EBodySide.RIGHT, settings.RightArmIkConstraint.data.target.transform);
    }

    // Read - only Propertise
    public EnviromentInteractionStateMachine Eism => _eism;
    public Dictionary<EBodySide, TwoBoneIKConstraint> LegIkConstraint => _legIkConstraint;
    public Dictionary<EBodySide, TwoBoneIKConstraint> ArmIkConstraint => _armIkConstraint;
    public Dictionary<EBodySide, Transform> LegTransform => _legTransform;//hip
    public Dictionary<EBodySide, Transform> LegTargetTransform => _legTargetTransform;
    public Dictionary<EBodySide, Transform> FootTransform => _footTransform;
    public Dictionary<EBodySide, Transform> ArmTargetTransform => _armTargetTransform;
    //public Dictionary<EBodySide, Func<Vector3>> TrackPoint = new Dictionary<EBodySide, Func<Vector3>>();
    public RigBuilder RigBuild => _settings.RigBuild;
    public MultiPositionConstraint HipsConstraint => _settings.HipsConstraint;
    public Transform FwdAirSearchReference => _settings.FwdAirSearchReference;
    public Transform BwdAirSearchReference => _settings.BwdAirSearchReference;
    public Rigidbody Rb => _settings.Rb;
    public Collider RootCollider => _settings.RootCollider;
    public Transform RootBodyTransform => _settings.RootBodyTransform;
    public MainRagdollHandeler Mr => _settings.Mr;
    public PlayerColliderManager Cm => Mr.cm;
    public PlayerStateMachine Sm => Mr.sm;
    public LayerMask GroundLayer => _settings.GroundLayer;
    public AnimationCurve StrideBACCurve => _settings.StrideBACCurve;
    public AnimationCurve StrideFWDCurve => _settings.StrideFWDCurve;
    public AnimationCurve StrideVelToDisCurve => _settings.StrideVelToDisCurve;
    public AnimationCurve FootLiftCurve => _settings.FootLiftCurve;
    public AnimationCurve TranslateAdjCurve => _settings.TranslateAdjCurve;
    public float MaxVelocityMod => _settings.MaxVelocityMod;
    public float MaxStepDownDis => _settings.MaxStepDownDis;
    public float WallRayLower => _settings.WallRayLower;
    public float WallRayVelMult => _settings.WallRayVelMult;
    public float TransRatioMod => _settings.TransRatioMod;
    public float WallStrideRatioMod => _settings.WallStrideRatioMod;
    public float ResetDur => _settings.ResetDur;
    public float ResetDurMod => _settings.ResetDurMod;
    public float IkEnterDur => _settings.IkEnterDur;
    public float IkExitDur => _settings.IkExitDur;
    public float MinCompleteRatio => _settings.MinCompleteRatio; // displacement before foot locks to postion and exits step
    public AnimationCurve StrideCurve => _settings.StrideCurve;
    public AnimationCurve FootRotCurve => _settings.FootRotCurve;
    public AnimationCurve StrideHeightCurve => _settings.StrideHeightCurve;
    public float MinCenterDisplacement => _settings.MinCenterDisplacement; // displacement before start move - should be Greater than MinActivePointDistance
    public float MaxReverseSpeed => _settings.MaxReverseSpeed;
    public float SpeedLimiterThreshold => _settings.SpeedLimiterThreshold;
    public float StepDirThresholdBuf => _settings.StepDirThresholdBuf;
    public float SmoothNormalMult => _settings.SmoothNormalMult;
    public AnimationCurve HipDisToHeight => _settings.HipDisToHeight;
    public float HipBounceSmooth => _settings.HipBounceSmooth;
    public float HipPosSmooth => _settings.HipPosSmooth;
    public float HipLerpSmooth => _settings.HipLerpSmooth;
    public float StrechGive => _settings.StrechGive;
    public float BackRunDivisor => _settings.BackRunDivisor;
    public float MaxAngleChange => _settings.MaxAngleChange;
    public float BreakMult => _settings.BreakMult;
    public float RayNormalFac => _settings.RayNormalFac;
    public float RayUpWallFac => _settings.RayUpWallFac;
    public float RayHorWallFac => _settings.RayHorWallFac;
    public float RayDwnWallFac => _settings.RayDwnWallFac;
    public float FootNormalSphereRad => _settings.FootNormalSphereRad;
    public float SlopeLowerMax => _settings.SlopeLowerMax;
    public Vector3 FootRadius => _settings.FootRadius;
    public float FirstLength => _settings.FirstLength;
    public float SecondLength => _settings.SecondLength;
    public float FootSpdMult => _settings.FootSpdMult;
    public float OverrideAngle => _settings.OverrideAngle;
    public float ResBuffer => _settings.ResBuffer;
    public FootDetectManager Fd => _settings.Fd;
    public Vector3 FootDetectorTrans => Fd.Detector.position;
    public Vector3 TrackPoint => Fd.TrackPoint;
    public float TrackDot => Fd.TrackDot;
    public bool Tracking => Fd.Tracking;
    public AnimationCurve AirPosLerpCurve => _settings.AirPosLerpCurve;
    public AnimationCurve AirDisLegExtendCurve => _settings.AirDisLegExtendCurve;
    public float TimeCap => _settings.TimeCap;
    public float TimeDisRatio => _settings.TimeDisRatio;
    public float UnAproachMult => _settings.UnAproachMult;
    public float AirRotLerpMult => _settings.AirRotLerpMult;
    public float AirHipMaxRepelDis => _settings.AirHipMaxRepelDis;
    public float AirHipRepelMult => _settings.AirHipRepelMult;
    public float AirTipMaxRepelDis => _settings.AirTipMaxRepelDis;
    public float AirTipRepelMult => _settings.AirTipRepelMult;
    public float PosLerpSpeedMod => _settings.PosLerpSpeedMod;
    public float MaxHipFlexVert => _settings.MaxHipFlexVert;
    public float MaxHipFlexOff => _settings.MaxHipFlexOff;
    public float HipFlexMod => _settings.HipFlexMod;
    public float ClipRiseMult => _settings.ClipRiseMult;
    public RangedHandler Rh => _settings.Rh;
    public MeleeHandler Mh => _settings.Mh; 
    //
    public event Action OnBothUpdated;
    //Set-able variables
    public Dictionary<EBodySide, bool> OppositeInvalidState = new Dictionary<EBodySide, bool>();
    public Dictionary<EBodySide, Vector3> StepNormal = new Dictionary<EBodySide, Vector3>(); // active normal of predicted step pos
    public Dictionary<EBodySide, Vector3> StaticNormal = new Dictionary<EBodySide, Vector3>(); // non zero when foot is locked on ground
    public Dictionary<EBodySide, Vector3> StrideNormal = new Dictionary<EBodySide, Vector3>(); // active normal of ray normal under foot
    public Dictionary<EBodySide, Vector3> LocalDesiStore = new Dictionary<EBodySide, Vector3>(); // air aproach state intermediary position before modfications
    public Dictionary<EBodySide, bool> LocalDesiComplete = new Dictionary<EBodySide, bool>();
    public Dictionary<EBodySide, Vector3> WallDistanceNormal = new Dictionary<EBodySide, Vector3>();
    public enum EStepDir {FORWARD, BACKWARD}
    public Vector3 InstantPlayerNormal {get; private set;}
    public Vector3 SmoothPlayerNormal {get; private set;}
    public Vector3 OriginalHipPos {get; private set;} // local
    public Quaternion OriginalHipRot {get; private set;}
    public float LegLength;
    public float SpeedStrideRatio {get; private set;}
    public float FrontalStride {get; private set;}
    public float BackStride {get; private set;}
    public float ToMoveDisStride {get; private set;}
    public float FootLiftMult {get; private set;}
    public float TranslateMult {get; private set;}
    public Vector3 LastRootDir {get; private set;}
    public EStepDir LastStepDir;
    public EBodySide LastStepSide;
    public Vector3 HipPos; // local
    public Vector3 HipNormal;
    public float LastDif;
    public Vector3 LerpOffset;
    public Vector3 AccelOffset;
    public Vector3 BounceOffset;
    public Vector3 LockedHipPosition; //target local postion on current frame
    public Quaternion LockedHipRotation;
    public Vector3 CResistDirection => Mr.ResistDirection;
    public EBodySide MainResistSide {get; private set;}
    public bool ResOverride {get; private set;}

    public void GetPlayerNormal()
    {
        Vector3 normal1 = StaticNormal[EBodySide.LEFT];
        Vector3 normal2 = StaticNormal[EBodySide.RIGHT];
        Vector3 sum = Vector3.zero;
        if (normal1.magnitude == 0)
            normal1 = StepNormal[EBodySide.LEFT];
        if (normal2.magnitude == 0)
            normal2 = StepNormal[EBodySide.RIGHT];
        //average both foot normals
        sum += (normal1 + normal2).normalized;
        InstantPlayerNormal = sum; // ZERO is airborne

        //calc lerping
        if (InstantPlayerNormal.magnitude == 0)
            SmoothPlayerNormal = Vector3.zero;
        else
            SmoothPlayerNormal = Vector3.Lerp(SmoothPlayerNormal, InstantPlayerNormal, SmoothNormalMult * Time.deltaTime).normalized;
    }

    public void ResetPlayerNormal()
    {
        InstantPlayerNormal = Vector3.zero;
        SmoothPlayerNormal = Vector3.zero;
    }

    public Vector3 StrFlat(Vector3 vec)
    {
        Vector3 netNormal = StrideNormal[EBodySide.LEFT] + StrideNormal[EBodySide.RIGHT];
        if (netNormal.magnitude > 0)
            return Vector3.ProjectOnPlane(vec, netNormal);
        return vec;
    }

    public RaycastHit PointRaycast(Vector3 checkDirLength, Vector3 checkPosition) //single foot ray check
    {
        RaycastHit pointHit;
        Physics.Raycast(checkPosition, checkDirLength, out pointHit, checkDirLength.magnitude, GroundLayer);
        return pointHit;
    }

    public RaycastHit PointSpherecast(Vector3 checkDirLength, Vector3 checkPosition, float radius) //single foot ray check
    {
        RaycastHit pointHit;
        Physics.SphereCast(checkPosition, radius, checkDirLength, out pointHit, checkDirLength.magnitude, GroundLayer);
        return pointHit;
    }

    public void CalculateStride()
    {
        SpeedStrideRatio = Mathf.Clamp(StrFlat(Rb.linearVelocity).magnitude / MaxVelocityMod, 0, 1);
        //as speed increases overall stride length increase
        //but frontal(infront of player) stride decreases
        FrontalStride = StrideFWDCurve.Evaluate(SpeedStrideRatio);
        //and back(bahind player) stride increases
        BackStride = StrideBACCurve.Evaluate(SpeedStrideRatio);
        ToMoveDisStride = StrideVelToDisCurve.Evaluate(SpeedStrideRatio);
        FootLiftMult = FootLiftCurve.Evaluate(SpeedStrideRatio);
        TranslateMult = TranslateAdjCurve.Evaluate(SpeedStrideRatio);
    }

    public void SaveLastRootDir()
    {
        LastRootDir = RootBodyTransform.forward;
    }

    public void UpdateWallDistanceNormal()
    {
        Vector3 wdn_l = WallDistanceNormal[EBodySide.LEFT];
        Vector3 wdn_r = WallDistanceNormal[EBodySide.RIGHT];
        Vector3 sum;
        
        if (wdn_l.magnitude == 0)
            sum = wdn_r;
        else if (wdn_r.magnitude == 0)
            sum = wdn_l;
        else
            sum = (wdn_l + wdn_r) / 2;
        Mr.WallDistanceNormal = sum; // seter

        //Update
        WallDistanceNormal[EBodySide.LEFT] = Vector3.zero;
        WallDistanceNormal[EBodySide.RIGHT] = Vector3.zero;
    }

    public void CalcResistVars()
    {
        Mr.ResistDirection = StrFlat(Rb.linearVelocity - RootBodyTransform.up * 0.5f).normalized;

        //asign sides by rotating dir 90 around wallNormal and compare against up
        Vector3 rotDir = Quaternion.AngleAxis(90, SmoothPlayerNormal) * CResistDirection;
        float tempAng = Vector3.Angle(rotDir, Vector3.up) - 90; // -90 - 90

        float switchAngle = OverrideAngle + (ResOverride? 1 : -1) * ResBuffer;
        if (Mathf.Abs(tempAng) < switchAngle)
        {
            ResOverride = true;
            MainResistSide = EBodySide.RIGHT;
        }
        else
        {
            ResOverride = false;
            MainResistSide = tempAng < 0? EBodySide.RIGHT : EBodySide.LEFT;
        }
    }
    public void ClipCast(Vector3 toWPos, Vector3 fromWPos, out Vector3 applyWPos, out bool collision, out Vector3 collisionNormal, Vector3 offsetTo = default)
    {
        RaycastHit hitFromRoot = PointRaycast(toWPos + offsetTo - fromWPos, fromWPos);
        
        collision = hitFromRoot.collider != null;
        collisionNormal = hitFromRoot.normal;
        if (!collision)
        {
            applyWPos = toWPos;
            return;
        }
        
        //Move apply pos up to surface
        Vector3 shiftToSurface = Vector3.Project(hitFromRoot.point - toWPos, collisionNormal);
        applyWPos = toWPos + shiftToSurface; // does not include antiClipRise
        //Debug.Log("dis " + (hitFromRoot.point - lerpWPos));
        return;
    }

    public void CheckBothUpdated()
    {
        if (LocalDesiComplete[EBodySide.LEFT] && LocalDesiComplete[EBodySide.RIGHT])
        {
            LocalDesiComplete[EBodySide.LEFT] = false;
            LocalDesiComplete[EBodySide.RIGHT] = false;
            OnBothUpdated.Invoke();
        }
    }
}
