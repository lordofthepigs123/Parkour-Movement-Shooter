using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerColliderManager : MonoBehaviour
{
    [Header("Variables")]
    public LayerMask whatIsGround;
    [SerializeField] float groundCheckDis;
    [SerializeField] public float insideCheckDis;
    public bool Grounded {get; private set;}
    public bool TouchingSurface {get; private set;}
    public bool TouchingGround {get; private set;}
    public bool TouchingWall {get; private set;}
    public bool MultiContact {get; private set;}
    [HideInInspector] public Vector3 wallNormal {get; private set;}
    [HideInInspector] public Vector3 transNewNormal {get; private set;} // normal of only new surface in transition, not a blend
    [HideInInspector] public Vector3 tangentWall {get; private set;}
    [HideInInspector] public Vector3 upWall {get; private set;}
    [HideInInspector] public Vector3 colImpulse {get; private set;}
    [HideInInspector] public Vector3 colTorque {get; private set;}
    [HideInInspector] public Vector3 lowesPoint {get; private set;}
    public Collider activeCol {get; private set;} //holds collider object reference
    public float ActiveHeight {get; private set;}
    public float ActiveRadius {get; private set;}
    private int numCols = 0;
    private HashSet<Collider> enterCols = new HashSet<Collider>();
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
    public ActiveCol state {get; private set;}
    public enum ActiveCol
    {
        Capsule,
        Sphere
    }

    private struct TrackedVector3
    {
        public Vector3 Vector3;
        public int HashCode;

        public TrackedVector3(Vector3 vector3, int hashCode)
        {
            Vector3 = vector3;
            HashCode = hashCode;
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
        
        CalcGrouded();
        
        //after physics frame Calc Normal
        StartCoroutine(AfterPhysicsActivate(AfterPhysicsFrame));
    }

    private void CalcGrouded()
    {
        //ground raycast
        //Debug.DrawRay(RotAdjustPosition(), Vector3.down * groundCheckDis, Color.blue,1);
        if (Physics.Raycast(RotAdjustPosition(), Vector3.down, groundCheckDis, whatIsGround) || TouchingGround)
            Grounded = true;
        else
            Grounded = false;
    }

    public void ChangeCol(ActiveCol targetCol) //change the current targeted colider
    {
        numCols = 0;
        enterCols.Clear();
        colNormals.Clear();
        transNewNormals.Clear();
        
        state = targetCol;
        foreach (Collider collider in playerColliders)//disable all coliders
        {
            collider.enabled = false;
        }

        if (state == ActiveCol.Capsule)
        {
            activeCol = ColM;
            ActiveHeight = ColM.height;
            ActiveRadius = ColM.radius;

            ColM.enabled = true;
            ResetVars();
            return;
        }
        if (state == ActiveCol.Sphere)
        {
            activeCol = ColS;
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
        colImpulse = collision.impulse;
        colTorque = CalcColTorque(colImpulse, collision.contacts[0].point);
        StartCoroutine(NextFrameActivate(ResetImpulse));
        
        //Debug.DrawRay(transform.position, colImpulse, Color.blue, 1);
        if ((whatIsGround.value & (1 << collision.gameObject.layer)) != 0)
        {
            if (numCols < 0)
                numCols = 0;
            numCols++;
            if (numCols > 1)
                MultiContact = true;

            //add collider
            enterCols.Add(collision.collider);

            //add contacts
            foreach (ContactPoint contact in collision.contacts)
            {
                if (contact.normal != null)
                {
                    TrackedVector3 addVec = new TrackedVector3(RoundVector3(contact.normal), collision.collider.GetHashCode());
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
            int hashCode = collision.collider.GetHashCode();

            for (int i = colNormals.Count - 1; i >= 0; i--)
            {
                // Remove all previous normals of that "collision"
                if (colNormals[i].HashCode == hashCode)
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
                    colNormals.Add(new TrackedVector3(RoundVector3(contact.normal), collision.collider.GetHashCode()));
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

            //remove collider
            enterCols.Remove(collision.collider);
            
            //remove contacts that share Hash with collider
            for (int i = colNormals.Count - 1; i >= 0; i--)
            {
                if (colNormals[i].HashCode == collision.collider.GetHashCode())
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
            if (Vector3.Angle(Vector3.up, normal) < 30)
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
        CalcGrouded();
        WallVars();
    }

    private void AfterPhysicsFrame()
    {
        lowesPoint = wallPoint;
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
        colImpulse = Vector3.zero;
        colTorque = Vector3.zero;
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
        wallNormal = totalNormal.normalized;
        transNewNormal = transTotalNormal.normalized;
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

    private Vector3 RoundVector3(Vector3 vector3)
    {
        float x , y , z;
        x = Mathf.Round(vector3.x * 1000) / 1000;
        y = Mathf.Round(vector3.y * 1000) / 1000;
        z = Mathf.Round(vector3.z * 1000) / 1000;
        return new Vector3(x,y,z);
    }
}
