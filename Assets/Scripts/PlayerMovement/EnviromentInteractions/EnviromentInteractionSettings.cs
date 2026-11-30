using System;
using UnityEngine;
using UnityEngine.Animations.Rigging;

[Serializable]
public class EnviromentInteractionSettings
{
    [Header("State Machine control")]
    public RigBuilder RigBuild;
    public MultiPositionConstraint HipsConstraint;
    public TwoBoneIKConstraint LeftLegIkConstraint;
    public TwoBoneIKConstraint RightLegIkConstraint;
    public TwoBoneIKConstraint LeftArmIkConstraint;
    public TwoBoneIKConstraint RightArmIkConstraint;
    public Transform FwdAirSearchReference;
    public Transform BwdAirSearchReference;
    public Rigidbody Rb;
    public Transform RootBodyTransform;
    public CapsuleCollider RootCollider;
    
    [Header("Striding control")]
    public MovementStateInterface Si;
    public PlayerColliderManager Cm;
    public LayerMask GroundLayer;
    public float MaxVelocityMod;
    public AnimationCurve StrideBACCurve;
    public AnimationCurve StrideFWDCurve;
    public AnimationCurve StrideVelToDisCurve;
    public AnimationCurve FootLiftCurve;
    public AnimationCurve TranslateAdjCurve;
    public float MaxStepDownDis;
    public float WallRayLower;
    public float WallRayVelMult;
    public float TransRatioMod;
    public float WallStrideRatioMod;
    public float ResetDur;
    [Range(1,2)] public float ResetDurMod; 
    public float IkEnterDur;
    public float IkExitDur;
    public AnimationCurve StrideCurve;
    public AnimationCurve FootRotCurve;
    public AnimationCurve StrideHeightCurve;
    public float MinCenterDisplacement;
    public float MinCDisDecay;
    public float MaxReverseSpeed;
    public float MinAproxerVel;
    public float SpeedLimiterThreshold;
    public float StepDirThresholdBuf;
    public float SmoothNormalMult;
    public float StrechGive;
    public float BackRunDivisor;
    public float MaxAngleChange;
    public float BreakMult;
    public float RayNormalFac;
    public float RayUpWallFac;
    public float RayHorWallFac;
    public float RayDwnWallFac;
    public float FootNormalSphereRad;
    public float SlopeLowerMax;
    public Vector3 FootRadius;
    [Header("Resist control")]
    public float FirstLength;
    public float SecondLength;
    public float FootSpdMult;
    public float OverrideAngle;
    public float ResBuffer;
    [Header("Air control")]
    public FootDetectManager Fd;
    public AnimationCurve AirPosLerpCurve;
    public AnimationCurve AirDisLegExtendCurve;
    public float TimeCap;
    public float TimeDisRatio;
    public float UnAproachMult;
    public float AirRotLerpMult;
    public float AirHipMaxRepelDis;
    public float AirHipRepelMult;
    public float AirTipMaxRepelDis;
    public float AirTipRepelMult;
    public float PosLerpSpeedMod;
    [Header("Arm control")]
    public RangedHandler Rh;
    public MeleeHandler Mh;
    [Header("Hip control")]
    public AnimationCurve HipDisToHeight;
    public float HipBounceSmooth;
    public float HipPosSmooth;
    public float HipLerpSmooth;
    public float MaxHipFlexVert;
    public float MaxHipFlexOff;
    public float HipFlexMod;
    public float ClipRiseMult;
}
    
