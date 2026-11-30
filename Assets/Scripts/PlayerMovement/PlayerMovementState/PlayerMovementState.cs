using UnityEngine;
using EMoveState = PlayerStateMachine.EMovementState;

public abstract class PlayerMovementState : BaseState<EMoveState>
{
    //The Side variable of class instance is set as = LContext.Side
    protected MovementContext Context;

    public PlayerMovementState(MovementContext _context, EMoveState stateKey) : base(stateKey)
    {
        Context = _context;
    }

    protected EMoveState DetermineNextMState()
    {
        foreach (EMoveState state in Context.MovementStates)
        {
            if (Context.MStateConditions[state]())//check each condition in order of MovementStates
                return state;
        }
        return EMoveState.freeze; // Error case
    }

    public override void FixedUpdateState()
    {
        Context.Si.FixedRbNetAccel = Context.Pb.CalcRbNetAccel();
    }

    protected float MovSpeedEval()
    {

        bool quickCon = Context.Si.resisting && !Context.Si.fDrifting;
        // quicken input speed when resisting/slowing down at base speeds
        float input = quickCon? 0 : Context.Rb.linearVelocity.magnitude;

        // increase movement force of resist
        float mult = Context.Si.fDrifting? Context.ResistMult : 1;

        return Context.MovSpeedCurve.Evaluate(input) * mult;
        //ResistMult
    }

}
