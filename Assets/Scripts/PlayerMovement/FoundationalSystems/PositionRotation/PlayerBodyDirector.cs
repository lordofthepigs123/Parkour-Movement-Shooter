using UnityEngine;

public class PlayerBodyDirector : MonoBehaviour
{
    [Header("PlayerBodyDirector")]
    [SerializeField] float minVelocityOveride;
    [SerializeField] float forwardExtraBuf;
    
    [Header("Components")]
    [SerializeField] Transform orientation;
    [SerializeField] Transform player;
    private InputHandler ih;
    private PlayerColliderManager cm;
    private Rigidbody rb;

    private void Start()
    {
        ih = player.GetComponent<InputHandler>();
        cm = player.GetComponent<PlayerColliderManager>();
        rb = player.GetComponent<Rigidbody>();
    }

    private void Update()
    {
        CalcRotation();
    }

    private void CalcRotation()
    {
        //blend between velocity dir (flipped) and orientation
        Vector3 upDir;
        if (cm.TouchingWall) 
            upDir = cm.SurfaceNormal;
        else
            upDir = player.up;
        Vector3 faceDir = Vector3.ProjectOnPlane(rb.linearVelocity, upDir).normalized;  // # edge case 0 vel
        Vector3 flatOri = ih.PlaneTwistDir(upDir, orientation.forward);
        float dirOriDot = Vector3.Dot(faceDir, flatOri);
        if (dirOriDot < -forwardExtraBuf)
        { // forward vs backward
            faceDir *= -1;
        }
        if (rb.linearVelocity.magnitude < minVelocityOveride)
        {
            float tempRatio = rb.linearVelocity.magnitude / minVelocityOveride;
            faceDir = Vector3.Lerp(flatOri, faceDir, tempRatio);
        } 

        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(ih.PlaneTwistUndo(upDir, faceDir),Vector3.up), Vector3.up);
    }
}
