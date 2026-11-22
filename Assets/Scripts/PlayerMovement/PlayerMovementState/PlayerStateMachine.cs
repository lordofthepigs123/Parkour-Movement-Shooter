using UnityEngine;

public class PlayerStateMachine : StateManager<PlayerStateMachine.EMovementState>
{
    public enum EMovementState
    {
        freeze,
        unlimited,
        wedgegrabing,
        swinging,
        inhop,
        accelrail,
        grinding,
        wallrunningup,
        wallrunningdown,
        wallresistdown,
        wallrunning,
        walking,
        dashing,
        rolling,
        sliding,
        standingup,
        freefall,
        prone,
        air
    }
    [SerializeField] PlayerMovementSSettings _settings = new PlayerMovementSSettings();

    [Header("State Variables")]
    public bool unlimited;
    public bool restricted;
    public bool rolling;
    public bool sliding;
    public bool slidingOnSlope;
    public bool standingUp;
    public bool prone;
    public bool freeFalling;
    public bool wallRunning;
    public bool wallRunningUp;
    public bool wallRunningDown;
    public bool wallResistDown;
    public bool freeze;
    public bool dashing;
    public bool wedgeGrabing;
    public bool swinging;
    public bool inHop;
    public bool accelRail;
    public bool grinding;
    public bool inAir;
    public bool exitingSlope;
    public bool resisting;
    public float standUpRatio;
    public float moveSpeed;
    public float statFDrag;
    public float driftFrict;
    

    [Header("Components")]
    [SerializeField] private EMovementState currentState;
    [SerializeField] protected Transform cam;
    private MovementContext _context;
    private PlayerColliderManager cm;
    private PlayerCam pc;
    private Rigidbody rb;
    
    private void Start()
    {
        _context = new MovementContext(this, _settings);

        rb = GetComponent<Rigidbody>();
        cm = GetComponent<PlayerColliderManager>();
        pc = cam.GetComponent<PlayerCam>();
        rb.linearDamping = _context.AirDrag;

        InitializeStates();
    }

    private void InitializeStates() // Add States to inherited StateManager dictionary and set initial state
    {
        States.Add(EMovementState.freeze, new FreezeMState(_context, rb, pc, EMovementState.freeze));
        //# to be expanded

        // Set first state
        CurrentStateKey = EMovementState.freeze;
        CurrentState = States[CurrentStateKey];
    }

    private void Update()
    {
        StateMachine();
        currentState = CurrentStateKey;//debug
    }

    private void StateMachine()
    {
        //mode to freeze
        if (freeze)
        {
            CurrentStateKey = EMovementState.freeze; // ##
            rb.linearVelocity = Vector3.zero;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = 0;
            pc.fwdLocked = true;
        }
        //mode to unlimited
        else if (unlimited)
        {
            CurrentStateKey = EMovementState.unlimited;
        }
        //mode to Wedge Grabing
        else if (wedgeGrabing)
        {
            CurrentStateKey = EMovementState.wedgegrabing;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = 0;
            pc.fwdLocked = true;
        }
        //mode to Wedge Grabing
        else if (swinging)
        {
            CurrentStateKey = EMovementState.swinging;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = 0;
            pc.fwdLocked = false;
        }
        else if (inHop)
        {
            CurrentStateKey = EMovementState.inhop;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = 0;
            pc.fwdLocked = true;
        }
        //mode to grinding
        else if (grinding)
        {
            CurrentStateKey = EMovementState.grinding;
            statFDrag = _context.GrindFriction;
            driftFrict = _context.GrindDriftF;
            moveSpeed = 0;
            pc.fwdLocked = true;
        }
        //mode to grinding
        else if (accelRail)
        {
            CurrentStateKey = EMovementState.accelrail;
            statFDrag = _context.GroundFriction;
            driftFrict = _context.GroundDriftF;
            moveSpeed = 0;
            pc.fwdLocked = true;
        }
        //mode to Dashing
        else if (dashing)
        {
            CurrentStateKey = EMovementState.dashing;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = _context.DefaultMovSpeed;
            pc.fwdLocked = true;
        }
        //mode to Wall Running Up
        else if (wallRunningUp)
        {
            CurrentStateKey = EMovementState.wallrunningup;
            statFDrag = _context.UpRunFriction;
            driftFrict = _context.UpRunDriftF;
            moveSpeed = _context.VupSpeed;
            pc.fwdLocked = true; 
        }
        //mode to Wall Running Down
        else if (wallRunningDown)
        {
            CurrentStateKey = EMovementState.wallrunningdown;
            statFDrag = _context.DownRunFriction;
            driftFrict = _context.DownRunDriftF;
            moveSpeed = _context.VdownSpeed;
            pc.fwdLocked = true;
        }
        //mode to Wall Resist Down
        else if (wallResistDown)
        {
            CurrentStateKey = EMovementState.wallresistdown;
            statFDrag = _context.DownRunFriction;
            driftFrict = _context.DownRunDriftF;
            moveSpeed = _context.VdownSpeed;
            pc.fwdLocked = true;
        }
        //mode to Wall Running
        else if (wallRunning)
        {
            CurrentStateKey = EMovementState.wallrunning;
            statFDrag = _context.WallRunFriction;
            driftFrict = _context.WallRunDriftF;
            moveSpeed = _context.DefaultMovSpeed;
            pc.fwdLocked = true;
        }
        //Mode to Rolling
        else if (rolling)
        {
            CurrentStateKey = EMovementState.rolling;
            statFDrag = _context.RollFriction;
            driftFrict = _context.RollDriftF;
            moveSpeed = _context.DefaultMovSpeed;
            pc.fwdLocked = true;
        }
        //Mode to Slide
        else if (sliding)
        {
            CurrentStateKey = EMovementState.sliding;
            if (slidingOnSlope)
            {
                statFDrag = _context.SlideFriction;
                driftFrict = 0;
            }
            else
            {
                statFDrag = _context.SlideFriction;
                driftFrict = _context.SlideDriftF;
            }

            moveSpeed = 0;
            pc.fwdLocked = true;
        }
        //mode to standUp
        else if (standingUp && cm.Grounded)
        {
            CurrentStateKey = EMovementState.standingup;
            // lerp mods from prone to walk
            float tempComp = 1 - standUpRatio;
            statFDrag = _context.ProneFriction * tempComp + _context.GroundFriction * standUpRatio;
            driftFrict = _context.GroundDriftF;
            moveSpeed = _context.ProneSpeed * tempComp + _context.DefaultMovSpeed * standUpRatio;
            pc.fwdLocked = true;
        }
        else if (prone)
        {
            //Mode to prone
            CurrentStateKey = EMovementState.prone;
            statFDrag = _context.ProneFriction;
            driftFrict = _context.ProneDriftF;
            moveSpeed = _context.ProneSpeed;
            pc.fwdLocked = true;
        }
        //Mode to freefall
        else if (freeFalling)
        {
            //Mode to freefall
            CurrentStateKey = EMovementState.freefall;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = _context.DefaultMovSpeed;
            pc.fwdLocked = false;
        }
        //Mode to running
        else if (cm.Grounded && !exitingSlope)
        {
            CurrentStateKey = EMovementState.walking;
            statFDrag = _context.GroundFriction;
            driftFrict = _context.GroundDriftF;
            moveSpeed = _context.DefaultMovSpeed;
            pc.fwdLocked = true;
        }
        //Mode to air
        else
        {
            CurrentStateKey = EMovementState.air;
            statFDrag = 0;
            driftFrict = 0;
            moveSpeed = _context.DefaultMovSpeed;
            inAir = true;
            pc.fwdLocked = true;
        }

        if (CurrentStateKey != EMovementState.air)
            inAir = false;
    }
}
