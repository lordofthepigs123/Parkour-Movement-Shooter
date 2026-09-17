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
    [SerializeField] float enterMinVel;
    [SerializeField] float enterMinDwnVel;
    [SerializeField] [Range(0,1)] float minTransDot;
    [SerializeField] float stateBoundAng;
    [SerializeField] float stateBoundBuffers;
    [Header("Constants")]
    [SerializeField] float enterTime;//bounce time
    [SerializeField] float gravityCounterForce;
    [SerializeField] float wallStickForce; // stick when 90 degrees
    [SerializeField] float stickAngleMult; // base add of wallStickForce
    [SerializeField] float minAngleDif;
    [SerializeField] float fullAngMult;
    [SerializeField] float lesserAngMult;
    [SerializeField] float wallRunStrengthMax; // new # make mult depend off wall normal angle - consider "falling off" angled wall when 0 strength
    [SerializeField] float maxStrengthDecay; // max decay
    [SerializeField] float sideStrengthDecay; // minimum input decay
    [SerializeField] float strengthRegen;
    [SerializeField] float strengthFuncBase;
    [SerializeField] float sideToUpThold; // 0 -
    [SerializeField] float forceUpMult; //master up force
    [SerializeField] float forceDownMult; //master down force
    [SerializeField] float forceHoriMult; //master side force
    [SerializeField] float wallHoriStrech; //decrease vert mult dot, increase hori dot  1 -
    [SerializeField] float bevelGrav; // bevel gravity effective area 1 - 
    [SerializeField] float uniDragPow;
    [SerializeField] float dragUpWall;// resistance -
    [SerializeField] float dragHoriWall;
    [SerializeField] float dragDownMult;
    [SerializeField] float dragMinimumMult;

    [Header("Impulses")]
    [SerializeField] float forceRemoverMod;
    [SerializeField] float wallJumpUpForce;
    [SerializeField] float wallJumpOffForce;
    [SerializeField] float wallJumpAmount;
    [SerializeField] [Range(0,1)] float neutralJumpMult;
    [SerializeField] float SPBoostMult;
    [SerializeField] float SPVertRatio;
    [SerializeField] float enterBoostVert;
    [SerializeField] float enterBoostHori;
    [SerializeField] float enterUpMult;
    [SerializeField] float velocityRemoverMod;

    [Header("other")]
    [SerializeField] float maxCamTilt;
    [HideInInspector] public float exitWallTime;
    [HideInInspector] public float exitWallTimer;
    [HideInInspector] public bool bounce;
    [SerializeField] private float wallRunStrength;
    [SerializeField] private float overallStrengthDecay;
    [SerializeField] private float resultingStrengthMult;
    private float enterTimer;
    private float jumpRemaining;
    private float wallDot;
    private float inputDot;
    private float oriDot;

    private Vector3 inputDir;
    private Vector3 wallInputDir;
    [HideInInspector] public Vector3 _wallNormal;
    [HideInInspector] public bool proximWall;
    [HideInInspector] public bool exitingWall;
    [HideInInspector] public WallState state;
    private Vector3 wallVel;
    private Vector3 lastWallVel;
    private Vector3 lastVel;

    private bool wallForward;
    private bool wallBack;
    private bool wallLeft;
    private bool wallRight;
    private bool SPready;
    private bool hittingWall;
    private bool strengthRegenable;
    private bool canEnterBoost;

    [Header("Components")]
    [SerializeField] Transform orientation;
    [SerializeField] ComboCounter cc;
    [SerializeField] PlayerCam cam;

    private PlayerStateMachine sm;
    private Rigidbody rb;
    private Wedge wedge;
    private InputHandler ih;
    private PlayerColliderManager cm;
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
        rh = GetComponent<MainRagdollHandeler>();

        lastVel = Vector3.zero;
    }

    private void Update()
    {
        CheckForWall();
        if (proximWall)
            wallVars();
        StateMachine();

        resultingStrengthMult = 2 / (1 + Mathf.Pow(strengthFuncBase, -wallRunStrength)) - 1; // 2 / (1 + c ^ -x) - 1
    }

    private void FixedUpdate()
    {
        if (state == WallState.idle || state == WallState.exitingWall || state == WallState.neutral)
            return;
        
        wallRunMovement();
    }

    private void LateUpdate()
    {
        StrengthMultCalc();

        //save vel
        lastVel = rb.linearVelocity;
    }

    private void CheckForWall()
    {
        Vector3 WallCheckPos = new Vector3(transform.position.x, transform.position.y + 0.2f, transform.position.z); //feet # change to feet colider
        RaycastHit leftWallHit,rightWallHit,forwardWallHit,backWallHit;

        wallForward = Physics.Raycast(WallCheckPos, orientation.forward, out forwardWallHit, wallCheckDistance, whatIsGround);
        wallBack = Physics.Raycast(WallCheckPos, -orientation.forward, out backWallHit, wallCheckDistance, whatIsGround);
        wallRight = Physics.Raycast(WallCheckPos, orientation.right, out rightWallHit, wallCheckDistance, whatIsGround);
        wallLeft = Physics.Raycast(WallCheckPos, -orientation.right, out leftWallHit, wallCheckDistance, whatIsGround);

        hittingWall = wallForward || wallBack || wallRight || wallLeft;

        if (hittingWall)
        {
            proximWall = true;

            float orientationDif = 2;
            Vector3 tempNormal = Vector3.zero;
            List<Vector3> normals = new List<Vector3>();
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
        else if (cm.TouchingWall)
        {
            proximWall = true;
            _wallNormal = cm.wallNormal;
            return;
        }
        proximWall = false;
    }
    private void wallVars()
    {
        //get vars
        wallInputDir = ih.planeInputDir(_wallNormal, false);//inputs projected on wall

        wallDot = Vector3.Dot(_wallNormal, Vector3.up); // higher angle larger drain
        inputDot = Vector3.Dot(inputDir, Vector3.ProjectOnPlane(_wallNormal, Vector3.up)); // dot of input to downWall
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
        
        if (state == WallState.neutral)
        {
            if (ih.ikeySPACE && !ih.activatedSPACE && hittingWall) // check inputs and if feet in proximity raycast#
            {
                ih.activatedSPACE = true;
                wallJump();
                return;
            }
            leaveCheck();
            return;
        }

        if (state == WallState.upRunning || state == WallState.downRunning || state == WallState.horizontalRunning)
        {
            //strength
            if (strengthRegenable)
                regenStrength();
            stateCheck();

            if (wallRunStrength > 0)
                wallRunStrength -= Time.deltaTime * overallStrengthDecay;
            else
            {
                wallRunStrength = 0;
            }

            //camera effect
            cam.DoTilt(-maxCamTilt * oriDot);


            if (ih.ikeySPACE && !ih.activatedSPACE && hittingWall) // check inputs and if feet in proximity raycast#
            {
                ih.activatedSPACE = true;
                wallJump();
                return;
            }

            if (state != WallState.downRunning)
                return;

            if (Vector3.Dot(wallInputDir, cm.upWall) < 0)
            {
                sm.wallRunningDown = true;
                sm.wallResistDown = false;
            }
            else
            {
                sm.wallResistDown = true;
                sm.wallRunningDown = false;
            }

        }
        else
        {
            Invoke(nameof(regenStrength), 0.2f);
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
                stateCheck();
            }
            if (jumpRemaining > 0)
            {
                enterTimer -= Time.deltaTime;
                if (bounce && enterTimer < 0)
                {
                    stateCheck();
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
    private void stateCheck()
    {
        //wall running state
        if (state == WallState.exitingWall)
            return;
        if (leaveCheck())
            return;

        lastWallVel = Vector3.ProjectOnPlane(lastVel, _wallNormal); // project last velocity onto wall

        bool sigVel = lastWallVel.magnitude > enterMinVel;
        bool transition = cm.MultiContact && Mathf.Abs(Vector3.Dot(lastVel.normalized, _wallNormal)) > minTransDot;
        bool conditions = sigVel || transition;

        float tempAngle = 90 - Vector3.Angle(lastWallVel, cm.upWall); // negative is down
        float extraAng = stateBoundBuffers;
        if (state == WallState.idle) // first enter
            extraAng = 0;

        bool upCon = state != WallState.upRunning && tempAngle > extraAng + stateBoundAng;
        bool downCon = state != WallState.downRunning && tempAngle < -(extraAng + stateBoundAng);
        bool horiCon = (state != WallState.horizontalRunning || transition) && tempAngle > extraAng - stateBoundAng && tempAngle < -extraAng + stateBoundAng;
        bool upBounded = lastWallVel.y > -enterMinDwnVel;

        if ((conditions && upCon) || (downCon && upBounded))
            startUpRun();
        else if (conditions && downCon)
            startDownRun();
        else if (conditions && horiCon)
            startWallRun();
        return;
    }

    private bool leaveCheck()
    {
        if (!proximWall || cm.TouchingGround || wedge.holding || wedge.exitingWedge || sm.rolling || sm.sliding)
        {
            state = WallState.exitingWall;
            return true;
        }
        return false;
    }

    private Vector3 stickAntiTorque()
    {
        //get mag torque and calc force from wall to counter
        Vector3 angVel = rb.angularVelocity;
        float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.up, angVel.normalized), cm.wallNormal, angVel.normalized) * (90 + minAngleDif) / 90 * Mathf.Deg2Rad;
        float magnit = Mathf.Cos(angle) * angVel.magnitude * fullAngMult;
        if (angle < 0)
            magnit *= lesserAngMult;
        if (magnit < 0)
            magnit = 0;
        Vector3 addVector = -_wallNormal * magnit;
        return addVector;
    }
    private void regenStrength()
    {
        if (((proximWall && !cm.TouchingGround) || wallRunStrength >= wallRunStrengthMax) && !strengthRegenable)
            return;

        wallRunStrength += strengthRegen * Time.deltaTime;
        wallRunStrength = Mathf.Clamp(wallRunStrength, 0, wallRunStrengthMax);
    }

    private void StrengthMultCalc()
    {
        //use wall angle and player input dir angle
        float inputMult = 1 - inputDot;
        if (inputMult < sideToUpThold)
        {
            overallStrengthDecay = 0;
            strengthRegenable = true;
            return;
        }

        inputMult *= (inputMult - sideToUpThold) / (2 - sideToUpThold); // 1 - 0 convert
        inputMult = sideStrengthDecay * (1 - inputMult) + maxStrengthDecay * inputMult;  // lerp btw max and min
        strengthRegenable = false;
        overallStrengthDecay = (1 - wallDot) / 2 * inputMult;

    }
    private void ExitChecks()
    {
        exitingWall = true;
        bounce = false;
        stopWallRun();

        stopVerticalRun();

        if (exitWallTimer > 0)
            exitWallTimer -= Time.deltaTime;

        if (exitWallTimer <= 0)
        {
            exitingWall = false;
            state = WallState.idle;
        }
    }
    private void startWallRun()
    {
        state = WallState.horizontalRunning;

        sm.wallRunningDown = false;
        sm.wallResistDown = false;
        sm.wallRunningUp = false;
        sm.wallRunning = true;

        enterBoost();

        //extra speed
        if (wallVel.y > 0)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y * 1.1f, rb.linearVelocity.z);
    }

    private void stopWallRun()
    {
        sm.wallRunning = false;
        cam.DoTilt(0f);
    }

    private void startUpRun()
    {
        state = WallState.upRunning;

        sm.wallRunningDown = false;
        sm.wallResistDown = false;
        sm.wallRunning = true;
        sm.wallRunningUp = true;

        //boost#
        enterBoost();

        //camera effect#
    }

    private void startDownRun()
    {
        //Debug.Log("ent downrun");

        state = WallState.downRunning;

        sm.wallRunningUp = false;
        sm.wallRunning = true;

        //camera effect#
    }
    private void wallRunMovement()
    {
        Vector3 netForce = Vector3.zero;

        //stick forces
        Vector3 stickForce = -_wallNormal * (1 + Vector3.Dot(Vector3.up, _wallNormal) * stickAngleMult * (1 - resultingStrengthMult)) * wallStickForce;
        if (rh.AngularDif > minAngleDif)
            stickForce += stickAntiTorque();
        netForce += stickForce;


        // resistance
        Vector3 netResist;
        Vector3 velVert = Vector3.Project(rb.linearVelocity, cm.upWall);
        float tempDot = Vector3.Dot(wallInputDir, velVert.normalized);
        // resistance vertical
        float drag = dragUpWall;
        if (velVert.y < 0)
            drag = dragDownMult;
        float applyDragMult;
        float modApply = -Mathf.Pow(1 - resultingStrengthMult, uniDragPow);
        applyDragMult = (tempDot < 0) ? tempDot : modApply;
        netResist = velVert.normalized * drag * applyDragMult * (Mathf.Pow(velVert.magnitude, 2) + dragMinimumMult);

        Vector3 velHori = Vector3.Project(rb.linearVelocity, cm.tangentWall);
        tempDot = Vector3.Dot(wallInputDir, velHori.normalized);
        applyDragMult = (tempDot < 0) ? tempDot : modApply;
        // resistance horizontal
        netResist += velHori.normalized * dragHoriWall * applyDragMult * (velHori.magnitude + dragMinimumMult);

        netForce += netResist;
        // end resistance
        //Debug.DrawRay(transform.position, netResist, Color.blueViolet, 3);


        if (wallInputDir.y > -0.25f) //up input
        {
            //gravity reduce
            float yBase = (wallInputDir.y + 0.25f) / 1.25f;
            yBase = Mathf.Pow(yBase, 1 / bevelGrav); //bevel mult
            netForce += cm.upWall * resultingStrengthMult * gravityCounterForce * yBase;
        }

        // wall run force
        float _abs = Mathf.Abs(inputDot);
        float strechDot = _abs / inputDot * Mathf.Pow(_abs, wallHoriStrech);
        float totalMult = (1 - Mathf.Abs(strechDot)) * forceHoriMult;
        if (strechDot > 0)
            totalMult += strechDot * forceDownMult;
        else
            totalMult += -strechDot * forceUpMult;
        netForce += wallInputDir * resultingStrengthMult * totalMult;
        //Debug.DrawRay(transform.position, Vector3.ProjectOnPlane(wallInputDir * resultingStrengthMult * totalMult, _wallNormal) * 0.5f, Color.red, 3);
        //apply
        if (!float.IsNaN(netForce.x))
            rb.AddForce(netForce, ForceMode.Force);
    }

    private void stopVerticalRun()
    {
        sm.wallRunningDown = false;
        sm.wallResistDown = false;
        sm.wallRunningUp = false;
        sm.wallRunning = false;

        //reset camera effects#
    }

    public void wallJump()
    {
        SPready = true;//engage additional upward forces
        if (jumpRemaining > 0)
            jumpRemaining -= 1;
        state = WallState.exitingWall;
        exitWallTimer = exitWallTime;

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

    private void enterBoost()
    {
        canEnterBoost = false;
        StartCoroutine(resetEnterBoost());

        Vector3 netForce = Vector3.zero;

        // Add Force in input Dir
        Vector3 boostDir = ih.planeInputDir(_wallNormal, true);
        float boostMult = Mathf.Lerp(enterBoostHori, enterBoostVert, Mathf.Abs(inputDot));
        netForce += boostDir * boostMult;
        
        //redirect some unaligned/perpendicular velocity to input direction
        Vector3 tempVel = Vector3.ProjectOnPlane(lastVel, boostDir);
        Vector3 delForce = tempVel.normalized / (1 + velocityRemoverMod / Mathf.Pow(tempVel.magnitude, 0.8f)) * boostDir.magnitude;
        netForce -= delForce;//remove some of other velocities
        netForce += boostDir * delForce.magnitude;//boost from removed velocity

        Vector3 tempProject = Vector3.Project(lastVel, boostDir); // is current vel towards or opposing input dir
        float velMult;// ranges from lowVelBoostMax to -1
        if (Vector3.Dot(tempProject.normalized, boostDir) < 0)
            velMult = 0; // when opposing
        else
            velMult = -1 / (1 + forceRemoverMod / Mathf.Pow(tempProject.magnitude, 0.75f)); // same dir = gradualy increasing opposing force
        netForce += boostDir * velMult;//bonus boost when low velocity or negative with quick fall off
        netForce += cm.upWall * enterUpMult * (1 + Mathf.Clamp(Vector3.Dot(cm.upWall, tempProject), 0, 1)); // additional up force
        netForce *= resultingStrengthMult;
        Debug.Log("ent boost " + netForce.magnitude + state);

        //Add Force
        rb.AddForce(netForce, ForceMode.Impulse);
    }

    private IEnumerator resetEnterBoost()
    {
        yield return new WaitForSeconds(Time.fixedDeltaTime);
        canEnterBoost = false;
    }
    
}
