using UnityEngine;
using DG.Tweening;

public class SlideRoll : PhysicsBody
{
    [Header("SlideRoll")]
    [SerializeField] float rollForce;
    [SerializeField] float upForceRemMult;// 0 - 1
    [SerializeField] float StickForce;
    [SerializeField] float exitTimeBase;
    [SerializeField] float maxRollTime;
    [SerializeField] float minRollTime;
    [SerializeField] float detachTime;
    [SerializeField] float resistRemovMult;// 0 - 1
    [SerializeField] float slideFuncBase;// 1 -
    [SerializeField] float slideFuncCrit;
    [SerializeField] float gravMult;
    [SerializeField] float slopeMult;
    [SerializeField] AnimationCurve normalTiltGraph;

    private bool canSlideRoll;
    private float detachTimer;
    private float exitTimer;
    private float rollTimer;
    private float applyRatio;
    [HideInInspector] public Vector3 moveDirection;
    private Vector3 spin_Axis;
    private Vector3 checkWallNormal;
    [SerializeField] AnimationCurve rollCurve;

    [Header("Components")]
    private PlayerStateMachine sm;
    private PlayerCam pc;
    private PlayerMovement pm;
    private WallRunning wr;
    private HeatHandler hh;

    public SRState state;

    public enum SRState
    {
        idle,
        rolling,
        sliding,
        exiting
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        sm = GetComponent<PlayerStateMachine>();
        pc = cam.GetComponent<PlayerCam>();
        ih = GetComponent<InputHandler>();
        ff = GetComponent<FreeFall>();
        cm = GetComponent<PlayerColliderManager>();
        pm = GetComponent<PlayerMovement>();
        wr = GetComponent<WallRunning>();
        hh = GetComponent<HeatHandler>();
    }

    private void Update()
    {
        StateMachine();
    }

    private void StateMachine()
    {
        //checking if on surface
        if (cm.Grounded || cm.TouchingSurface)
        {
            detachTimer = 0;
            canSlideRoll = true;
        }
        else if (canSlideRoll && detachTimer < detachTime)
        {
            detachTimer += Time.deltaTime;
        }
        else
        {
            canSlideRoll = false;
        }

        if (state == SRState.idle)
        {
            //enter checks
            if ((ih.keySHIFT || ih.heldSHIFT) && canSlideRoll)
            {
                if (sm.freeFalling || sm.standingUp)
                {
                    return;
                }
                ih.activatedSHIFT = true;
                StartSlide();
            }
            return;
        }
        if (state == SRState.exiting)
        {
            //exit timer
            if (exitTimer > 0)
                exitTimer -= Time.deltaTime;
            else
            {
                state = SRState.idle;
            }

            if (ih.keySHIFT && !ih.activatedSHIFT && canSlideRoll)
            {
                ih.activatedSHIFT = true;
                StartRoll(1);
            }

            return;
        }
        if (state == SRState.rolling)
        {

            if (!cm.Grounded && !cm.TouchingSurface)//check if in air
            {
                sm.rolling = false;
                state = SRState.idle;
                //stop crouch
                cm.ChangeCol(PlayerColliderManager.ActiveCol.Capsule);
                //playerBody.localScale = new Vector3(playerBody.localScale.x, sm.startYScale, playerBody.localScale.z);

                ff.enterFreeFall();
            }

            if (rollTimer > 0)
                rollTimer -= Time.deltaTime;
            else
            {
                StopRoll();
            }

            return;
        }
        if (state == SRState.sliding)
        {
            if (wr.proximWall && !cm.Grounded && ih.ikeySPACE && !ih.activatedSPACE)//slide wall jump
            {
                ih.activatedSPACE = true;
                wr.WallJump();
            }

            if (!ih.heldSHIFT || !canSlideRoll)
            {
                StopSliding();
            }
            return;
        }
    }

    private void FixedUpdate()
    {
        //roll movement
        if (state == SRState.rolling)
            RollMovement();
        else if (state == SRState.sliding)
        {
            SlideMovement();
        }
    }

    //add HUD invincibility indicator for all rolls
    public void StartRoll(float ratio)
    {
        cm.ChangeCol(PlayerColliderManager.ActiveCol.Sphere);//shrink
        sm.rolling = true;
        ih.activatedSHIFT = true;
        state = SRState.rolling;

        ratio = Mathf.Clamp(ratio,0,1);//how much already complete#
        moveDirection = ih.PlaneTwistDir(cm.SurfaceNormal, ih.baseInputDir);//set direction
        spin_Axis = Quaternion.AngleAxis(90, cm.SurfaceNormal) * moveDirection.normalized;
        //Debug.DrawRay(transform.position, moveDirection * 5, Color.red, 1);
        //calculate time
        float currentRollTime = Mathf.Lerp(minRollTime, maxRollTime, ratio);
        rollTimer = currentRollTime;
        //Debug.Log(rollTimer + " seconds");
        applyRatio = (maxRollTime - rollTimer) / maxRollTime;
        DOTween.To(() => applyRatio, x => applyRatio = x, 1, currentRollTime).SetEase(rollCurve);

        //camera effects
        pc.DoRoll(spin_Axis, currentRollTime);
    }

    private void RollMovement()
    {
        //calc spin
        Vector3 orth_forward = playerBody.forward;
        Vector3.OrthoNormalize(ref spin_Axis, ref orth_forward);

        Vector3 netForce = moveDirection.normalized * rollForce;//base boost force
        netForce.y -= netForce.y * upForceRemMult;
        netForce -= cm.SurfaceNormal * StickForce;//force towards surface
        //addforce
        rb.AddForce(netForce, ForceMode.Force);
        hh.AddContactFrictionForce(netForce);

        desiRotation = Quaternion.AngleAxis(360 * applyRatio, spin_Axis) * orientation.rotation;
        movementForces(0.5f);
    }

    private void StopRoll()
    {
        if (ih.heldSHIFT)
        {
            StartSlide();
        }
        else
        {
            cm.ChangeCol(PlayerColliderManager.ActiveCol.Capsule);

            exitTimer = exitTimeBase;
            //rb.angularVelocity = Vector3.zero;
            state = SRState.exiting;
        }
        sm.rolling = false;
    }

    public void StartSlide()
    {
        //camera effects
        NormalChange();
        //add other#

        rb.angularVelocity *= 0.2f;
        rb.linearVelocity *= 1.2f;//speed boost
        moveDirection = ih.PlaneTwistDir(cm.SurfaceNormal, ih.baseInputDir);//save direction
        cm.ChangeCol(PlayerColliderManager.ActiveCol.Sphere);//shrink
        state = SRState.sliding;
        sm.sliding = true;
        ih.activatedSHIFT = true;
    }
    private void CamNormalTilt()
    {
        float newAngle = normalTiltGraph.Evaluate(Vector3.Angle(Vector3.up, cm.SurfaceNormal)/180) * 180; // transform current difference angle along graph
        Vector3 tempTangent = Vector3.Cross(Vector3.up, cm.SurfaceNormal);
        Vector3 newAxis;
        if (tempTangent == Vector3.zero)
            newAxis = Vector3.Dot(Vector3.up, cm.SurfaceNormal) * Vector3.up;
        else
            newAxis = Quaternion.AngleAxis(newAngle, tempTangent) * Vector3.up;
        pc.DoTilt(newAxis, 2, this);
    }

    private void NormalChange()
    {
        checkWallNormal = cm.SurfaceNormal;
        CamNormalTilt();
    }

    private void SlideMovement()
    {
        sm.slidingOnSlope = cm.SlopeAngle() > pm.minSlopeAngle;

        angFriction = 50; // # temporary
        spdMult_ang = 30; // # temporary
        
        if (checkWallNormal != cm.SurfaceNormal)
            NormalChange();
        
        Vector3 slideTiltAxis = Vector3.Cross(transform.rotation * Vector3.forward, cm.SurfaceNormal).normalized;
        desiRotation = Quaternion.AngleAxis(45, slideTiltAxis) * Quaternion.FromToRotation(Vector3.up, cm.SurfaceNormal) * orientation.rotation;//set lean back when sliding
        //Debug.DrawRay(transform.position, desiRotation * Vector3.up * 5, Color.black, 0.1f);

        //apply forces
        Vector3 netForce = Vector3.zero;
        
        Vector3 resistForce = -rb.linearVelocity * rb.linearDamping + pm.LinearFFrictForce + Physics.gravity;
        if (Vector3.Dot(resistForce.normalized, moveDirection) < 0)//anti resist force
        {
            //calculate force that cancels some forces that are perpendicular to moveDirection
            float velMult = Vector3.Project(rb.linearVelocity, moveDirection).magnitude;
            velMult = 1 / (1 + Mathf.Pow(slideFuncBase, -velMult + slideFuncCrit));// 1 / (1 + c ^ -(x - b))
            resistForce = -Vector3.Project(resistForce, Quaternion.AngleAxis(90, cm.SurfaceNormal) * moveDirection) * velMult;
            resistForce -= Vector3.Project(rb.linearVelocity, resistForce.normalized) * velMult;
            resistForce += Physics.gravity * (1 - velMult) * gravMult; //punish force

            if (resistForce.magnitude > 500)
            {
                resistForce = resistForce/resistForce.magnitude * 500;
            }
            netForce += resistForce * resistRemovMult;

            //Debug.DrawRay(transform.position, resistForce, Color.blue, 2);
        }

        float tempAngle = cm.SlopeAngle();
        if (tempAngle < pm.maxSlopeAngle && tempAngle > pm.minSlopeAngle)//slope accel
        {
            Vector3 slopeNormal2d = new Vector3(pm.slopeNormal.x, 0, pm.slopeNormal.z).normalized;
            Vector3 slopeForce = Vector3.ProjectOnPlane(slopeNormal2d, cm.SurfaceNormal).normalized * slopeMult * Mathf.Sin(tempAngle * 2 * Mathf.Deg2Rad);
            netForce += slopeForce;
            //Debug.DrawRay(transform.position, slopeForce * 2, Color.blue);
            //Debug.DrawRay(transform.position, Vector3.ProjectOnPlane(slopeNormal2d, cm.wallNormal).normalized * 2, Color.green);
        }
        netForce -= cm.SurfaceNormal * StickForce;
        rb.AddForce(netForce, ForceMode.Force);//force towards surface
        hh.AddContactFrictionForce(netForce);

        movementForces(1);
        angularResistance();
    }

    private void StopSliding()
    {
        cm.ChangeCol(PlayerColliderManager.ActiveCol.Capsule);
        sm.sliding = false;
        sm.slidingOnSlope = false;
        exitTimer = exitTimeBase;
        state = SRState.exiting;
        pc.RemoveTilt(this);

        //suck to wall
        rb.AddForce(-cm.SurfaceNormal, ForceMode.Impulse);
    }
/*
    private void freeze()
    {
        if (!sm.accelRail && !sm.grinding)//if not on rail
        {
            rb.angularVelocity = Vector3.zero;//remove spin
            rb.maxAngularVelocity = angularMaxOG;//default max angular velocity
            rb.MoveRotation(Quaternion.identity);
        }
        //stop crouch
        cm.changeCol(PlayerColliderManager.ActiveCol.Capsule);
        //playerBody.localScale = new Vector3(playerBody.localScale.x, sm.startYScale, playerBody.localScale.z);
    }
    */
}
