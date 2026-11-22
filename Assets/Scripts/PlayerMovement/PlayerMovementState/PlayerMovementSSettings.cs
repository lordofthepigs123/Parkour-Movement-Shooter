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
    public float DefaultMovSpeed;
    public float VdownSpeed;
    public float VupSpeed;
    public float ProneSpeed;
}
