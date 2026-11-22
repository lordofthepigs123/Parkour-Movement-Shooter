using UnityEngine;

using thisEState = EnviromentInteractionStateMachine.EEnviromentInteractionState; // shorthand

public class WalkState : EnviromentInteractionState
{
    public WalkState(EnviromentInteractionContext context, thisEState estate) : base(context, estate)
    {

    }

    public override void EnterState(){}
    public override void ExitState(){}
    public override void UpdateState()
    {
        Context.GetPlayerNormal();
        Context.UpdateWallDistanceNormal();
        CalculateStrideHipHeight();

        SetHipTarget(Context.HipPos, Context.HipNormal);
        HoldHipTarget();
    }
    public override void LateUpdateState()
    {
        //save forward
        Context.SaveLastRootDir();
    }
    public override thisEState GetNextState()
    {
        if (Context.Sm.CurrentStateKey == PlayerStateMachine.EMovementState.air)
        {
            //when ungrounding or jumping
            //Debug.Log("Air");
            return thisEState.Air;
        }
        if (Context.Sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunning ||
        Context.Sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunningup ||
        Context.Sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunningdown ||
        Context.Sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallresistdown)
        {
            //when ungrounding or jumping
            //Debug.Log("Wall");
            return thisEState.Wall;
        }

        return StateKey;
    }
}
