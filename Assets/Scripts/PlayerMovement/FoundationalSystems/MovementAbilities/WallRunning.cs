using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WallRunning : MonoBehaviour
{
    [Header("Variables")]
    [Header("Conditions")]
    [SerializeField] LayerMask whatIsGround;
    [SerializeField] float wallCheckDistance;
    [SerializeField] float enterMinDwnVel;
    [SerializeField] [Range(0,1)] float minTransVel;
    [SerializeField] float stateBoundAng;
    [SerializeField] float stateBoundBuffers;
    [Header("Constants")]
    [SerializeField] float enterTime;//bounce time
    [SerializeField] float velDelayTime;//bounce time
    [SerializeField] float wallStickForce; // stick when 90 degrees
    [SerializeField] float minAngleDif;
    [SerializeField] float fullAngMult;
    [SerializeField] float lesserAngMult;
    [SerializeField] float torqueMult;
    [SerializeField] float wallRunStrengthMax; // new # make mult depend off wall normal angle - consider "falling off" angled wall when 0 strength
    [SerializeField] float maxStrengthDecay; // max decay
    [SerializeField] float strengthRegen;
    [SerializeField] float strengthFuncBase;
    [SerializeField] float minYForceDecay;
    [SerializeField] float yForceMod;
    [SerializeField] float forceUpMult; //master up force
    [SerializeField] float forceDownMult; //master down force
    [SerializeField] float forceHoriMult; //master side force
    [SerializeField] float gravityCounterForce;
    [SerializeField] AnimationCurve gravMult; // sqash gravity effective area to small effective input area
    [SerializeField] float squashUpMod; // sqash inputdir towards vertical wall run force
    [SerializeField] float squashMult;
    [SerializeField] float uniDragPow;
    [SerializeField] float dragUpWall;// resistance -
    [SerializeField] float dragHoriWall;
    [SerializeField] float dragDownMult;
    [SerializeField] float dragMinimumMult;

    [Header("Impulses")]
    [SerializeField] float wallJumpUpForce;
    [SerializeField] float wallJumpOffForce;
    [SerializeField] float wallJumpAmount;
    [SerializeField] [Range(0,1)] float neutralJumpMult;
    [SerializeField] float SPBoostMult;
    [SerializeField] float SPVertRatio;
    [SerializeField] float enterBoostVert;
    [SerializeField] float enterBoostHori;
    [SerializeField] float enterTransImpulse;
    [SerializeField] float AddUpMod;
    [SerializeField] float AddUpOffsetMod;
    [SerializeField] float enterUpForce;
    [SerializeField] [Range(0,1)] float velocityRemoverMod;

    [Header("other")]
    [SerializeField] private float camTilt;
    [SerializeField] private float transBoostCD;
    [HideInInspector] public float exitWallTime;
    [HideInInspector] public float exitWallTimer;
    [HideInInspector] public bool bounce;
    [SerializeField] private float wallRunStrength;
    [SerializeField] private float overallStrengthDecay;
    [SerializeField] private float resultingStrengthMult;
    private float enterTimer;
    private float velDelayTimer;
    private float jumpRemaining;
    private float inputAlgn;
    private float oriDot;

    private Vector3 inputDir;
    private Vector3 wallInputDir;
    [HideInInspector] public Vector3 _wallNormal;
    [HideInInspector] public bool proximWall;
    [HideInInspector] public bool exitingWall;
    public WallState state;
    private Vector3 wallVel;
    private Vector3 lastWallVel;
    private Vector3 lastVel;
    private Vector3 lastNormal;

    private bool SPready;
    private bool hittingWall;
    private bool strengthRegenable;
    private bool canEnterBoost;
    private bool canTransBoost;
    private bool transition;

    [Header("Components")]
    [SerializeField] Transform orientation;
    [SerializeField] Transform left_Foot;
    [SerializeField] Transform right_Foot;
    [SerializeField] PlayerCam pc;

    private PlayerStateMachine sm;
    private Rigidbody rb;
    private Wedge wedge;
    private InputHandler ih;
    private PlayerColliderManager cm;
    private HeatHandler hh;
    private MainRagdollHandeler rh;

    public enum WallState
    {
        idle,
        neutral,
        upRunning,
        downRunning,
        horizontalRunning,
        exitingWall
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        sm = GetComponent<PlayerStateMachine>();
        wedge = GetComponent<Wedge>();
        ih = GetComponent<InputHandler>();
        cm = GetComponent<PlayerColliderManager>();
        hh = GetComponent<HeatHandler>();
        rh = GetComponent<MainRagdollHandeler>();

        lastVel = Vector3.zero;
        lastNormal = Vector3.zero;
        canEnterBoost = true;
        canTransBoost = true;
    }

    private void Update()
    {
        CheckForWall();
        if (proximWall)
            WallVars();
        StateMachine();

        resultingStrengthMult = 2 / (1 + Mathf.Pow(strengthFuncBase, -wallRunStrength)) - 1; // 2 / (1 + c ^ -x) - 1
    }

    private void FixedUpdate()
    {
        if (state == WallState.idle || state == WallState.exitingWall || state == WallState.neutral)
            return;
        
        WallRunMovement();
    }

    private void LateUpdate()
    {
        //save vel
        bool delay = cm.TouchingWall && state == WallState.idle || state == WallState.exitingWall;
        if (delay)
        {
            if (velDelayTimer > 0)
            { // stall updating lastVel
                velDelayTimer -= Time.deltaTime;
                return;
            }
            // else bypass
        }
        else
        {
            velDelayTimer = velDelayTime;
        }
        lastVel = rb.linearVelocity;
        lastNormal = _wallNormal;
    }

    private void CheckForWall()
    {
        if (cm.TouchingWall)
        {
            proximWall = true;
            _wallNormal = cm.wallNormal;
            hittingWall = false;
            return;
        }

        Vector3 WallCheckPos = (left_Foot.position + right_Foot.position) / 2;
        Vector3 dis = WallCheckPos - transform.position;
        
        RaycastHit feetWallHit,leftWallHit,rightWallHit,forwardWallHit,backWallHit;
        bool wallClose,wallForward,wallBack,wallRight,wallLeft;

        wallClose = Physics.Raycast(transform.position, dis, out feetWallHit, dis.magnitude, whatIsGround);
        wallForward = Physics.Raycast(WallCheckPos, orientation.forward, out forwardWallHit, wallCheckDistance, whatIsGround);
        wallBack = Physics.Raycast(WallCheckPos, -orientation.forward, out backWallHit, wallCheckDistance, whatIsGround);
        wallRight = Physics.Raycast(WallCheckPos, orientation.right, out rightWallHit, wallCheckDistance, whatIsGround);
        wallLeft = Physics.Raycast(WallCheckPos, -orientation.right, out leftWallHit, wallCheckDistance, whatIsGround);
        //Debug.DrawRay(WallCheckPos, orientation.forward * wallCheckDistance, Color.blueViolet, 3);
        //Debug.DrawRay(transform.position, dis, Color.yellowGreen, 3);

        hittingWall = wallClose || wallForward || wallBack || wallRight || wallLeft;

        if (hittingWall)
        {
            proximWall = true;

            float orientationDif = 2;
            Vector3 tempNormal = Vector3.zero;
            List<Vector3> normals = new List<Vector3>();
            if (wallClose)
            {
                normals.Add(feetWallHit.normal);
            }
            if (wallForward)
            {
                normals.Add(forwardWallHit.normal);
            }
            if (wallBack)
            {
                normals.Add(backWallHit.normal);
            }
            if (wallRight)
            {
                normals.Add(rightWallHit.normal);
            }
            if (wallLeft)
            {
                normals.Add(leftWallHit.normal);
            }

            for (int i = 0; i < normals.Count; i++)//check for case if multiple walls at once
            {
                float tempDif = Mathf.Abs(Vector3.Dot(orientation.forward, normals[i]));//the closer to 0 the more perpendicular
                //Debug.Log(tempDif);
                if (tempDif < orientationDif)
                {
                    orientationDif = tempDif;
                    tempNormal = normals[i];
                }
            }
            _wallNormal = tempNormal;
            return;
        }
        proximWall = false;
    }
    private void WallVars()
    {
        //get vars
        wallInputDir = ih.PlaneTwistDir(_wallNormal, ih.baseInputDir);//inputs rotated onto wall

        inputAlgn = Vector3.Angle(inputDir, Vector3.ProjectOnPlane(_wallNormal, Vector3.up)) / 90 - 1; // angle ratio -1 (away, down) to 1 (towards, up)
        wallVel = Vector3.ProjectOnPlane(rb.linearVelocity, _wallNormal);
        float velDot = Vector3.Dot(orientation.forward, wallVel);
        oriDot = Vector3.Dot(wallVel.normalized, cm.tangentWall) * Mathf.Abs(velDot) / velDot; // dot of input to wall velocity
    }

    private void StateMachine()
    {
        //reset counts
        if (cm.TouchingGround || sm.wedgeGrabing)
        {
            jumpRemaining = wallJumpAmount;
        }

        //get inputs direction
        inputDir = ih.baseInputDir;

        //transition
        bool currentVelPass = Vector3.Project(lastVel,Vector3.ProjectOnPlane(-cm.transNewNormal,lastNormal).normalized).magnitude > minTransVel;
        transition = cm.MultiContact && currentVelPass;
        
        if (state == WallState.neutral)
        {
            if (ih.ikeySPACE && !ih.activatedSPACE && proximWall) // check inputs and if feet in proximity raycast#
            {
                ih.activatedSPACE = true;
                WallJump();
                return;
            }
            LeaveCheck();
            return;
        }

        if (state == WallState.upRunning || state == WallState.downRunning || state == WallState.horizontalRunning)
        {
            if (ih.ikeySPACE && !ih.activatedSPACE && proximWall) // check inputs and if feet in proximity raycast#
            {
                ih.activatedSPACE = true;
                WallJump();
                return;
            }

            StateCheck();

            if (state != WallState.downRunning)
                return;

            if (inputAlgn < 0)
            {
                sm.wallRunningDown = true;
                sm.wallResistDown = false;
            }
            else
            {
                sm.wallResistDown = true;
                sm.wallRunningDown = false;
            }
            return;
        }
        else
        {
            Invoke(nameof(RegenStrength), 0.2f);
        }

        if (state == WallState.exitingWall)
        {
            //additonal SP forces
            if (ih.rkeySPACE && SPready)
            {
                SPready = false;
                ih.rkeySPACE = false;
                //add force
                Vector3 boostDir = inputDir;
                if (rb.linearVelocity.y > 0)
                    boostDir = (boostDir + Vector3.up * SPVertRatio).normalized;
                rb.AddForce(boostDir * ih.acuSPACE * SPBoostMult, ForceMode.Impulse);
            }

            ExitChecks();
            return;
        }

        //from other into wall
        if (cm.TouchingGround || sm.sliding || sm.rolling || wedge.holding)
        {
            enterTimer = enterTime;
            return;
        }
        if (proximWall)
        {
            //delay on enter
            if (ih.ikeySPACE)
            {
                bounce = true;
            }
            else if (!bounce && jumpRemaining > 0)
            {
                StateCheck();
            }
            if (jumpRemaining > 0)
            {
                enterTimer -= Time.deltaTime;
                if (bounce && enterTimer < 0)
                {
                    StateCheck();
                }
            }
            else// no jumps left
            {
                state = WallState.neutral;
            }
        }
        else
            enterTimer = enterTime;
    }
    private void StateCheck()
    {
        //wall running state
        if (state == WallState.exitingWall)
            return;
        if (LeaveCheck())
            return;

        lastWallVel = Vector3.ProjectOnPlane(lastVel, _wallNormal); // project last velocity onto wall

        bool wallNormaled = cm.wallNormal != Vector3.zero;

        // Entering wall run and changing between wall states
        float tempAngle = 90 - Vector3.Angle(lastWallVel, cm.upWall); // negative is down
        float extraAng = stateBoundBuffers;
        if (state == WallState.idle) // first enter
            extraAng = 0;

        bool upCon = state != WallState.upRunning && tempAngle > extraAng + stateBoundAng;
        bool downCon = state != WallState.downRunning && wallNormaled && tempAngle < -(extraAng + stateBoundAng);
        bool horiCon = (state != WallState.horizontalRunning) && tempAngle > extraAng - stateBoundAng && tempAngle < -extraAng + stateBoundAng;
        bool firstEnter = state == WallState.idle;
        bool upBounded = firstEnter && rb.linearVelocity.y > -enterMinDwnVel; //only when not wallrunning enter
        if ((wallNormaled && upCon) || (downCon && upBounded))
        {
            StartUpRun();
            if (firstEnter) EnterBoost();
            return;
        }
        else if (downCon)
        {
            StartDownRun();
            return;
        }
        else if (wallNormaled && horiCon)
        {
            StartWallRun();
            if (firstEnter) EnterBoost();
            return;
        }

        // Transition from wall to wall boost
        bool conditions = cm.TouchingWall && transition;
        if (conditions)
        {
            TransitionBoost();
            CamWallTilt();
        }
        return;
    }

    private bool LeaveCheck()
    {
        bool conditions = !proximWall || cm.TouchingGround || wedge.holding || wedge.exitingWedge || sm.rolling || sm.sliding;
        if (conditions)
        {
            ExitWall();
            return true;
        }
        return false;
    }

    private Vector3 AntiAngVelStick()
    {
        //get mag torque and calc force from wall to counter
        Vector3 angVel = rb.angularVelocity;
        float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.up, angVel.normalized), _wallNormal, angVel.normalized) * (90 + minAngleDif) / 90 * Mathf.Deg2Rad;
        float magnit = Mathf.Cos(angle) * angVel.magnitude * fullAngMult;
        if (angle < 0)
            magnit *= lesserAngMult;
        if (magnit < 0)
            magnit = 0;
        Vector3 addVector = -_wallNormal * magnit;
        return addVector;
    }

    private Vector3 OffWallTorque(Vector3 force)
    {
        //get torque required to counter flattening caused by normal force
        Vector3 wallForce = Vector3.Project(force, _wallNormal);
        float tempDot = Vector3.Dot(transform.up, wallForce);
        if (tempDot < 0) // flip torque direction
            wallForce *= -1;
        Vector3 addTorque = Vector3.Cross(transform.up, wallForce) * torqueMult;
        return addTorque;
    }

    private void ExitChecks()
    {
        if (exitWallTimer > 0)
            exitWallTimer -= Time.deltaTime;

        if (exitWallTimer <= 0)
        {
            exitingWall = false;
            state = WallState.idle;
        }
    }
    private void StartWallRun()
    {
        state = WallState.horizontalRunning;

        sm.wallRunningDown = false;
        sm.wallResistDown = false;
        sm.wallRunningUp = false;
        sm.wallRunning = true;
        CamWallTilt();
    }

    private void StopWallRun()
    {
        sm.wallRunningDown = false;
        sm.wallResistDown = false;
        sm.wallRunningUp = false;
        sm.wallRunning = false;

        pc.RemoveTilt(GetHashCode());
    }

    private void StartUpRun()
    {
        state = WallState.upRunning;

        sm.wallRunningDown = false;
        sm.wallResistDown = false;
        sm.wallRunning = true;
        sm.wallRunningUp = true;
        CamWallTilt();
    }

    private void StartDownRun()
    {
        state = WallState.downRunning;

        sm.wallRunningUp = false;
        sm.wallRunning = true;
        CamWallTilt();
    }
    private void WallRunMovement()
    {
        Vector3 netForce = Vector3.zero;

        //stick forces
        Vector3 stickForce = (1 + Vector3.Dot(Vector3.up, _wallNormal) * resultingStrengthMult) * wallStickForce * -_wallNormal; // stronger stick on tilted wall
        if (rh.AngularDif > minAngleDif)
            stickForce += AntiAngVelStick();
        netForce += stickForce;

        // resistance
        Vector3 netResist;
        Vector3 velVert = Vector3.Project(rb.linearVelocity, cm.upWall);
        float velAng = 1 - Vector3.Angle(wallInputDir, velVert.normalized)/90;
        // resistance vertical
        float drag = dragUpWall;
        if (velVert.y < 0)
            drag = dragDownMult;
        float applyDragMult;
        float modApply = -Mathf.Pow(1 - resultingStrengthMult, uniDragPow);
        applyDragMult = (velAng < 0) ? velAng : modApply;
        netResist = drag * applyDragMult * (Mathf.Pow(velVert.magnitude, 2) + dragMinimumMult) * velVert.normalized;

        Vector3 velHori = Vector3.Project(rb.linearVelocity, cm.tangentWall);
        velAng = 1 - Vector3.Angle(wallInputDir, velHori.normalized)/90;
        applyDragMult = (velAng < 0) ? velAng : modApply;
        // resistance horizontal
        netResist += dragHoriWall * applyDragMult * (velHori.magnitude + dragMinimumMult) * velHori.normalized;

        netForce += netResist;
        
        // end resistance
        //Debug.DrawRay(transform.position, netResist, Color.blueViolet, 3);


        float upAng;
        if (wallInputDir.magnitude == 0)
            upAng = 0;
        else
            upAng = 1 - Vector3.Angle(wallInputDir, cm.upWall)/90;

        //gravity reduc
        float forceMult = gravMult.Evaluate(upAng);
        netForce += resultingStrengthMult * gravityCounterForce * forceMult * cm.upWall;

        // wall run force
        float strechAlgn = inputAlgn * Mathf.PI / 2;
        float totalMult = Mathf.Cos(Mathf.Abs(strechAlgn) * Mathf.PI / 2) * forceHoriMult;
        if (strechAlgn < 0)
            totalMult += Mathf.Sin(-strechAlgn) * forceDownMult;
        else
            totalMult += Mathf.Sin(strechAlgn) * forceUpMult;
        float sqeezeAng = upAng * Mathf.Pow(Mathf.Abs(upAng), squashUpMod - 1);
        Vector3 squeezedDir = (wallInputDir + sqeezeAng * squashMult * cm.upWall).normalized; // blend in more up dir when input near up etc
        netForce += squeezedDir * resultingStrengthMult * totalMult;

        //apply
        if (!float.IsNaN(netForce.x))
        {
            rb.AddForce(netForce, ForceMode.Force);
            hh.AddContactFrictionForce(netForce);

            //help out MainRagdollHandler desi rotation
            rb.AddTorque(OffWallTorque(netForce), ForceMode.Force);
        }

        //resulting strength change
        StrengthCalcs(netForce.y);
    }

    private void StrengthCalcs(float forceY)
    {
        StrengthMultCalc(forceY);

        if (strengthRegenable)
            RegenStrength();

        if (wallRunStrength > 0)
            wallRunStrength -= Time.fixedDeltaTime * overallStrengthDecay;
        
        wallRunStrength = Mathf.Clamp(wallRunStrength, 0, wallRunStrengthMax);
    }
    private void RegenStrength()
    {
        if (((proximWall && !cm.TouchingGround) || wallRunStrength >= wallRunStrengthMax) && !strengthRegenable)
            return;

        wallRunStrength += strengthRegen * Time.fixedDeltaTime;
    }

    private void StrengthMultCalc(float forceY)
    {
        forceY -= minYForceDecay;
        if (forceY <= 0)
        {
            overallStrengthDecay = 0;
            strengthRegenable = true;
            return;
        }

        float forceMult = 2 / (1 + Mathf.Pow(yForceMod, -forceY)) - 1;
        overallStrengthDecay = forceMult * maxStrengthDecay;
        strengthRegenable = false;
        //Debug.Log(forceY + " s " + forceMult);
    }

    public void WallJump()
    {
        SPready = true;//engage additional upward forces
        if (jumpRemaining > 0)
            jumpRemaining -= 1;
        
        ExitWall();

        Vector3 forceToApply = Vector3.up * wallJumpUpForce + _wallNormal * wallJumpOffForce; //#
        //Debug.Log(forceToApply.magnitude);
        if (jumpRemaining > 0)
        {
            jumpRemaining -= 1;
            forceToApply *= neutralJumpMult;
        }
        //add force
        rb.AddForce(forceToApply, ForceMode.Impulse);
    }

    private void ExitWall()
    {
        Debug.Log("exitWall");
        state = WallState.exitingWall;
        exitingWall = true;
        exitWallTimer = exitWallTime;

        //resets
        bounce = false;
        StopWallRun();
    }

    private void EnterBoost()
    {
        if (!canEnterBoost)
        {
            StartCoroutine(ResetEnterBoost());
            return;
        }
        canEnterBoost = false;
        StartCoroutine(ResetEnterBoost());

        Vector3 boostDir = ih.PlaneTwistDir(_wallNormal, ih.lastInputDir);
        Vector3 applyForce = CalcBoost(_wallNormal, boostDir);

        //Check if run direction opposes current vel horizontaly
        Vector3 tempDir = boostDir + ih.lastInputDir * 0.1f;
        bool backF = Vector2.Dot(new Vector2(lastVel.x,lastVel.z), new Vector2(tempDir.x,tempDir.z)) < 0;
        if (backF)
        {
            applyForce = Vector3.ProjectOnPlane(applyForce,cm.tangentWall);
        }

        applyForce *= resultingStrengthMult;
        //Debug.DrawRay(transform.position, -boostNormal, Color.black, 3);
        
        Debug.Log("ent boost " + applyForce + state);

        //Add Force
        if (!float.IsNaN(applyForce.x))
            rb.AddForce(applyForce, ForceMode.Impulse);
        //Debug.DrawRay(transform.position, applyForce, Color.darkGreen, 3);

        //set vars
        lastVel = rb.linearVelocity;
    }

    private Vector3 CalcBoost(Vector3 _boostNormal, Vector3 _boostDir)
    {
        Vector3 netForce = Vector3.zero;
        Vector3 projVel = Vector3.ProjectOnPlane(lastVel, _boostDir);
        //Debug.DrawRay(transform.position, projVel, Color.blue, 3);

        // Add Force in input Dir
        float boostMult = Mathf.Lerp(enterBoostHori, enterBoostVert, Mathf.Abs(inputAlgn));
        netForce += _boostDir * boostMult;
        //redirect some unaligned/perpendicular velocity to input direction
        float delMult = Mathf.Pow(projVel.magnitude + 1, velocityRemoverMod) - 1;
        Vector3 delForce = projVel.normalized * delMult;
        netForce -= Vector3.ProjectOnPlane(lastVel.normalized * delMult, _boostNormal);//remove some of other velocities
        //Debug.DrawRay(transform.position, subtract, Color.blue, 3);
        netForce += _boostDir * delForce.magnitude;//boost from removed velocity
        Vector3 flatLastVel = Vector3.ProjectOnPlane(lastVel, cm.upWall);
        //The more misaligned the enter velocity from the wall normal, sideways(high scaling) and vertically(low scaling) -> 0
        float additionalMult = Mathf.Pow(Vector3.Angle(flatLastVel, _boostNormal)/180,AddUpMod); // 1 - 0
        additionalMult *= Mathf.Pow(1 - Vector3.Angle(lastVel, flatLastVel)/180,AddUpOffsetMod); // 1 - 0
        netForce += additionalMult * enterUpForce * cm.upWall; // additional up force
        return netForce;
    }

    private IEnumerator ResetEnterBoost()
    {
        yield return new WaitForSeconds(Time.fixedDeltaTime);
        canEnterBoost = true;
    }

    private void TransitionBoost()
    {
        //transition from one wall to another abruptly
        if (_wallNormal == lastNormal)
            return;

        if (!canTransBoost)
        {
            StartCoroutine(ResetTransitionBoost());
            return;
        }
        canTransBoost = false;
        StartCoroutine(ResetTransitionBoost());

        Vector3 boostNormal = cm.transNewNormal;

        //Calc transition Dir to not be towards last wall
        Vector3 transLastIDir = ih.lastInputDir;
        Vector3 validTransDir = Vector3.ProjectOnPlane(lastNormal,boostNormal).normalized;//direction away from corner on new face
        if (Vector3.Dot(validTransDir,transLastIDir) < 0)
        {
            transLastIDir = Vector3.Project(transLastIDir,boostNormal).normalized;
        }
        Vector3 boostDir = ih.PlaneTwistDir(boostNormal, transLastIDir);
        Vector3 applyForce = CalcBoost(boostNormal, boostDir);

        //Additional repulsive force away from corner
        applyForce += enterTransImpulse * validTransDir;

        applyForce *= Mathf.Clamp(1 - Vector3.Dot(boostNormal, lastNormal),0,1);//force maximum when 90 degree else smaller

        applyForce *= resultingStrengthMult;

        Debug.Log("trans boost " + applyForce + state);

        //Add Force
        //Debug.DrawRay(transform.position, applyForce, Color.darkGreen, 3);
        if (!float.IsNaN(applyForce.x))
            rb.AddForce(applyForce, ForceMode.Impulse);

        //set vars
        lastVel = rb.linearVelocity;
    }

    private IEnumerator ResetTransitionBoost()
    {
        yield return new WaitForSeconds(transBoostCD);
        canTransBoost = true;
    }

    private void CamWallTilt()
    {
        Vector3 tempTangent = Vector3.Cross(Vector3.up, _wallNormal);
        Vector3 newAxis = Quaternion.AngleAxis(camTilt, tempTangent) * Vector3.up;
        pc.DoTilt(newAxis, 1, GetHashCode());
    }
    
}
