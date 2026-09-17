using UnityEngine;

public class MainRagdollHandeler : PhysicsBody
{
    [Header("MainRagdollHandeler")]

    [SerializeField] float baseSpdAng;
    [SerializeField] float baseFricAng;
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
    [SerializeField] float speedMult_Prone;
    [SerializeField] float friction_Prone;
    [SerializeField] float maxYTiltSpeed;
    [SerializeField] AnimationCurve yTiltIntenistyRatio;
    [SerializeField] float maxMultSpeed;
    [SerializeField] float degreeMax; // degrees 0 - 90
    [SerializeField] float legDirectionStrength;
    [SerializeField] float deflectionMult;
    public float AngularSet;
    [SerializeField] AnimationCurve wallTiltAway; // 0 - 1

    [HideInInspector] public float AngularDif;
    [HideInInspector] public Vector3 FixedRbNetAccel {get; private set;}
    [HideInInspector] public Vector3 GeneralLegDirection;
    [HideInInspector] public Vector3 WallDistanceNormal; // projected, magnitude inidcates distance ratio 0 - 1, when foot running towards wall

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
        GeneralLegDirection = Vector3.zero;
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
            desiRotation = frictionAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * Quaternion.AngleAxis(angle_WallRunUp-90, tempSide) * bodyDirection.rotation;
            movementForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallresistdown)
        {
            spdMult_ang = speedMult_WallRun;
            angFriction = friction_WallRun;
            Vector3 tempSide = Vector3.Cross(Vector3.up, wr._wallNormal);
            desiRotation = frictionAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * Quaternion.AngleAxis(angle_WallResDwn-90, tempSide) * bodyDirection.rotation;
            movementForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.wallrunningdown)
        {
            spdMult_ang = speedMult_WallRun;
            angFriction = friction_WallRun;
            Vector3 tempSide = Vector3.Cross(Vector3.up, wr._wallNormal);
            Quaternion flipRot = Quaternion.FromToRotation(Vector3.Reflect(bodyDirection.rotation * Vector3.forward, wr._wallNormal), bodyDirection.rotation * Vector3.forward);
            desiRotation = frictionAngDeflect() * flipRot * Quaternion.FromToRotation(Vector3.up, wr._wallNormal)  * Quaternion.AngleAxis(angle_WallRunDwn-90, tempSide) * bodyDirection.rotation;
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
            desiRotation = frictionAngDeflect() * Quaternion.FromToRotation(Vector3.up, wr._wallNormal) * Quaternion.AngleAxis(angle_WallRun-90, tempForward) * bodyDirection.rotation;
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
            // possibly frictionAngDeflect() #
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.prone)
        {
            // possibly frictionAngDeflect() #
            spdMult_ang = friction_Prone;
            angFriction = speedMult_Prone;
            desiRotation = Quaternion.AngleAxis(90, bodyDirection.right) * Quaternion.FromToRotation(Vector3.up, pm.slopeNormal) * bodyDirection.rotation;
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

            desiRotation = frictionAngDeflect() * tiltAway * bodyDirection.rotation;
            movementForces(1);
            //pitchForces(1);
            angularResistance();
        }
        //
        else if (sm.CurrentStateKey == PlayerStateMachine.EMovementState.air)
        {
            // GeneralLegDirection 
            spdMult_ang = baseSpdAng;
            angFriction = 0;

            Quaternion tempRot;
            // tilt towards velocity
            float tempYvel = -rb.linearVelocity.y / maxYTiltSpeed;
            tempYvel = Mathf.Clamp(tempYvel, -1, 1);
            float mixDegreeRatio = yTiltIntenistyRatio.Evaluate(tempYvel);

            float flatSpeed = new Vector3(rb.linearVelocity.x,0,rb.linearVelocity.z).magnitude;
            mixDegreeRatio *= Mathf.Clamp(Mathf.Pow(flatSpeed / maxMultSpeed, 0.5f),0,1);
            Vector3 velCross = Vector3.Cross(rb.linearVelocity, Vector3.up); // axis to rotate around
            tempRot = Quaternion.AngleAxis(mixDegreeRatio * degreeMax, velCross);

            // merge with GeneralLegDirection
            Vector3 mergedDirection = tempRot * Vector3.up - GeneralLegDirection * legDirectionStrength;

            //apply
            tempRot = Quaternion.FromToRotation(Vector3.up, mergedDirection) * orientation.rotation;
            desiRotation = tempRot;
            //Debug.DrawRay(rb.worldCenterOfMass, Quaternion.AngleAxis(mixDegree * degreeMax, velCross) * Vector3.up * 3, Color.maroon);
            movementForces(0.2f);
        }
    }

    private Quaternion frictionAngDeflect() 
    {
        //tilt opposite way when slowing down
        float accFriction = hh.heatNegative.magnitude / Time.fixedDeltaTime; //a = v delta / t delta
        float deflectionAngle = Mathf.Atan(accFriction * deflectionMult / Physics.gravity.magnitude) * Mathf.Rad2Deg;//θ = arctan(a/g)
        //deflectionAngle *= deflectionMult;
        //Debug.Log(deflectionAngle);
        Vector3 tempAxis = Vector3.Cross(cm.wallNormal, hh.heatNegative.normalized).normalized;
        Quaternion deflectQuaternion = Quaternion.AngleAxis(deflectionAngle, tempAxis);
        return deflectQuaternion;
    }
}
