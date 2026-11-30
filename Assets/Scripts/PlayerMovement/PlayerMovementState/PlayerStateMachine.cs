using System.Collections.Generic;
using System;
using UnityEngine;

public class PlayerStateMachine : StateManager<PlayerStateMachine.EMovementState>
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
    [SerializeField] PlayerMovementSSettings _settings = new PlayerMovementSSettings();
    [SerializeField] PhysicsBody pb = new PhysicsBody();
    [SerializeField] public MovementStateInterface si;

    [Header("Components")]
    [SerializeField] protected Transform cam;
    private MovementContext _context;
    private PlayerColliderManager _cm;
    private PlayerCam _pc;
    private Rigidbody _rb;

    private EMovementState[] _movementStates;
    private Dictionary<EMovementState, Func<bool>> _mStateConditions = new Dictionary<EMovementState, Func<bool>>();

    private void Start()
    {
        ConsMovementStateArray();

        _cm = GetComponent<PlayerColliderManager>();
        _rb = GetComponent<Rigidbody>();
        _pc = cam.GetComponent<PlayerCam>();

        _context = new MovementContext(this, _settings, pb, si, _rb, _pc, _movementStates, _mStateConditions);
        InitializeStates();

        _rb.linearDamping = _context.AirDrag;
    }

    private void ConsMovementStateArray()
    {
        _movementStates = (EMovementState[])Enum.GetValues(typeof(EMovementState));

        //Manual Conditions
        _mStateConditions.Add(EMovementState.freeze, () => si.freeze);
        _mStateConditions.Add(EMovementState.wedgegrabing, () =>  si.wedgeGrabing);
        _mStateConditions.Add(EMovementState.swinging, () =>  si.swinging);
        _mStateConditions.Add(EMovementState.inhop, () =>  si.inHop);
        _mStateConditions.Add(EMovementState.grinding, () =>  si.grinding);
        _mStateConditions.Add(EMovementState.accelrail, () =>  si.accelRail);
        _mStateConditions.Add(EMovementState.wallrunningup, () =>  si.wallRunningUp);
        _mStateConditions.Add(EMovementState.wallrunningdown, () =>  si.wallRunningDown);
        _mStateConditions.Add(EMovementState.wallrunning, () =>  si.wallRunning);
        _mStateConditions.Add(EMovementState.rolling, () =>  si.rolling);
        _mStateConditions.Add(EMovementState.sliding, () =>  si.sliding);
        _mStateConditions.Add(EMovementState.standingup, () =>  si.standingUp && _cm.Grounded);
        _mStateConditions.Add(EMovementState.prone, () =>  si.prone);
        _mStateConditions.Add(EMovementState.freefall, () =>  si.freeFalling);
        _mStateConditions.Add(EMovementState.walking, () => _cm.Grounded && ! si.exitingSlope);
        _mStateConditions.Add(EMovementState.dashing, () =>  si.dashing);
        _mStateConditions.Add(EMovementState.air, () => true);
    }

    private void InitializeStates() // Add States to inherited StateManager dictionary and set initial state
    {
        States.Add(EMovementState.freeze, new FreezeMState(_context, EMovementState.freeze));
        States.Add(EMovementState.wedgegrabing, new WedgeGrabingMState(_context, EMovementState.wedgegrabing));
        States.Add(EMovementState.swinging, new SwingingMState(_context, EMovementState.swinging));
        States.Add(EMovementState.inhop, new InHopMState(_context, EMovementState.inhop));
        States.Add(EMovementState.grinding, new GrindingMState(_context, EMovementState.grinding));
        States.Add(EMovementState.accelrail, new AccelRailMState(_context, EMovementState.accelrail));
        States.Add(EMovementState.wallrunningup, new WallRunningUpMState(_context, EMovementState.wallrunningup));
        States.Add(EMovementState.wallrunningdown, new WallRunningDownMState(_context, EMovementState.wallrunningdown));
        States.Add(EMovementState.wallrunning, new WallRunningMState(_context, EMovementState.wallrunning));
        States.Add(EMovementState.rolling, new RollingMState(_context, EMovementState.rolling));
        States.Add(EMovementState.sliding, new SlidingMState(_context, EMovementState.sliding));
        States.Add(EMovementState.standingup, new StandingUpMState(_context, EMovementState.standingup));
        States.Add(EMovementState.prone, new ProneMState(_context, EMovementState.prone));
        States.Add(EMovementState.freefall, new FreeFallMState(_context, EMovementState.freefall));
        States.Add(EMovementState.walking, new WalkingMState(_context, EMovementState.walking));
        States.Add(EMovementState.dashing, new DashingMState(_context, EMovementState.dashing));
        States.Add(EMovementState.air, new AirMState(_context, EMovementState.air));

        // Set first state
        CurrentStateKey = EMovementState.air;
        CurrentState = States[CurrentStateKey];
    }
}
