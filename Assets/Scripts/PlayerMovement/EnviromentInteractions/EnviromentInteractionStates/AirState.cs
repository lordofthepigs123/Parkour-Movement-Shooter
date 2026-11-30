using UnityEngine;
using thisEState = EnviromentInteractionStateMachine.EEnviromentInteractionState; // shorthand

public class AirState : EnviromentInteractionState
{
    public AirState(EnviromentInteractionContext context, thisEState estate) : base(context, estate)
    {

    }

    public override void EnterState(){}
    public override void ExitState()
    {
        ResetGeneralLegDirLength();
    }
    public override void UpdateState()
    {
        CalcGeneralLegDirLength();
    }
    public override void LateUpdateState()
    {
        //save forward
        Context.SaveLastRootDir();
    }
    public override thisEState GetNextState()
    {
        if (Context.Si.CurrentMState == MovementStateInterface.EMovementState.walking)
        {
            //when regrounding to walk
            return thisEState.Walk;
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

    private void CalcGeneralLegDirLength()
    {
        // # possible error with data.tip.position use before Leg HoldIkTarget();
        Vector3 leftlegDis = Context.LegIkConstraint[EnviromentInteractionContext.EBodySide.LEFT].data.tip.position - Context.LegIkConstraint[EnviromentInteractionContext.EBodySide.LEFT].data.root.position;
        Vector3 rightlegDis = Context.LegIkConstraint[EnviromentInteractionContext.EBodySide.RIGHT].data.tip.position - Context.LegIkConstraint[EnviromentInteractionContext.EBodySide.RIGHT].data.root.position;
        Context.Si.GeneralLegDirLength = (leftlegDis + rightlegDis) / (2 * Context.LegLength); // average dirLength from root to tip
        //Debug.DrawRay(Context.RootTransform.position,Context.Mr.GeneralLegDirection,Color.red,2);
    }

    private void ResetGeneralLegDirLength()
    {
        Context.Si.GeneralLegDirLength = Vector3.zero;
    }
}
