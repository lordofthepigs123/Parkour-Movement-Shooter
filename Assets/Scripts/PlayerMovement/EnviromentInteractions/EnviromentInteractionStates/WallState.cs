using UnityEngine;

using thisEState = EnviromentInteractionStateMachine.EEnviromentInteractionState; // shorthand

public class WallState : EnviromentInteractionState
{
    public WallState(EnviromentInteractionContext context, thisEState estate) : base(context, estate)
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
            return thisEState.Air;
        }
        if (Context.Sm.CurrentStateKey == PlayerStateMachine.EMovementState.walking)
        {
            //when regrounding to walk
            return thisEState.Walk;
        }

        return StateKey;
    }
}
