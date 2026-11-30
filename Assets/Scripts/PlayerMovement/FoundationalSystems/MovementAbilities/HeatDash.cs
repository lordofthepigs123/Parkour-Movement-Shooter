using UnityEngine;
using UnityEngine.UI;

public class HeatDash : MonoBehaviour
{
    [Header("HeatDash")]
    [SerializeField] float dashTime;
    [SerializeField] float dashCooldownTime;
    private Vector3 setInputDir;
    public bool canHeatDash = true;
    private bool heatDashing;
    private bool onCooldown;
    private float dashTimer;
    private float dashCooldownTimer;

    [Header("Components")]
    [SerializeField] Transform cam;
    [SerializeField] Image heatDashIndicator;

    private MovementStateInterface si;
    private HeatHandler hh;
    private InputHandler ih;
    private Rigidbody rb;
    private SlideRoll sr;
    private void Awake()
    {
        si = GetComponent<MovementStateInterface>();
        hh = GetComponent<HeatHandler>();
        ih = GetComponent<InputHandler>();
        rb = GetComponent<Rigidbody>();
        sr = GetComponent<SlideRoll>();
    }

    private void Update()
    {
        Inputs();
        if (heatDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer < 0)
                exitDash();
            return;
        }
        if (onCooldown)
        {
            dashCooldownTimer -= Time.deltaTime;
            if (dashCooldownTimer < 0)
            {
                canHeatDash = true;
                heatDashIndicator.enabled = true;
                onCooldown = false;
            }
            return;
        }
           
    }
    private void FixedUpdate()
    {
        if (heatDashing)
            dashMovement();
    }


    private void Inputs()
    {
        if (ih.keyF && !ih.activatedF && canHeatDash)//activate dash
        {
            ih.activatedF = true;
            enterDash();
        }
    }

    private void enterDash()
    {
        //add UI engine effects #
        heatDashIndicator.enabled = false;
        //add cam effects #

        heatDashing = true;
        canHeatDash = false;
        dashTimer = dashTime;
        if (si.sliding)
            setInputDir = Vector3.Project(sr.moveDirection * 0.01f + ih.baseInputDir, sr.moveDirection).normalized;
        else
            setInputDir = Vector3.ProjectOnPlane(cam.forward * (ih.keyVertical + 0.01f), transform.up).normalized;//change cam -> body facing dir #

        //calculate energy usage
        //Work is always positive dir, Energy kenetic can be positive or negative
        Vector3 initialAxisVel = Vector3.Project(rb.linearVelocity, setInputDir);
        int keneticSign = Mathf.RoundToInt(Vector3.Dot(initialAxisVel.normalized, setInputDir));
        float heatWork = hh.heat;
        float tempEnergyProj = keneticSign * 0.5f * rb.mass * initialAxisVel.sqrMagnitude;

        // W = 1/2 * m * vf^2 - Ei
        float finalAxisEnergy = heatWork + tempEnergyProj; // W + Ei
        int finalSign = Mathf.RoundToInt(finalAxisEnergy / Mathf.Abs(finalAxisEnergy)); // incase final vel still negative
        float finalMult = Mathf.Pow(2 * Mathf.Abs(finalAxisEnergy) / rb.mass, 0.5f); // vf = ( 2(W + Ei)/m )^0.5
        finalMult = finalSign * finalMult;
        Vector3 finalVel = finalMult * setInputDir;
        Vector3 boostForce = rb.mass * (finalVel - initialAxisVel) / Time.fixedDeltaTime; // F = m * (vf - vi) / t
        
        hh.heat = 0;
        Debug.Log(boostForce + " f");
        rb.AddForce(boostForce, ForceMode.Force);
    }

    private void dashMovement()
    {
        //calculate energy usage
        Vector3 tempVel = -Vector3.ProjectOnPlane(rb.linearVelocity, setInputDir);
        if (tempVel.y < 0)
            tempVel.y = 0;
        Vector3 boostForce = tempVel * (1 - dashTimer / dashTime); // increase adjust force as reach end of dash
        rb.AddForce(boostForce, ForceMode.Force);
        //Debug.DrawRay(transform.position,boostForce,Color.orange,2);
    }

    private void exitDash()
    {
        //Debug.Log("exit dash");
        //add sm and other stuff #
        //cam effects
        heatDashing = false;
        onCooldown = true;
        dashCooldownTimer = dashCooldownTime;
    }
}
