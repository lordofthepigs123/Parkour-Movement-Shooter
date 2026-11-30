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
        CalculateGeneralHipHeight();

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
        if (Context.Si.CurrentMState == MovementStateInterface.EMovementState.air)
        {
            //when ungrounding or jumping
            //Debug.Log("Air");
            return thisEState.Air;
        }
        if (Context.Si.CurrentMState == MovementStateInterface.EMovementState.wallrunning ||
        Context.Si.CurrentMState == MovementStateInterface.EMovementState.wallrunningup ||
        Context.Si.CurrentMState == MovementStateInterface.EMovementState.wallrunningdown)
        {
            //when ungrounding or jumping
            //Debug.Log("Wall");
            return thisEState.Wall;
        }

        return StateKey;
    }

    public override void FixedUpdateState(){}
}
