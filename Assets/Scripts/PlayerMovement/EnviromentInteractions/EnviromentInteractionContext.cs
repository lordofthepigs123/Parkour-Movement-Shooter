using System.Collections.Generic;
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
    private Dictionary<EBodySide, TwoBoneIKConstraint> _legIkConstraint = new Dictionary<EBodySide, TwoBoneIKConstraint>();
    private Dictionary<EBodySide, TwoBoneIKConstraint> _armIkConstraint = new Dictionary<EBodySide, TwoBoneIKConstraint>();
    private Dictionary<EBodySide, Transform> _legTransform = new Dictionary<EBodySide, Transform>();    
    private Dictionary<EBodySide, Transform> _legTargetTransform = new Dictionary<EBodySide, Transform>();
    private Dictionary<EBodySide, Transform> _footTransform = new Dictionary<EBodySide, Transform>();
    private Dictionary<EBodySide, Transform> _armTargetTransform = new Dictionary<EBodySide, Transform>();
    private MultiPositionConstraint _hipsConstraint;
    private EnviromentInteractionStateMachine _eism;
    private Transform _fwdAirSearchReference;
    private Transform _bwdAirSearchReference;
    private Rigidbody _rb;
    private Collider _rootCollider;
    private Transform _rootTransform;
    private MainRagdollHandeler _mr;
    private AnimationCurve _strideBACCurve;
    private AnimationCurve _strideFWDCurve;
    private AnimationCurve _strideVelToDisCurve;
    private AnimationCurve _footLiftCurve;
    private AnimationCurve _translateAdjCurve;
    private float _maxVelocityMod;
    private float _maxStepDownDis;
    private float _wallRayLower;
    private float _wallRayVelMult;
    private float _transRatioMod;
    private float _wallStrideRatioMod;
    private float _resetDur;
    private float _resetDurMod;
    private float _ikEnterDur;
    private float _ikExitDur;
    private float _minCompleteRatio;
    private LayerMask _groundLayer;
    private AnimationCurve _strideCurve;
    private AnimationCurve _footRotCurve;
    private AnimationCurve _strideHeightCurve;
    private float _minCenterDisplacement;
    private float _maxReverseSpeed;
    private float _speedLimiterThreshold;
    private float _stepDirThresholdBuf;
    private float _smoothNormalMult;
    private AnimationCurve _hipDisToHeight;
    private float _hipBounceSmooth;
    private float _hipPosSmooth;
    private float _hipLerpSmooth;
    private float _strechGive;
    private float _backRunDivisor;
    private float _maxAngleChange;
    private float _breakMult;
    private float _rayNormalFac;
    private float _rayUpWallFac;
    private float _rayHorWallFac;
    private float _rayDwnWallFac;
    private float _slopeLowerMax;
    private Vector3 _footRadius;
    private float _firstLength;
    private float _secondLength;
    private float _footSpdMult;
    private float _overrideAngle;
    private float  _resBuffer;
    private FootDetectManager _fd;
    private AnimationCurve _airPosLerpCurve;
    private AnimationCurve _airDisLegExtendCurve;
    private float _timeCap;
    private float _timeDisRatio;
    private float _unAproachMult;
    private float _airRotLerpMult;
    private float _airHipMaxRepelDis;
    private float _airHipRepelMult;
    private float _airTipMaxRepelDis;
    private float _airTipRepelMult;
    private float _posLerpSpeedMod;
    private float _maxHipFlexVert;
    private float _maxHipFlexOff;
    private float _hipFlexMod;

    private RangedHandler _rh;
    private MeleeHandler _mh;

    //constructor
    public EnviromentInteractionContext(EnviromentInteractionStateMachine eism, MultiPositionConstraint hipsConstraint, TwoBoneIKConstraint leftLegIkConstraint, 
    TwoBoneIKConstraint rightLegIkConstraint, TwoBoneIKConstraint leftArmIkConstraint, TwoBoneIKConstraint rightArmIkConstraint, Transform fwdAirSearchReference, 
    Transform bwdAirSearchReference, Rigidbody rb, Collider rootCollider, Transform rootTransform, MainRagdollHandeler mr, LayerMask groundLayer, AnimationCurve strideBACCurve, 
    AnimationCurve strideFWDCurve, AnimationCurve strideVelToDisCurve, AnimationCurve footLiftCurve, AnimationCurve translateAdjCurve, float maxVelocityMod, float maxStepDownDis, 
    float wallRayLower, float wallRayVelMult, float transRatioMod, float wallStrideRatioMod, float resetDur, float resetDurMod, float ikEnterDur, float ikExitDur, 
    float minCompleteRatio, AnimationCurve strideCurve, AnimationCurve footRotCurve, AnimationCurve strideHeightCurve, float minCenterDisplacement, float maxReverseSpeed, 
    float speedLimiterThreshold, float stepDirThresholdBuf, float smoothNormalMult, AnimationCurve hipDisToHeight, float hipBounceSmooth, float hipPosSmooth, 
    float hipLerpSmooth, float strechGive, float backRunDivisor, float maxAngleChange, float breakMult, float rayNormalFac, float rayUpWallFac, float rayHorWallFac, 
    float rayDwnWallFac, float slopeLowerMax, Vector3 footRadius, float firstLength, float secondLength, float footSpdMult, float overrideAngle, float resBuffer, 
    FootDetectManager fd, AnimationCurve airPosLerpCurve, AnimationCurve airDisLegExtendCurve, float timeCap, float timeDisRatio, float unAproachMult, float airRotLerpMult, 
    float airHipMaxRepelDis, float airHipRepelMult, float airTipMaxRepelDis, float airTipRepelMult, float posLerpSpeedMod,
    float maxHipFlexVert, float maxHipFlexOff, float hipFlexMod, RangedHandler rh, MeleeHandler mh)
    {
        _eism = eism;
        _rb = rb;
        _rootCollider = rootCollider;
        _rootTransform = rootTransform;
        _mr = mr;
        _groundLayer = groundLayer;
        _strideBACCurve = strideBACCurve;
        _strideFWDCurve = strideFWDCurve;
        _strideVelToDisCurve = strideVelToDisCurve;
        _footLiftCurve = footLiftCurve;
        _translateAdjCurve = translateAdjCurve;
        _maxVelocityMod = maxVelocityMod;
        _maxStepDownDis = maxStepDownDis;
        _wallRayLower = wallRayLower;
        _wallRayVelMult = wallRayVelMult;
        _transRatioMod = transRatioMod;
        _wallStrideRatioMod = wallStrideRatioMod;
        _resetDur = resetDur;
        _resetDurMod = resetDurMod;
        _ikEnterDur = ikEnterDur;
        _ikExitDur = ikExitDur;
        _minCompleteRatio = minCompleteRatio;
        _strideCurve = strideCurve;
        _footRotCurve = footRotCurve;
        _strideHeightCurve = strideHeightCurve;
        _minCenterDisplacement = minCenterDisplacement;
        _maxReverseSpeed = maxReverseSpeed;
        _speedLimiterThreshold = speedLimiterThreshold;
        _stepDirThresholdBuf = stepDirThresholdBuf;
        _smoothNormalMult = smoothNormalMult;
        _hipDisToHeight = hipDisToHeight;
        _hipBounceSmooth = hipBounceSmooth;
        _hipPosSmooth = hipPosSmooth;
        _hipLerpSmooth = hipLerpSmooth;
        _strechGive = strechGive;
        _backRunDivisor = backRunDivisor;
        _maxAngleChange = maxAngleChange;
        _breakMult = breakMult;
        _rayNormalFac = rayNormalFac;
        _rayUpWallFac = rayUpWallFac;
        _rayHorWallFac = rayHorWallFac;
        _rayDwnWallFac = rayDwnWallFac;
        _slopeLowerMax = slopeLowerMax;
        _footRadius = footRadius;
        _firstLength = firstLength;
        _secondLength = secondLength;
        _footSpdMult = footSpdMult;
        _overrideAngle = overrideAngle;
        _resBuffer = resBuffer;
        _fd = fd;
        _airPosLerpCurve = airPosLerpCurve;
        _airDisLegExtendCurve = airDisLegExtendCurve;
        _timeCap = timeCap;
        _timeDisRatio = timeDisRatio;
        _unAproachMult = unAproachMult;
        _airRotLerpMult = airRotLerpMult;
        _airHipMaxRepelDis = airHipMaxRepelDis;
        _airHipRepelMult = airHipRepelMult;
        _airTipMaxRepelDis = airTipMaxRepelDis;
        _airTipRepelMult = airTipRepelMult;
        _posLerpSpeedMod = posLerpSpeedMod;
        _maxHipFlexVert = maxHipFlexVert;
        _maxHipFlexOff = maxHipFlexOff;
        _hipFlexMod = hipFlexMod;

        _rh = rh;
        _mh = mh;

        //hips
        _hipsConstraint = hipsConstraint;
        OriginalHipPos = _hipsConstraint.data.sourceObjects[0].transform.localPosition;
        OriginalHipRot = _hipsConstraint.data.constrainedObject.localRotation;

        //legs
        _legIkConstraint.Add(EBodySide.LEFT, leftLegIkConstraint);
        _legIkConstraint.Add(EBodySide.RIGHT, rightLegIkConstraint);
        
        _legTransform.Add(EBodySide.LEFT, leftLegIkConstraint.data.root.transform);
        _legTransform.Add(EBodySide.RIGHT, rightLegIkConstraint.data.root.transform);
        _legTargetTransform.Add(EBodySide.LEFT, leftLegIkConstraint.data.target.transform);
        _legTargetTransform.Add(EBodySide.RIGHT, rightLegIkConstraint.data.target.transform);
        _footTransform.Add(EBodySide.LEFT, leftLegIkConstraint.data.tip.transform);
        _footTransform.Add(EBodySide.RIGHT, rightLegIkConstraint.data.tip.transform);

        OppositeInvalidState.Add(EBodySide.LEFT, false);
        OppositeInvalidState.Add(EBodySide.RIGHT, false);
        StepNormal.Add(EBodySide.LEFT, Vector3.zero);
        StepNormal.Add(EBodySide.RIGHT, Vector3.zero);
        StaticNormal.Add(EBodySide.LEFT, Vector3.zero);
        StaticNormal.Add(EBodySide.RIGHT, Vector3.zero);
        StrideNormal.Add(EBodySide.LEFT, Vector3.zero);
        StrideNormal.Add(EBodySide.RIGHT, Vector3.zero);

        _fwdAirSearchReference = fwdAirSearchReference;
        _bwdAirSearchReference = bwdAirSearchReference;

        LocalDesiStore.Add(EBodySide.LEFT, Vector3.zero);
        LocalDesiStore.Add(EBodySide.RIGHT, Vector3.zero);

        WallDistanceNormal.Add(EBodySide.LEFT, Vector3.zero);
        WallDistanceNormal.Add(EBodySide.RIGHT, Vector3.zero);
        
        //TrackPoint.Add(EBodySide.LEFT, () => Fd.Left_trackPoint);
        //TrackPoint.Add(EBodySide.RIGHT, () => Fd.Right_trackPoint);

        LastStepDir = EStepDir.FORWARD;//Default
        ResOverride = true;

        //arms
        _armIkConstraint.Add(EBodySide.LEFT, leftArmIkConstraint);
        _armIkConstraint.Add(EBodySide.RIGHT, rightArmIkConstraint);
        _armTargetTransform.Add(EBodySide.LEFT, leftArmIkConstraint.data.target.transform);
        _armTargetTransform.Add(EBodySide.RIGHT, rightArmIkConstraint.data.target.transform);
    }

    // Read - only Propertise
    public Dictionary<EBodySide, TwoBoneIKConstraint> LegIkConstraint => _legIkConstraint;
    public Dictionary<EBodySide, TwoBoneIKConstraint> ArmIkConstraint => _armIkConstraint;
    public Dictionary<EBodySide, Transform> LegTransform => _legTransform;//hip
    public Dictionary<EBodySide, Transform> LegTargetTransform => _legTargetTransform;
    public Dictionary<EBodySide, Transform> FootTransform => _footTransform;
    public Dictionary<EBodySide, Transform> ArmTargetTransform => _armTargetTransform;
    //public Dictionary<EBodySide, Func<Vector3>> TrackPoint = new Dictionary<EBodySide, Func<Vector3>>();
    public MultiPositionConstraint HipsConstraint => _hipsConstraint;
    public EnviromentInteractionStateMachine Eism => _eism;
    public Transform FwdAirSearchReference => _fwdAirSearchReference;
    public Transform BwdAirSearchReference => _bwdAirSearchReference;
    public Rigidbody Rb => _rb;
    public Collider RootCollider => _rootCollider;
    public Transform RootTransform => _rootTransform;
    public MainRagdollHandeler Mr => _mr;
    public PlayerColliderManager Cm => _mr.cm;
    public PlayerStateMachine Sm => _mr.sm;
    public LayerMask GroundLayer => _groundLayer;
    public AnimationCurve StrideBACCurve => _strideBACCurve;
    public AnimationCurve StrideFWDCurve => _strideFWDCurve;
    public AnimationCurve StrideVelToDisCurve => _strideVelToDisCurve;
    public AnimationCurve FootLiftCurve => _footLiftCurve;
    public AnimationCurve TranslateAdjCurve => _translateAdjCurve;
    public float MaxVelocityMod => _maxVelocityMod;
    public float MaxStepDownDis => _maxStepDownDis;
    public float WallRayLower => _wallRayLower;
    public float WallRayVelMult => _wallRayVelMult;
    public float TransRatioMod => _transRatioMod;
    public float WallStrideRatioMod => _wallStrideRatioMod;
    public float ResetDur => _resetDur;
    public float ResetDurMod => _resetDurMod;
    public float IkEnterDur => _ikEnterDur;
    public float IkExitDur => _ikExitDur;
    public float MinCompleteRatio => _minCompleteRatio; // displacement before foot locks to postion and exits step
    public AnimationCurve StrideCurve => _strideCurve;
    public AnimationCurve FootRotCurve => _footRotCurve;
    public AnimationCurve StrideHeightCurve => _strideHeightCurve;
    public float MinCenterDisplacement => _minCenterDisplacement; // displacement before start move - should be Greater than MinActivePointDistance
    public float MaxReverseSpeed => _maxReverseSpeed;
    public float SpeedLimiterThreshold => _speedLimiterThreshold;
    public float StepDirThresholdBuf => _stepDirThresholdBuf;
    public float SmoothNormalMult => _smoothNormalMult;
    public AnimationCurve HipDisToHeight => _hipDisToHeight;
    public float HipBounceSmooth => _hipBounceSmooth;
    public float HipPosSmooth => _hipPosSmooth;
    public float HipLerpSmooth => _hipLerpSmooth;
    public float StrechGive => _strechGive;
    public float BackRunDivisor => _backRunDivisor;
    public float MaxAngleChange => _maxAngleChange;
    public float BreakMult => _breakMult;
    public float RayNormalFac => _rayNormalFac;
    public float RayUpWallFac => _rayUpWallFac;
    public float RayHorWallFac => _rayHorWallFac;
    public float RayDwnWallFac => _rayDwnWallFac;
    public float SlopeLowerMax => _slopeLowerMax;
    public Vector3 FootRadius => _footRadius;
    public float FirstLength => _firstLength;
    public float SecondLength => _secondLength;
    public float FootSpdMult => _footSpdMult;
    public float OverrideAngle => _overrideAngle;
    public float ResBuffer => _resBuffer;
    public FootDetectManager Fd => _fd;
    public Vector3 FootDetectorTrans => Fd.Detector.position;
    public Vector3 TrackPoint => Fd.TrackPoint;
    public float TrackDot => Fd.TrackDot;
    public bool Tracking => Fd.Tracking;
    public AnimationCurve AirPosLerpCurve => _airPosLerpCurve;
    public AnimationCurve AirDisLegExtendCurve => _airDisLegExtendCurve;
    public float TimeCap => _timeCap;
    public float TimeDisRatio => _timeDisRatio;
    public float UnAproachMult => _unAproachMult;
    public float AirRotLerpMult => _airRotLerpMult;
    public float AirHipMaxRepelDis => _airHipMaxRepelDis;
    public float AirHipRepelMult => _airHipRepelMult;
    public float AirTipMaxRepelDis => _airTipMaxRepelDis;
    public float AirTipRepelMult => _airTipRepelMult;
    public float PosLerpSpeedMod => _posLerpSpeedMod;
    public float MaxHipFlexVert => _maxHipFlexVert;
    public float MaxHipFlexOff => _maxHipFlexOff;
    public float HipFlexMod => _hipFlexMod;
    public RangedHandler Rh => _rh;
    public MeleeHandler Mh => _mh; 

    //Set-able variables
    public Dictionary<EBodySide, bool> OppositeInvalidState = new Dictionary<EBodySide, bool>();
    public Dictionary<EBodySide, Vector3> StepNormal = new Dictionary<EBodySide, Vector3>(); // active normal of predicted step pos
    public Dictionary<EBodySide, Vector3> StaticNormal = new Dictionary<EBodySide, Vector3>(); // non zero when foot is locked on ground
    public Dictionary<EBodySide, Vector3> StrideNormal = new Dictionary<EBodySide, Vector3>(); // active normal of ray normal under foot
    public Dictionary<EBodySide, Vector3> LocalDesiStore = new Dictionary<EBodySide, Vector3>();
    public Dictionary<EBodySide, Vector3> WallDistanceNormal = new Dictionary<EBodySide, Vector3>();
    public enum EStepDir {FORWARD, BACKWARD}
    public Vector3 InstantPlayerNormal {get; private set;}
    public Vector3 SmoothPlayerNormal {get; private set;}
    public Vector3 OriginalHipPos {get; private set;}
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
    public Vector3 HipPos;
    public Vector3 HipNormal;
    public float LastDif;
    public Vector3 LerpOffset;
    public Vector3 AccelOffset;
    public Vector3 BounceOffset;
    public Vector3 LockedHipPosition; //target postion on current frame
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
        LastRootDir = RootTransform.forward;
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
        Mr.ResistDirection = StrFlat(Rb.linearVelocity - RootTransform.up * 0.5f).normalized;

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
}
