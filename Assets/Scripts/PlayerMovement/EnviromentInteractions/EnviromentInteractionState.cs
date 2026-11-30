using UnityEngine;
using DG.Tweening;
using System;

using Side = EnviromentInteractionContext.EBodySide; //shorthand

public abstract class EnviromentInteractionState : BaseState<EnviromentInteractionStateMachine.EEnviromentInteractionState>
{
    protected EnviromentInteractionContext Context;

    public EnviromentInteractionState(EnviromentInteractionContext context, EnviromentInteractionStateMachine.EEnviromentInteractionState stateKey) : base(stateKey)
    {
        Context = context;
    }

    //inheritable methods for affecting target IK
    protected void StartIkTargetPositionTracking()
    {
        DOTween.To(() => Context.LegIkConstraint[Side.LEFT].weight, x => Context.LegIkConstraint[Side.LEFT].weight = x, 1, Context.IkEnterDur);
        DOTween.To(() => Context.LegIkConstraint[Side.RIGHT].weight, x => Context.LegIkConstraint[Side.RIGHT].weight = x, 1, Context.IkEnterDur);
    }
    protected void UpdateIkTargetPosition()
    {
        
    }
    protected void ResetIkTargetPositionTracking()
    {
        DOTween.To(() => Context.LegIkConstraint[Side.LEFT].weight, x => Context.LegIkConstraint[Side.LEFT].weight = x, 0, Context.IkExitDur);
        DOTween.To(() => Context.LegIkConstraint[Side.RIGHT].weight, x => Context.LegIkConstraint[Side.RIGHT].weight = x, 0, Context.IkExitDur);
    }

    protected void SetHipTarget(Vector3 localPosition, Vector3 normal)
    {
        Context.LockedHipPosition = localPosition;
        Context.LockedHipRotation = Quaternion.FromToRotation(Vector3.up, normal) * Context.OriginalHipRot;
    }

    protected void HoldHipTarget()
    {
        Transform targetTrans = Context.HipsConstraint.data.sourceObjects[0].transform;
        targetTrans.localPosition = Context.LockedHipPosition;
        targetTrans.localRotation = Context.LockedHipRotation;
    }

    protected void CalculateGeneralHipHeight()
    {
        //lower height based on foot distance cycle and speed
        Vector3 footDif = Context.FootTransform[Side.LEFT].position - Context.FootTransform[Side.RIGHT].position;
        footDif = Vector3.ProjectOnPlane(footDif, Context.SmoothPlayerNormal);
        float disRatio = footDif.magnitude / (Context.FrontalStride + Context.BackStride + 0.3f);
        disRatio = Mathf.Clamp(disRatio, 0, 1);
        float normalMult = Context.HipDisToHeight.Evaluate(disRatio);

        //lower height on slopes
        float slopeMult = 0;
        if (Context.SmoothPlayerNormal != Vector3.zero) 
            slopeMult = Context.SlopeLowerMax * Mathf.Clamp(Vector3.Angle(Vector3.up, Context.SmoothPlayerNormal) / 90, 0, 1);
        
        //Calculate hip offset on normal when resisting

        //Calculate hip 'Compersions' / 'Expansions' as a result of landing impulse forces
        Vector3 accelVert = -Vector3.Project(Context.Si.FixedRbNetAccel, Context.RootBodyTransform.up);
        Vector3 accelOff = -(Context.Si.FixedRbNetAccel + accelVert);
        float multVert = Context.MaxHipFlexVert * (1 - (float)Math.Pow(Math.E, -accelVert.magnitude / Context.HipFlexMod)); // Max (1 - e^-x/a)
        float multOff = Context.MaxHipFlexOff * (1 - (float)Math.Pow(Math.E, -accelOff.magnitude / Context.HipFlexMod));
        if (float.IsNaN(multVert))
            accelVert = Vector3.zero;
        else
            accelVert = accelVert.normalized * multVert;

        if (float.IsNaN(multOff))
            accelOff = Vector3.zero;
        else
            accelOff = accelOff.normalized * multOff;

        //set desi position
        float offMult = normalMult * Context.FootLiftMult - slopeMult;
        Vector3 tBounceOffset;
        if (float.IsNaN(offMult))
            tBounceOffset = Vector3.zero;
        else
            tBounceOffset = Context.RootBodyTransform.up * offMult;
        Context.BounceOffset = Vector3.Lerp(Context.BounceOffset, tBounceOffset, Context.HipBounceSmooth * Time.deltaTime);

        Vector3 tAccelOffset = accelVert + accelOff;
        float difference = (Context.HipPos - tAccelOffset).magnitude;
        if (difference > Context.LastDif)
            Context.LerpOffset = tAccelOffset; // instantly apply to desi Offest
        else
            Context.LerpOffset = Vector3.Lerp(Context.LerpOffset, tAccelOffset, Context.HipLerpSmooth * Time.deltaTime);
            
        Context.AccelOffset = Vector3.Lerp(Context.AccelOffset, Context.LerpOffset, Context.HipPosSmooth * Time.deltaTime * Mathf.Clamp(difference, 0.2f, Mathf.Infinity));
        Vector3 netOffset = Context.OriginalHipPos + Context.AccelOffset + Context.BounceOffset;
        
        //check if hips clipping through wall
        Vector3 wOffsetPos = Context.RootBodyTransform.TransformPoint(netOffset);
        Vector3 collisionNormal;
        bool collision;
        Context.ClipCast(wOffsetPos, Context.RootBodyTransform.TransformPoint(Context.OriginalHipPos), out wOffsetPos, out collision, out collisionNormal);

        if (collision){Debug.DrawLine(Context.RootBodyTransform.position, wOffsetPos, Color.red);
            wOffsetPos += collisionNormal * Context.ClipRiseMult;// anti clip rise
        }

        Context.HipPos = Context.RootBodyTransform.InverseTransformPoint(wOffsetPos);
        Context.HipNormal = Context.RootBodyTransform.up; // # currently simple always match transform

        //save for next
        Context.LastDif = difference;
    }
}
