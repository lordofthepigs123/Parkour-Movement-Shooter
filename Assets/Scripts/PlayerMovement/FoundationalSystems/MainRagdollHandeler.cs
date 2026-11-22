using UnityEngine;

public class MainRagdollHandeler : PhysicsBody
{
    [Header("MainRagdollHandeler")]

    [SerializeField] float baseSpdAng;
    [SerializeField] float baseFricAng;
    [SerializeField] float speedMult_Air;
    [SerializeField] float friction_Air;
    [SerializeField] float speedMult_Grind;
    [SerializeField] float friction_Grind;
    [SerializeField] float sSpeedMult_standUp;
    [SerializeField] float sFriction_standUp;
    [SerializeField] float speedMult_standUp;
    [SerializeField] float friction_standUp;
    [SerializeField] float speedMult_WallRun;
    [SerializeField] float friction_WallRun;
    [SerializeField] float angle_WallRun;
    [SerializeField] float angle_WallRunUp;
    [SerializeField] float angle_WallRunDwn;
    [SerializeField] float angle_WallResDwn;
    [SerializeField] float friction_slide;
    [SerializeField] float turnMult_slide;
    [SerializeField] float speedMult_Prone;
    [SerializeField] float friction_Prone;
    [SerializeField] float maxYTiltSpeed;
    [SerializeField] AnimationCurve yTiltIntenistyRatio;
    [SerializeField] float maxMultSpeed;
    [SerializeField] float degreeMax; // degrees 0 - 90
    [SerializeField] float minlegDirectionMult;
    [SerializeField] float maxlegDirectionMult;
    [SerializeField] float velExtendDiv;
    [SerializeField] float deflectionMult;
    public float AngularSet;
    [SerializeField] AnimationCurve wallTiltAway; // 0 - 1

    [HideInInspector] public float AngularDif;
    [HideInInspector] public Vector3 FixedRbNetAccel {get; private set;}
    [HideInInspector] public Vector3 GeneralLegDirLength;
    [HideInInspector] public Vector3 WallDistanceNormal; // projected, magnitude indicates distance ratio 0 - 1, when foot running towards wall
    [HideInInspector] public Vector3 ResistDirection;

    [Header("Components")]
    private PlayerMovement pm;
    private WallRunning wr;
    private PlayerGrind pg;
    [HideInInspector] public PlayerStateMachine sm;
    [HideInInspector] public Transform Cam => cam;
    private HeatHandler hh;
    [SerializeField] private Transform bodyDirection;
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        wr = GetComponent<WallRunning>();
        pg = GetComponent<PlayerGrind>();
        ff = GetComponent<FreeFall>();
        sm = GetComponent<PlayerStateMachine>();
        cm = GetComponent<PlayerColliderManager>();
        ih = GetComponent<InputHandler>();
        hh = GetComponent<HeatHandler>();
        rb.freezeRotation = false; //enabled full rb ragdoll
        rb.maxAngularVelocity = AngularSet;
        GeneralLegDirLength = Vector3.zero;
    }

    private void Update()
    {
        AngularDif = Vector3.Angle(desiRotation * Vector3.up, transform.up);
    }

    private void FixedUpdate()
    {
        //
        FixedRbNetAccel = CalcRbNetAccel(Time.fixedDeltaTime);
        //
        if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wedgegrabing)
        {

        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.swinging)
        {

        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.inhop)
        {
            //detector needs rework#
            /*
            desiRotation = orientation.rotation * Quaternion.FromToRotation(transform.rotation * Vector3.up, pg.triggerNormal);
            movementForces(0.5f);
            angularResistance();
            */

        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.grinding)
        {
            var (tangentSpline, upSpline, leftSpline, worldPos) = pg.getVarsRail(pg.currentRailScript);
            leanForces(tangentSpline, upSpline, leftSpline, worldPos, pg.angMult, pg.mouseDirStr);
            angFriction = friction_Grind;
            spdMult_ang = speedMult_Grind;
            angularResistance();
            //frictionAngDeflect() * #
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.accelrail)
        {
            var (tangentSpline, upSpline, leftSpline, worldPos) = pg.getVarsRail(pg.currentRailScript);
            leanForces(tangentSpline, upSpline, leftSpline, worldPos, pg.angMult, pg.mouseDirStr);
            angFriction = friction_Grind;
            spdMult_ang = speedMult_Grind;
            angularResistance();
            //frictionAngDeflect() * #
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.standingup)
        {
            angFriction = Mathf.Lerp(sFriction_standUp, friction_standUp, sm.standUpRatio);
            spdMult_ang = Mathf.Lerp(sSpeedMult_standUp, speedMult_standUp, sm.standUpRatio);
            desiRotation = bodyDirection.rotation;
            movementForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunningup)
        {
            spdMult_ang = speedMult_WallRun;
            angFriction = friction_WallRun;
            Vector3 tempSide = Vector3.Cross(Vector3.up, wr._wallNormal);
            Quaternion wallTilt = Quaternion.AngleAxis(angle_WallRunUp-90, tempSide);
            //Quaternion resistRot = sm.resisting? : ;
            desiRotation = ResistAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * wallTilt * bodyDirection.rotation;
            movementForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallresistdown)
        {
            spdMult_ang = speedMult_WallRun;
            angFriction = friction_WallRun;
            Vector3 tempSide = Vector3.Cross(Vector3.up, wr._wallNormal);
            Quaternion wallTilt = Quaternion.AngleAxis(angle_WallResDwn-90, tempSide);

            desiRotation = ResistAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * wallTilt * bodyDirection.rotation;
            movementForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunningdown)
        {
            spdMult_ang = speedMult_WallRun;
            angFriction = friction_WallRun;
            Vector3 tempSide = Vector3.Cross(Vector3.up, wr._wallNormal);
            Quaternion wallTilt = Quaternion.AngleAxis(angle_WallRunDwn-90, tempSide);

            desiRotation = ResistAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * wallTilt * bodyDirection.rotation;
            movementForces(1);
            angularResistance();
            //add camera restrictions#
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunning)
        {
            spdMult_ang = speedMult_WallRun;
            angFriction = friction_WallRun;
            Vector3 tempForward = Vector3.Cross(Vector3.up, wr._wallNormal);
            Quaternion wallTilt = Quaternion.AngleAxis(angle_WallRun-90, tempForward);

            desiRotation = ResistAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * wallTilt * bodyDirection.rotation;
            movementForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.rolling)
        {

        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.sliding)
        {
            angFriction = friction_slide;
            spdMult_ang = turnMult_slide;
            // possibly frictionAngDeflect() #
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.prone)
        {
            // possibly frictionAngDeflect() #
            spdMult_ang = speedMult_Prone;
            angFriction = friction_Prone;
            desiRotation = Quaternion.AngleAxis(90, bodyDirection.right) * Quaternion.FromToRotation(Vector3.up, pm.slopeNormal+cm.SurfaceNormal) * bodyDirection.rotation;
            movementForces(0.6f);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.freefall)
        {

        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.walking)
        {
            spdMult_ang = baseSpdAng;
            angFriction = baseFricAng;
            
            float velMult = -Vector3.Dot(WallDistanceNormal, rb.linearVelocity.normalized);
            Quaternion tiltAway = Quaternion.identity;
            if (WallDistanceNormal.magnitude > 0 && velMult > 0)
            {
                //Debug.Log(WallDistanceNormal.magnitude);
                // tilt away from incoming collision/stepOn wall
                float progressRatio = WallDistanceNormal.magnitude; // how close to wall
                float aproachDot = Mathf.Abs(velMult);
                float finalAngle = Mathf.Lerp(angle_WallRun, angle_WallRunUp, aproachDot); // Final predicted angle when on wall
                float activeAngle = finalAngle * wallTiltAway.Evaluate(progressRatio);

                Vector3 normalAxis = Vector3.Cross(Vector3.up, WallDistanceNormal);
                tiltAway = Quaternion.FromToRotation(Vector3.up, WallDistanceNormal) * Quaternion.AngleAxis(activeAngle-90, normalAxis);
            }

            //tilt as result of resist
            //Vector3 resAxis = Vector3.Cross(ResistDirection, cm.wallNormal);
            //Quaternion resistRot = sm.resisting? Quaternion.AngleAxis( ,resAxis) : Quaternion.identity;

            desiRotation = ResistAngDeflect() * tiltAway * bodyDirection.rotation;
            movementForces(1);
            //pitchForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.air)
        {
            // GeneralLegDirection 
            spdMult_ang = speedMult_Air;
            angFriction = friction_Air;

            Quaternion tempRot;
            // tilt towards velocity direction
            float tempYvel = -rb.linearVelocity.y / maxYTiltSpeed;
            tempYvel = Mathf.Clamp(tempYvel, -1, 1);
            float mixDegreeRatio = yTiltIntenistyRatio.Evaluate(tempYvel);

            float flatSpeed = new Vector2(rb.linearVelocity.x,rb.linearVelocity.z).magnitude;
            mixDegreeRatio *= Mathf.Clamp(Mathf.Pow(flatSpeed / maxMultSpeed, 0.5f),0,1);
            Vector3 velCross = Vector3.Cross(rb.linearVelocity, Vector3.up).normalized; // axis to rotate around
            tempRot = Quaternion.AngleAxis(mixDegreeRatio * degreeMax, velCross);
            //Debug.Log("g " + mixDegreeRatio * degreeMax);

            //GeneralLegDirLength Mult by alignment
            float generalLMult = Mathf.Lerp(minlegDirectionMult, maxlegDirectionMult, Vector3.Dot(GeneralLegDirLength, rb.linearVelocity) / velExtendDiv);

            // merge with GeneralLegDirection
            Vector3 mergedDirection = tempRot * Vector3.up - GeneralLegDirLength * generalLMult;

            //apply
            tempRot = Quaternion.FromToRotation(Vector3.up, mergedDirection) * orientation.rotation;
            desiRotation = tempRot;
            //Debug.DrawRay(rb.worldCenterOfMass, mergedDirection * 3, Color.maroon, 1);
            movementForces(0.03f);
        }
    }

    private Quaternion ResistAngDeflect() 
    {
        //tilt opposite way when slowing down
        float accFriction = hh.ResistForces.magnitude / rb.mass;
        float deflectionAngle = Mathf.Atan(accFriction * deflectionMult / Physics.gravity.magnitude) * Mathf.Rad2Deg;//θ = arctan(a/g)
        //deflectionAngle *= deflectionMult;
        //Debug.Log(deflectionAngle);
        Vector3 tempAxis = Vector3.Cross(cm.SurfaceNormal, hh.heatFricWork.normalized).normalized;
        Quaternion deflectQuaternion = Quaternion.AngleAxis(deflectionAngle, tempAxis);
        return deflectQuaternion;
    }
}
