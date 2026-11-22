using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Variables")]
    [SerializeField] float driftSpd;
    [SerializeField] float MAXPlayerSpd;
    [SerializeField] float jumpForce;
    [SerializeField] float SPboostForce;
    [SerializeField] float exitTime;
    [SerializeField] float jumpCooldown;
    [SerializeField] float airMultiplier;
    [SerializeField] float fallMultiplier;
    [SerializeField] float minAngVel;
    [SerializeField] float angBoostMult;
    [SerializeField] float maxAngBoost;
    public float maxSlopeAngle;
    public float minSlopeAngle;
    [SerializeField] float koyoteTime;
    [SerializeField] float resistingAng;
    [SerializeField] float resAngBuffer;

    [Header("Publics")]
    [SerializeField] private float moveSpeed => sm.moveSpeed;
    [HideInInspector] public Vector3 slopeNormal;
    [HideInInspector] public Vector3 LinearFFrictForce;
    
    private RaycastHit slopeHit;
    private float exitTimer;
    private bool canJump;
    private bool fDrifting;
    private bool readyToJump;
    private bool SPready;
    private Vector3 flatVel;
    private Vector3 moveDirection;

    [Header("Components")]
    private InputHandler ih;
    private PlayerColliderManager cm;
    private HeatHandler hh;
    private PlayerStateMachine sm;
    private Rigidbody rb;
    [SerializeField] AngleJumpParticleManager aj;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        ih = GetComponent<InputHandler>();
        cm = GetComponent<PlayerColliderManager>();
        hh = GetComponent<HeatHandler>();
        sm = GetComponent<PlayerStateMachine>();
        readyToJump = true;
    }

    private void FixedUpdate()
    {
        DoFFriction();
        if (sm.restricted || sm.rolling || sm.dashing || sm.freeFalling || sm.swinging || sm.grinding || sm.accelRail)
        {
            return;
        }
        MovePlayer();
    }

    private void Update()
    {
        //koyote time
        if (exitTimer > 0 || !cm.TouchingSurface)
            exitTimer -= Time.deltaTime;
        else
        {
            exitTimer = 0;
            sm.exitingSlope = false;
        }
        
        if (cm.Grounded && readyToJump)
        {
            canJump = true;
        }
        else if (canJump)
        {
            Invoke(nameof(KoyoteOff), koyoteTime);
        }

        //Turn off gravity while on slope
        if (!sm.wallRunning)
            rb.useGravity = !OnSlope();

        MyInput();
    }

    private void MyInput()
    {
        //is input direction resisting
        CalcResisting();
        
        flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        //when to jump
        if (ih.ikeySPACE && readyToJump && canJump)
        {
            ih.activatedSPACE = true;
            readyToJump = false;
            canJump = false;
            Jump();

            Invoke(nameof(ResetJump), jumpCooldown);
        }
        else if (SPready && ih.rkeySPACE)
        {
            SPready = false;
            ih.rkeySPACE = false;
            //Bonus SP force
            rb.AddForce(Vector3.up * SPboostForce * ih.acuSPACE, ForceMode.Impulse);
        }
    }

    //WASD movement
    private void MovePlayer()
    {
        moveDirection = ih.baseInputDir;
        if (cm.TouchingSurface)
            moveDirection = ih.PlaneTwistDir(cm.SurfaceNormal, ih.baseInputDir);

        if (OnSlope() && !sm.exitingSlope)
        {
            Vector3 applyForce = moveSpeed * GetSlopeMoveDirection(moveDirection);

            //if moving down, stick to ground force
            if (moveDirection.y < 0)
                applyForce += 2f * flatVel.magnitude * Vector3.down; // #
            
            rb.AddForce(applyForce, ForceMode.Force);
            hh.AddContactFrictionForce(applyForce);
            return;
        }

        //Gravity while falling / short jump
        if (sm.inAir)
        {
            rb.AddForce(moveDirection.normalized * moveSpeed * airMultiplier, ForceMode.Force);
            if (rb.linearVelocity.y < 0)
            {
                rb.linearVelocity += Physics.gravity * (fallMultiplier - 1) * Time.fixedDeltaTime;
            }
            return;
        }

        if (sm.wallRunningUp || sm.wallRunningDown)
        {
            //quick strafe/adjust movement side ways when wall run up/down
            Vector3 applyForce = moveSpeed * Vector3.Project(moveDirection, cm.TangentWall);
            rb.AddForce(applyForce, ForceMode.Force);
            hh.AddContactFrictionForce(applyForce);
            return;
        }

        if (sm.wallRunning || sm.wallResistDown) return; // important fail safe

        if (cm.Grounded)
        {
            //apply grounded movement
            Vector3 applyForce = moveSpeed * moveDirection;
            rb.AddForce(applyForce, ForceMode.Force);
            hh.AddContactFrictionForce(applyForce);
            return;
        }
    }

    private void Jump()
    {
        sm.exitingSlope = true;
        exitTimer = exitTime;
        SPready = true;

        Vector3 netforce = Vector3.up * jumpForce;
        //reset y velocity;
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity = flatVel;
            netforce += Vector3.up * Mathf.Pow(-rb.linearVelocity.y, 0.5f);
        }
        if (rb.angularVelocity.magnitude > minAngVel)
        {
            float push = getAngularPush(cm.SurfaceNormal, -transform.up, cm.LowesPoint) * angBoostMult;
            //Debug.Log(push);
            push = maxAngBoost * (1 - Mathf.Pow((float)System.Math.E, -push / maxAngBoost)); // slow as aproach max
            netforce += cm.SurfaceNormal * push;
        }
        if (!float.IsNaN(netforce.x))
            rb.AddForce(netforce, ForceMode.Impulse);
    }

    private void ResetJump()
    {
        readyToJump = true;
    }

    private void KoyoteOff()  
    {
        canJump = false;
    }

    private bool OnSlope()
    {
        if (Physics.Raycast(cm.RotAdjustPosition(), Vector3.down, out slopeHit, 2))
        {
            slopeNormal = slopeHit.normal;
            float slopeAngle = Vector3.Angle(Vector3.up, slopeNormal);
            return slopeAngle < maxSlopeAngle && slopeAngle > minSlopeAngle; //within range
        }

        return false;
    }

    private Vector3 GetSlopeMoveDirection(Vector3 direction)
    {
        return Vector3.ProjectOnPlane(direction, slopeNormal).normalized;
    }

    private float getAngularPush(Vector3 normal, Vector3 contactLength, Vector3 contact)
    {
        Vector3 diff = rb.position - contact;
        float size = cm.ActiveColRef.bounds.size.y / 2;
        float travelDis = (Vector3.Project(diff, normal) - normal * size).magnitude;// get distance between wall and rb center then compare to fully straightened radius
        travelDis = Mathf.Clamp(travelDis, 0, size);
        Vector3 projectAng = Vector3.ProjectOnPlane(rb.angularVelocity, normal);
        Vector3 tranLength = Quaternion.AngleAxis(90, normal) * Vector3.ProjectOnPlane(contactLength, normal).normalized;

        if (Vector3.Dot(tranLength, projectAng) <= 0)
            return 0;
        float inertia = 0.5f * rb.mass * Mathf.Pow(contactLength.magnitude,2);//I = 0.5 mr^2
        float angEnergy = 0.5f * inertia * projectAng.magnitude;//E = 0.5 Iw^2
        float force = angEnergy / travelDis; // estimate force -  F = W/d

        aj.createParticle(force);
        return force;
    }

    private void DoFFriction()
    {
        float spd = rb.linearVelocity.magnitude;
        Vector3 applyForce = Vector3.zero;
        if (spd > MAXPlayerSpd)
        {
            applyForce += (MAXPlayerSpd - spd) / Time.fixedDeltaTime * rb.linearVelocity.normalized;
        }
        if (spd > driftSpd)
        {
            fDrifting = true;
            applyForce += -sm.driftFrict * rb.linearVelocity.normalized; // constant friction
        }
        else
        {
            fDrifting = false;
            applyForce += -sm.statFDrag * rb.linearVelocity; // scales with spd
            //Debug.DrawRay(rb.worldCenterOfMass + Vector3.up, (-sm.statFDrag * rb.linearVelocity) * 0.04f, Color.blue);
        }
        applyForce *= rb.mass;
        rb.AddForce(applyForce, ForceMode.Force);
        //Debug.DrawRay(rb.worldCenterOfMass + Vector3.up, applyForce * 0.04f, Color.darkOrange);

        LinearFFrictForce = applyForce;//setup resist calculations
    }

    private void CalcResisting()
    {
        bool reverseAlign;
        if (moveDirection.magnitude != 0)
        {
            float switchAngle = resistingAng + (sm.resisting? 1 : -1) * resAngBuffer;
            float resAngle = Vector3.Angle(moveDirection, -Vector3.ProjectOnPlane(rb.linearVelocity, cm.SurfaceNormal));//find angle between input and -flatVel
            reverseAlign = resAngle < switchAngle;
        }
        else
        {
            reverseAlign = false;
        }
        
        sm.resisting = reverseAlign || sm.wallResistDown;
        //# back resisting
    }
}