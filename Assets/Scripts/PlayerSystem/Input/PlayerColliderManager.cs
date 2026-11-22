using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerColliderManager : MonoBehaviour
{
    [Header("Variables")]
    public LayerMask whatIsGround;
    [SerializeField] private float groundCheckDis;
    [SerializeField] public float insideCheckDis;
    [SerializeField] private float minWallAngle;
    public bool Grounded {get; private set;}
    public bool TouchingSurface {get; private set;}
    public bool TouchingGround {get; private set;}
    public bool TouchingWall {get; private set;} // more than minWallAngle slope
    public bool MultiContact {get; private set;}
    [HideInInspector] public Vector3 SurfaceNormal {get; private set;}
    [HideInInspector] public Vector3 TransNewNormal {get; private set;} // normal of only new surface in transition, not a blend
    [HideInInspector] public Vector3 GroundedNormal {get; private set;} // neiche - only when TouchingGround/Grounded
    [HideInInspector] public Vector3 TangentWall {get; private set;}
    [HideInInspector] public Vector3 UpWall {get; private set;}
    [HideInInspector] public Vector3 ColImpulse {get; private set;}
    [HideInInspector] public Vector3 ColTorque {get; private set;}
    [HideInInspector] public Vector3 LowesPoint {get; private set;}
    public Collider ActiveColRef {get; private set;} //holds collider object reference
    public float ActiveHeight {get; private set;}
    public float ActiveRadius {get; private set;}
    private int numCols = 0;
    private List<TrackedVector3> colNormals = new List<TrackedVector3>();
    private List<TrackedVector3> transNewNormals = new List<TrackedVector3>();
    private Vector3 totalNormal;
    private Vector3 transTotalNormal;
    private Vector3 wallPoint;

    [Header("Components")]
    static private CapsuleCollider ColM;
    static private SphereCollider ColS;
    private Rigidbody rb;
    private Collider[] playerColliders;//player cols
    public ActiveCol State {get; private set;}
    public enum ActiveCol
    {
        Capsule,
        Sphere
    }

    private struct TrackedVector3
    {
        public Vector3 Vector3;
        public int instanceID;

        public TrackedVector3(Vector3 vector3, int iID)
        {
            Vector3 = vector3;
            instanceID = iID;
        }
    }

    private void Start()
    {
        ColM = GetComponent<CapsuleCollider>();
        ColS = GetComponent<SphereCollider>();
        rb = GetComponent<Rigidbody>();
        Collider[] temp = { ColM, ColS };
        playerColliders = temp;

        ChangeCol(ActiveCol.Capsule);
    }

    private void FixedUpdate()
    {
        //resets
        wallPoint = Vector3.positiveInfinity;
        
        Grounded = CalcGrouded(); // incase raycast stops reaching
        
        //after physics frame Calc Normal
        StartCoroutine(AfterPhysicsActivate(AfterPhysicsFrame));
    }

    private bool CalcGrouded()
    {
        //ground raycast
        RaycastHit groundCast;

        //Debug.DrawRay(RotAdjustPosition(), Vector3.down * groundCheckDis, Color.blue,1);
        if (!Physics.Raycast(RotAdjustPosition(), Vector3.down, out groundCast, groundCheckDis, whatIsGround) && !TouchingGround)
        {
            GroundedNormal = Vector3.zero;
            return false;
        }

        GroundedNormal = groundCast.normal != Vector3.zero? groundCast.normal : SurfaceNormal;
        return true;

    }

    public void ChangeCol(ActiveCol targetCol) //change the current targeted colider
    {
        numCols = 0;
        colNormals.Clear();
        transNewNormals.Clear();
        
        State = targetCol;
        foreach (Collider collider in playerColliders)//disable all coliders
        {
            collider.enabled = false;
        }

        if (State == ActiveCol.Capsule)
        {
            ActiveColRef = ColM;
            ActiveHeight = ColM.height;
            ActiveRadius = ColM.radius;

            ColM.enabled = true;
            ResetVars();
            return;
        }
        if (State == ActiveCol.Sphere)
        {
            ActiveColRef = ColS;
            ActiveHeight = ColS.radius * 2;
            ActiveRadius = ColS.radius;

            ColS.enabled = true;
            ResetVars();
            return;
        }
    }

    public void EnableCol(bool enabled, Collider other)
    {
        foreach (Collider collider in playerColliders)//disable all coliders
        {
            Physics.IgnoreCollision(collider, other, !enabled);
        }
    }

    //Detect collisions with all Wall
    private void OnCollisionEnter(Collision collision)
    {
        ColImpulse = collision.impulse;
        ColTorque = CalcColTorque(ColImpulse, collision.contacts[0].point);
        StartCoroutine(NextFrameActivate(ResetImpulse));
        
        //Debug.DrawRay(transform.position, colImpulse, Color.blue, 1);
        if ((whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            if (numCols < 0)
                numCols = 0;
            numCols++;
            if (numCols > 1)
                MultiContact = true;

            //add contacts
            foreach (ContactPoint contact in collision.contacts)
            {
                if (contact.normal != null)
                {
                    TrackedVector3 addVec = new TrackedVector3(RoundVector3(contact.normal), collision.collider.GetInstanceID());
                    colNormals.Add(addVec); // active list
                    if (MultiContact)
                        transNewNormals.Add(addVec); // temp list while multi contact
                }
            }

            TouchingSurface = true;
            InstantCollisionUpdate();
        }
    }
    //Get info when touching wall    
    private void OnCollisionStay(Collision collision)
    {
        if ((whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            int instanceID = collision.collider.GetInstanceID();

            for (int i = colNormals.Count - 1; i >= 0; i--)
            {
                // Remove all previous normals of that "collision"
                if (colNormals[i].instanceID == instanceID)
                {
                    colNormals.RemoveAt(i);
                }
            }
            
            foreach (ContactPoint contact in collision.contacts)
            {
                // lowest wall point
                if (contact.point.y < wallPoint.y)
                    wallPoint = contact.point;

                // Update colNormals list
                if (contact.normal != null)
                {
                    colNormals.Add(new TrackedVector3(RoundVector3(contact.normal), collision.collider.GetInstanceID()));
                }
            }
        }
    }

    //Stop Collision
    private void OnCollisionExit(Collision collision)
    {
        if (TouchingSurface && (whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            numCols--;

            if (numCols <= 1)
                MultiContact = false;

            if (numCols <= 0)
            {
                ResetVars();
                //Debug.Log("exit Col");
            }
            
            //remove contacts that share ID with collider
            for (int i = colNormals.Count - 1; i >= 0; i--)
            {
                if (colNormals[i].instanceID == collision.collider.GetInstanceID())
                {
                    //Debug.Log(colNormals[i].Vector3);
                    colNormals.RemoveAt(i);
                }
            }
            InstantCollisionUpdate();
        }
    }

    private void InstantCollisionUpdate()
    {
        //On collision enter or exit event, fix all variables
        //resets
        TouchingGround = false;
        TouchingWall = false;
        totalNormal = Vector3.zero;
        transTotalNormal = Vector3.zero;

        //Find usual variables
        foreach (TrackedVector3 tv in colNormals)
        {
            Vector3 normal = tv.Vector3;
            if (Vector3.Angle(Vector3.up, normal) < minWallAngle)
            {
                TouchingGround = true;
            }
            else
            {
                TouchingWall = true;
            }
            totalNormal += normal;// average wallNormal # possible trigger distance weighting
        }
        
        if (MultiContact) //Find instant transition variables
        {
            foreach (TrackedVector3 tv in transNewNormals)
            {
                Vector3 normal = tv.Vector3;
                transTotalNormal += normal;// average # possible trigger distance weighting
            }
            transNewNormals.Clear();
        }
        else
        {
            transTotalNormal = totalNormal;
        }
        Grounded = CalcGrouded();
        WallVars();
    }

    private void AfterPhysicsFrame()
    {
        LowesPoint = wallPoint;
    }
    
    private void ResetVars()
    { 
        TouchingGround = false;
        TouchingWall = false;
        TouchingSurface = false;
    }

    private IEnumerator AfterPhysicsActivate(Action action)
    {
        yield return new WaitForFixedUpdate();
        action();
    }

    private IEnumerator NextFrameActivate(Action action)
    {
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        action();
    }

    private void ResetImpulse()
    { 
        ColImpulse = Vector3.zero;
        ColTorque = Vector3.zero;
    }
    private Vector3 CalcColTorque(Vector3 impulse, Vector3 point)
    {
        Vector3 arm = point - rb.worldCenterOfMass; 
        Vector3 torque = Vector3.Cross(arm, impulse / Time.fixedDeltaTime);
        return torque;
    }

    private void WallVars()
    {
        //get vars
        SurfaceNormal = totalNormal.normalized;
        TransNewNormal = transTotalNormal.normalized;
        TangentWall = Vector3.Cross(SurfaceNormal, Vector3.up);//(left / right) tangent of wall
        UpWall = Quaternion.AngleAxis(90, TangentWall) * SurfaceNormal;
    }

    public Vector3 RotAdjustPosition()// Position that shifts towards ground and center when tilted
    {
        float tempHeight = 1 - Mathf.Cos(Vector3.Angle(Vector3.up, transform.up) * Mathf.Deg2Rad);
        Vector3 tempFwd = Vector3.ProjectOnPlane(transform.up, Vector3.up);
        return transform.position + 0.5f * 0.99f * tempHeight * Vector3.down + ActiveHeight / 2.01f * tempHeight * tempFwd + Vector3.up * insideCheckDis;
    }

    public float SlopeAngle()
    {
        return Vector3.Angle(Vector3.up, SurfaceNormal);
    }

    private Vector3 RoundVector3(Vector3 vector3)
    {
        float x , y , z;
        x = Mathf.Round(vector3.x * 1000) / 1000;
        y = Mathf.Round(vector3.y * 1000) / 1000;
        z = Mathf.Round(vector3.z * 1000) / 1000;
        return new Vector3(x,y,z);
    }
}
