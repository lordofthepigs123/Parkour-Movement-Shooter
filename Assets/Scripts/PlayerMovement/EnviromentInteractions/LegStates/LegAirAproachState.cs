using UnityEngine;
using thisEState = LegStateMachine.ELegState; // shorthands
using EEnviroment = EnviromentInteractionStateMachine.EEnviromentInteractionState;

public class LegAirAproachState : LegState
{
    private float _speed;
    private Vector3 _transDisplace;
    public LegAirAproachState(LegContext lContext, thisEState estate) : base(lContext, estate)
    {

    }

    public override void EnterState()
    {
        Co.OnBothUpdated += BothUpdate;//add listener
        SetFDetectorEnabled(true);
    }
    public override void ExitState()
    {
        //resets
        Co.OnBothUpdated -= BothUpdate;
        Co.LocalDesiComplete[LContext.Side] = false; 
        SetFDetectorEnabled(false);
    }
    public override void UpdateState()
    {
        //find and set next IK target
        FindPerLerpPos();
        Co.CheckBothUpdated();//Check if both updates completed in Co
    }

    private void BothUpdate() // event listened on directly after both updates completed
    {
        CalcNextIkAirPosition();
        SetIkTarget(LContext.StridePos, LContext.StrideRotation); //#
        HoldIkTarget();
    }

    public override void LateUpdateState(){}

    public override thisEState GetNextState()
    {
        InstantIkTarget();
        //reset to walk
        if (Co.Eism.CurrentStateKey == EEnviroment.Walk || Co.Eism.CurrentStateKey == EEnviroment.Wall)
        {
            AirToWalkExitPrep(); // constant step check until LContext.StrideInAir false
            if (!LContext.StrideInAir && LContext.FoundFootNormal)
            {
                AirToWalkExitChecks();
                return thisEState.Search;
            }
            //prevent switching state if Wlak/Wall
            return StateKey;
        }

        //leave near obstacle to air
        if (!Co.Tracking)
        {
            return thisEState.AirSearch;
        }
        return StateKey;
    }
    public override void FixedUpdateState(){}

    private void FindPerLerpPos()
    {
        // Lerp towards ground tracking extend position

        Vector3 OGLocalPos = Co.RootBodyTransform.TransformPoint(LContext.OGLocalAirPos);
        Vector3 trackPoint = Co.TrackPoint;
        Vector3 extendDir = trackPoint - LContext.ThisLegTransform.position;
        Vector3 projectVel = Vector3.Project(Velocity, extendDir);
        float time, timeRatio, disRatio;

        _speed = projectVel.magnitude;
        if (Vector3.Dot(projectVel, extendDir) < 0) // leaving surface speed boost
            _speed *= Co.UnAproachMult;

        time = extendDir.magnitude / _speed; // becomes smaller faster when falling/moving faster towards surface
        timeRatio = Mathf.Clamp(time / Co.TimeCap, 0, 1);
        
        disRatio = Mathf.Clamp(extendDir.magnitude / Co.Fd.Fdh.LengthCapCheck, 0, 1);
        timeRatio = Mathf.Lerp(timeRatio, disRatio, Co.TimeDisRatio); // distance remaining but ratio avg with time
        //Debug.Log(disRatio + " f " + timeRatio);

        Vector3 extendPos = LContext.ThisLegTransform.position + LContext.LegLength * extendDir.normalized;
        Vector3 worldDesiPos = Vector3.Lerp(OGLocalPos, extendPos, Co.AirDisLegExtendCurve.Evaluate(timeRatio)); // max extension is LegLength

        _transDisplace = worldDesiPos - LContext.ThisLegTransform.position; // desi pos should orbit root and be reppeled by it to prevent extreme movements
        float reppelMag = Co.AirHipMaxRepelDis / (1 + Mathf.Pow(Co.AirHipRepelMult * _transDisplace.magnitude, 2)); // calc reppel based on distance : a/(1 + (bx)^2)
        Vector3 reppel = _transDisplace.normalized * reppelMag;
        worldDesiPos += reppel;

        Co.LocalDesiStore[LContext.Side] = Co.RootBodyTransform.InverseTransformPoint(worldDesiPos);
        Co.LocalDesiComplete[LContext.Side] = true;
    }

    private void CalcNextIkAirPosition()
    {
        Co.LocalDesiComplete[LContext.Side] = false; //reset
        
        //Double foot reppel
        Vector3 localDesiPos = Co.LocalDesiStore[LContext.Side];
        Vector3 localOtherPos = Co.LocalDesiStore[LContext.OtherSide];
        Vector3 reppel = localDesiPos - localOtherPos; // tip pos orbit each over
        float reppelMag = Co.AirTipMaxRepelDis / (1 + Mathf.Pow(Co.AirTipRepelMult * reppel.magnitude, 2)); // calc reppel based on distance : a/(1 + (bx)^2)
        reppel = reppel.normalized * reppelMag;
        localDesiPos += reppel;

        // Lerp from current to Desi
        float tempDif = (LContext.LocalAirPos - localDesiPos).magnitude;
        tempDif = Mathf.Clamp(tempDif / LContext.LegLength, 0, 1);
        float eval = Co.AirPosLerpCurve.Evaluate(tempDif); // faster at greater changes
        eval *= 1 + _speed / Co.PosLerpSpeedMod; // faster when high velocity

        //Vector3 overPos = LContext.OvershootPositionCalc(LContext.LocalAirPos, localDesiPos, eval, Time.deltaTime);
        Vector3 applyLPos = Vector3.Lerp(LContext.LocalAirPos, localDesiPos, Time.deltaTime * eval);

        //find rotation
        Vector3 netFwd = LContext.ThisIkConstraint.data.mid.forward; // #
        Quaternion desiRot = Quaternion.FromToRotation(Vector3.up, netFwd) * Quaternion.FromToRotation(Vector3.forward, Vector3.ProjectOnPlane(Co.RootBodyTransform.forward, Vector3.up)); // foot perpendicular to shin
        float angleDif = Vector3.Angle(netFwd, LContext.StrideRotation * Vector3.forward) / 180;
        LContext.StrideRotation = Quaternion.Lerp(LContext.StrideRotation, desiRot, Time.deltaTime * Mathf.Pow(angleDif, 1 / Co.AirRotLerpMult) * Co.AirRotLerpMult);

        //raycast prevent clipping through walls
        Vector3 applyWPos = Co.RootBodyTransform.TransformPoint(applyLPos);
        Vector3 offsetRise = CalcAntiClipRise(LContext.StrideRotation, LContext.ThisLegTransform.position - applyWPos);
        Vector3 collisionNormal;
        bool collision;
        Co.ClipCast(applyWPos, LContext.ThisLegTransform.position, out applyWPos, out collision, out collisionNormal, -offsetRise);
        if (collision)
            applyWPos += CalcAntiClipRise(LContext.StrideRotation, collisionNormal); // anti clip rise
        
        //apply
        LContext.StridePos = applyWPos;
        //save next
        LContext.LocalAirPos = Co.RootBodyTransform.InverseTransformPoint(applyWPos);
    }
}
