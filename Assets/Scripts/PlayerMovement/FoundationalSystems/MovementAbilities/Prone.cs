using UnityEngine;

public class Prone : MonoBehaviour
{
    [Header("Prone")]
    [SerializeField] float proneStickForce;
    [SerializeField] Transform cam;

    [Header("Components")]
    private MovementStateInterface si;
    private PlayerCam pc;
    private InputHandler ih;
    private PlayerColliderManager cm;
    private PlayerMovement pm;
    private Rigidbody rb;

    private void Start()
    {
        si = GetComponent<MovementStateInterface>();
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
        if (si.prone) 
            ProneMovement();
    }

    private void ProneConditons()
    {
        bool proneCon = cm.Grounded && !si.freeFalling && !si.sliding && !si.rolling && ih.heldX;
        if (proneCon)
        {
            si.prone = true;
        }
        else
        {
            si.prone = false;
        }
    }

    private void ProneMovement()
    {
        rb.AddForce(proneStickForce * Vector3.down, ForceMode.Force);//stick to ground force
    }
}
