using System.Collections.Generic;
using System;
using UnityEngine;
using EMoveState = PlayerStateMachine.EMovementState;

public class MovementContext
{
    private PlayerStateMachine _psm;
    private PlayerMovementSSettings _settings;
    private PhysicsBody _pb;
    private MovementStateInterface _si;
    private Rigidbody _rb;
    private PlayerCam _pc;
    private EMoveState[] _movementStates;
    private Dictionary<EMoveState, Func<bool>> _mStateConditions;

    public MovementContext(PlayerStateMachine psm, PlayerMovementSSettings settings, PhysicsBody pb, MovementStateInterface si, Rigidbody rb, PlayerCam pc, 
    EMoveState[] movementStates, Dictionary<EMoveState, Func<bool>> mStateConditions)
    {
        _psm = psm;
        _settings = settings;
        _pb = pb;
        _si = si;
        _rb = rb;
        _pc = pc;
        _movementStates = movementStates;
        _mStateConditions = mStateConditions;
    }

    public PlayerStateMachine Psm => _psm;
    public PhysicsBody Pb => _pb;
    public MovementStateInterface Si => _si;
    public Rigidbody Rb => _rb;
    public PlayerCam Pc => _pc;

    public EMoveState[] MovementStates => _movementStates;
    public Dictionary<EMoveState, Func<bool>> MStateConditions => _mStateConditions;

    public float AirDrag => _settings.AirDrag;
    public float GroundFriction => _settings.GroundFriction;
    public float GroundDriftF => _settings.GroundDriftF;
    public float SlideFriction => _settings.SlideFriction;
    public float SlideDriftF => _settings.SlideDriftF;
    public float RollFriction => _settings.RollFriction;
    public float RollDriftF => _settings.RollDriftF;
    public float WallRunFriction => _settings.WallRunFriction;
    public float WallRunDriftF => _settings.WallRunDriftF;
    public float UpRunFriction => _settings.UpRunFriction;
    public float UpRunDriftF => _settings.UpRunDriftF;
    public float DownRunFriction => _settings.DownRunFriction;
    public float DownRunDriftF => _settings.DownRunDriftF;
    public float GrindFriction => _settings.GrindFriction;
    public float GrindDriftF => _settings.GrindDriftF;
    public float ProneFriction => _settings.ProneFriction;
    public float ProneDriftF => _settings.ProneDriftF;
    public AnimationCurve MovSpeedCurve => _settings.MovSpeedCurve;
    public float ResistMult => _settings.ResistMult;
    public float AirSpeed => _settings.AirSpeed;
    public float VdownSpeed => _settings.VdownSpeed;
    public float VupSpeed => _settings.VupSpeed;
    public float ProneSpeed => _settings.ProneSpeed;
    //Physics
    public float BaseSpdAng => _settings.baseSpdAng;
    public float BaseFricAng => _settings.baseFricAng;
    public float SpeedMult_Air => _settings.speedMult_Air;
    public float Friction_Air => _settings.friction_Air;
    public float SpeedMult_Grind => _settings.speedMult_Grind;
    public float Friction_Grind => _settings.friction_Grind;
    public float SSpeedMult_standUp => _settings.sSpeedMult_standUp;
    public float SFriction_standUp => _settings.sFriction_standUp;
    public float SpeedMult_standUp => _settings.speedMult_standUp;
    public float Friction_standUp => _settings.friction_standUp;
    public float SpeedMult_WallRun => _settings.speedMult_WallRun;
    public float Friction_WallRun => _settings.friction_WallRun;
    public float Angle_WallRun => _settings.angle_WallRun;
    public float Angle_WallRunUp => _settings.angle_WallRunUp;
    public float Angle_WallRunDwn => _settings.angle_WallRunDwn;
    public float Friction_slide => _settings.friction_slide;
    public float TurnMult_slide => _settings.turnMult_slide;
    public float SpeedMult_Prone => _settings.speedMult_Prone;
    public float Friction_Prone => _settings.friction_Prone;
    public float MaxYTiltSpeed => _settings.maxYTiltSpeed;
    public AnimationCurve YTiltIntenistyRatio => _settings.yTiltIntenistyRatio;
    public float MaxMultSpeed => _settings.maxMultSpeed;
    public float DegreeMax => _settings.degreeMax; // degrees 0 - 90
    public float MinlegDirectionMult => _settings.minlegDirectionMult;
    public float MaxlegDirectionMult => _settings.maxlegDirectionMult;
    public float VelExtendDiv => _settings.velExtendDiv;
    public float AngularSet => _settings.AngularSet;
    public AnimationCurve WallTiltAway => _settings.wallTiltAway; // 0 - 1
    public PlayerMovement Pm => _settings.pm;
    public WallRunning Wr => _settings.wr;
    public PlayerGrind Pg => _settings.pg;
    public Transform BodyDirection => _settings.bodyDirection;
}
