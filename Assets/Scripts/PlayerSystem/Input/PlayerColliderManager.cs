using System.Collections;
using UnityEngine;

public class PlayerColliderManager : MonoBehaviour
{
    [Header("Variables")]
    public LayerMask whatIsGround;
    [SerializeField] float groundCheckDis;
    [SerializeField] public float insideCheckDis;
    public bool Grounded {get; private set;}
    public bool TouchingWall {get; private set;}
    public bool TouchingGround {get; private set;}
    public bool MultiContact {get; private set;}
    [HideInInspector] public Vector3 wallNormal {get; private set;}
    [HideInInspector] public Vector3 tangentWall {get; private set;}
    [HideInInspector] public Vector3 upWall {get; private set;}
    [HideInInspector] public Vector3 colImpulse {get; private set;}
    [HideInInspector] public Vector3 colTorque {get; private set;}
    [HideInInspector] public Vector3 lowesPoint {get; private set;}
    public Collider activeCol {get; private set;} //holds collider object reference
    public float ActiveHeight {get; private set;}
    public float ActiveRadius {get; private set;}
    [SerializeField] private int numCols = 0;
    private Vector3 totalNormal;
    private Vector3 wallPoint;
    private int colObjectPointer;

    [Header("Components")]
    static private CapsuleCollider ColM;
    static private SphereCollider ColS;
    private Rigidbody rb;
    private Collider[] colliders;//player cols
    [HideInInspector] public Collider wallCollider {get; private set;}//wall col
    public ActiveCol state {get; private set;}
    public enum ActiveCol
    {
        Capsule,
        Sphere
    }
    private void Start()
    {
        ColM = GetComponent<CapsuleCollider>();
        ColS = GetComponent<SphereCollider>();
        rb = GetComponent<Rigidbody>();
        Collider[] temp = { ColM, ColS };
        colliders = temp;

        changeCol(ActiveCol.Capsule);
    }

    private void Update()
    {
        //resets
        colObjectPointer = 0;
        totalNormal = Vector3.zero;
        wallPoint = Vector3.positiveInfinity;
        //ground raycast
        //Debug.DrawRay(RotAdjustPosition(), Vector3.down * groundCheckDis, Color.blue,1);
        if (Physics.Raycast(RotAdjustPosition(), Vector3.down, groundCheckDis, whatIsGround) || TouchingGround)
            Grounded = true;
        else
            Grounded = false;
    }

    public void changeCol(ActiveCol targetCol) //change the current targeted colider
    {
        numCols = 0;
        state = targetCol;
        foreach (Collider collider in colliders)//disable all coliders
        {
            collider.enabled = false;
        }

        if (state == ActiveCol.Capsule)
        {
            activeCol = ColM;
            ActiveHeight = ColM.height;
            ActiveRadius = ColM.radius;

            ColM.enabled = true;
            numCols = 0;
            resetVars();
            return;
        }
        if (state == ActiveCol.Sphere)
        {
            activeCol = ColS;
            ActiveHeight = ColS.radius * 2;
            ActiveRadius = ColS.radius;

            ColS.enabled = true;
            numCols = 0;
            resetVars();
            return;
        }
    }

    public void enableCol(bool enabled, Collider other)
    {
        foreach (Collider collider in colliders)//disable all coliders
        {
            Physics.IgnoreCollision(collider, other, !enabled);
        }
    }

    //Detect collisions with all Wall
    private void OnCollisionEnter(Collision collision)
    {
        colImpulse = collision.impulse;
        colTorque = CalcColTorque(colImpulse, collision.contacts[0].point);
        StartCoroutine(nextFrameReset());
        
        //Debug.DrawRay(transform.position, colImpulse, Color.blue, 1);
        if ((whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            if (numCols < 0)
                numCols = 0;
            numCols++;
            if (numCols > 1)
                MultiContact = true;

            TouchingWall = true;
            //Debug.Log("enter Col");
        }
    }
    //Get info when touching wall    
    private void OnCollisionStay(Collision collision)
    {
        if ((whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            if (colObjectPointer <= 0)
            {
                TouchingGround = false;
            }
            colObjectPointer ++;

            foreach (ContactPoint contact in collision.contacts)
            {
                if (Vector3.Angle(Vector3.up, contact.normal) < 30)
                {
                    TouchingGround = true;
                }
                totalNormal += contact.normal;// average wallNormal # possible trigger distance weighting
                
                if (contact.point.y < wallPoint.y)
                    wallPoint = contact.point;// lowest wall point
            }
            //Debug.DrawRay(transform.position, wallNormal * 2, Color.blue,1);
            wallCollider = collision.collider; // #

            if (colObjectPointer >= numCols)//calculate vars after last collision
            {
                wallNormal = totalNormal.normalized;
                lowesPoint = wallPoint;
                wallVars();
            }
        }
    }

    //Stop Collision
    private void OnCollisionExit(Collision collision)
    {
        if (TouchingWall && (whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            numCols--;

            if (numCols <= 1)
                MultiContact = false;

            if (numCols <= 0)
            {
                resetVars();
                //Debug.Log("exit Col");
            }
        }
    }
    
    private void resetVars()
    { 
        TouchingGround = false;
        TouchingWall = false;
    }

    private IEnumerator nextFrameReset()
    {
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        resetImpulse();
    }

    private void resetImpulse()
    { 
        colImpulse = Vector3.zero;
        colTorque = Vector3.zero;
    }
    private Vector3 CalcColTorque(Vector3 impulse, Vector3 point)
    {
        Vector3 arm = point - rb.worldCenterOfMass; 
        Vector3 torque = Vector3.Cross(arm, impulse / Time.fixedDeltaTime);
        return torque;
    }

    private void wallVars()
    {
        //get vars
        tangentWall = Vector3.Cross(wallNormal, Vector3.up);//(left / right) tangent of wall
        upWall = Quaternion.AngleAxis(90, tangentWall) * wallNormal;
    }

    public Vector3 RotAdjustPosition()// Position that shifts towards ground and center when tilted
    {
        float tempHeight = 1 - Mathf.Cos(Vector3.Angle(Vector3.up, transform.up) * Mathf.Deg2Rad);
        Vector3 tempFwd = Vector3.ProjectOnPlane(transform.up, Vector3.up);
        return transform.position + 0.5f * 0.99f * tempHeight * Vector3.down + ActiveHeight / 2.01f * tempHeight * tempFwd + Vector3.up * insideCheckDis;
    }

    public float SlopeAngle()
    {
        return Vector3.Angle(Vector3.up, wallNormal);
    }
}
