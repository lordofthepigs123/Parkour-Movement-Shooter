using System;
using UnityEngine;

[Serializable]
public class PlayerMovementSSettings
{
    [Header("Adjustable Variables")]
    public float AirDrag;
    public float GroundFriction;
    public float GroundDriftF;
    public float SlideFriction;
    public float SlideDriftF;
    public float RollFriction;
    public float RollDriftF;
    public float WallRunFriction;
    public float WallRunDriftF;
    public float UpRunFriction;
    public float UpRunDriftF;
    public float DownRunFriction;
    public float DownRunDriftF;
    public float GrindFriction;
    public float GrindDriftF;
    public float ProneFriction;
    public float ProneDriftF;
    public AnimationCurve MovSpeedCurve;
    public float ResistMult;
    public float AirSpeed;
    public float VdownSpeed;
    public float VupSpeed;
    public float ProneSpeed;

    [Header("Physics Variables")]
    public float baseSpdAng;
    public float baseFricAng;
    public float speedMult_Air;
    public float friction_Air;
    public float speedMult_Grind;
    public float friction_Grind;
    public float sSpeedMult_standUp;
    public float sFriction_standUp;
    public float speedMult_standUp;
    public float friction_standUp;
    public float speedMult_WallRun;
    public float friction_WallRun;
    public float angle_WallRun;
    public float angle_WallRunUp;
    public float angle_WallRunDwn;
    public float friction_slide;
    public float turnMult_slide;
    public float speedMult_Prone;
    public float friction_Prone;
    public float maxYTiltSpeed;
    public AnimationCurve yTiltIntenistyRatio;
    public float maxMultSpeed;
    public float degreeMax; // degrees 0 - 90
    public float minlegDirectionMult;
    public float maxlegDirectionMult;
    public float velExtendDiv;
    public float AngularSet;
    public AnimationCurve wallTiltAway; // 0 - 1
    public PlayerMovement pm;
    public WallRunning wr;
    public PlayerGrind pg;
    public Transform bodyDirection;
}
