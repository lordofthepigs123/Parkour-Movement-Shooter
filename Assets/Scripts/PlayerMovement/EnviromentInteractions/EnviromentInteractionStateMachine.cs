using UnityEngine;

public class EnviromentInteractionStateMachine : StateManager<EnviromentInteractionStateMachine.EEnviromentInteractionState>
{
    public enum EEnviromentInteractionState
    {
        Walk,
        Wall,
        Air,
        Swing,
        Animation,
    }

    [SerializeField] private EnviromentInteractionSettings _settings = new EnviromentInteractionSettings();

    private EnviromentInteractionContext _context;
    private LegStateMachine _leftFootMac;
    private LegStateMachine _rightFootMac;
    private LegContext _leftLContext;
    private LegContext _rightLContext;
    private ArmStateMachine _leftHandMac;
    private ArmStateMachine _rightHandMac;
    private ArmContext _leftAContext;
    private ArmContext _rightAContext;
    
    private void Start()
    {
        _context = new EnviromentInteractionContext(this, _settings);
        
        //create new leg state machines and reference their context info
        _leftFootMac = gameObject.AddComponent<LegStateMachine>();
        _leftFootMac.Init(_context, EnviromentInteractionContext.EBodySide.LEFT, EnviromentInteractionContext.EBodySide.RIGHT);
        _rightFootMac = gameObject.AddComponent<LegStateMachine>();
        _rightFootMac.Init(_context, EnviromentInteractionContext.EBodySide.RIGHT, EnviromentInteractionContext.EBodySide.LEFT);
        _leftLContext = _leftFootMac.LContext;
        _rightLContext = _rightFootMac.LContext;

        //create new arm state machines and reference their context info
        _leftHandMac = gameObject.AddComponent<ArmStateMachine>();
        _leftHandMac.Init(_context, EnviromentInteractionContext.EBodySide.LEFT, EnviromentInteractionContext.EBodySide.RIGHT);
        _rightHandMac = gameObject.AddComponent<ArmStateMachine>();
        _rightHandMac.Init(_context, EnviromentInteractionContext.EBodySide.RIGHT, EnviromentInteractionContext.EBodySide.LEFT);
        _leftAContext = _leftHandMac.AContext;
        _rightAContext = _rightHandMac.AContext;

        InitializeStates();
    }

    private void InitializeStates() // Add States to inherited StateManager dictionary and set initial state
    {
        States.Add(EEnviromentInteractionState.Walk, new WalkState(_context, EEnviromentInteractionState.Walk));
        States.Add(EEnviromentInteractionState.Wall, new WallState(_context, EEnviromentInteractionState.Wall));
        States.Add(EEnviromentInteractionState.Air, new AirState(_context, EEnviromentInteractionState.Air));

        // Set first state
        CurrentStateKey = EEnviromentInteractionState.Air;
        CurrentState = States[CurrentStateKey];
    }

/*
    private void setupCollider()
    {
        _triggerCollider.size = new Vector3(1,1,1);
        _triggerCollider.center = new Vector3(_rootCollider.center.x, _rootCollider.center.y + 1, _rootCollider.center.z + 1);
    }
*/


}
