using UnityEngine;

public class Prone : MonoBehaviour
{
    [Header("Prone")]
    [SerializeField] float proneStickForce;
    [SerializeField] Transform cam;

    [Header("Components")]
    private PlayerStateMachine sm;
    private PlayerCam pc;
    private InputHandler ih;
    private PlayerColliderManager cm;
    private PlayerMovement pm;
    private Rigidbody rb;

    private void Start()
    {
        sm = GetComponent<PlayerStateMachine>();
        pc = cam.GetComponent<PlayerCam>();
        ih = GetComponent<InputHandler>();
        cm = GetComponent<PlayerColliderManager>();
        pm = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        ProneConditons();
    }

    private void FixedUpdate()
    {
        if (sm.prone) 
            ProneMovement();
    }

    private void ProneConditons()
    {
        bool proneCon = cm.Grounded && !sm.freeFalling && !sm.sliding && !sm.rolling && ih.heldX;
        if (proneCon)
        {
            sm.prone = true;
        }
        else
        {
            sm.prone = false;
        }
    }

    private void ProneMovement()
    {
        rb.AddForce(proneStickForce * Vector3.down, ForceMode.Force);//stick to ground force
    }
}
