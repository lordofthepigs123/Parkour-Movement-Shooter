using UnityEngine;

public class MovementStateInterface : MonoBehaviour
{
    public enum EMovementState
    {
        freeze,
        wedgegrabing,
        swinging,
        inhop,
        grinding,
        accelrail,
        wallrunningup,
        wallrunningdown,
        wallrunning,
        rolling,
        sliding,
        standingup,
        prone,
        freefall,
        walking,
        dashing,
        air
    }
    
    [Header("MovementStateInterface")]
    // Set externally
    public bool restricted;
    public bool rolling;
    public bool sliding;
    public bool slidingOnSlope;
    public bool standingUp;
    public bool prone;
    public bool freeFalling;
    public bool wallRunningUp;
    public bool wallRunningDown;
    public bool wallRunning;
    public bool freeze;
    public bool wedgeGrabing;
    public bool swinging;
    public bool inHop;
    public bool accelRail;
    public bool grinding;
    public bool dashing;

    public bool exitingSlope;
    public bool resisting;
    public bool backResist;
    public bool fDrifting;

    public float standUpRatio;

    [Header("State Variables")] //Set within States
    public float MoveSpeed;
    public float StatFDrag;
    public float DriftFrict;
    public EMovementState CurrentMState;
    [HideInInspector] public float AngularDif;
    [HideInInspector] public Vector3 FixedRbNetAccel;
    [HideInInspector] public Vector3 GeneralLegDirLength;
    [HideInInspector] public Vector3 WallDistanceNormal; // projected, magnitude indicates distance ratio 0 - 1, when foot running towards wall
    [HideInInspector] public Vector3 ResistDirection;
    
}
