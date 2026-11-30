using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HeatHandler : MonoBehaviour
{
    [Header("HeatHandler")]
    [SerializeField] private float contactFricEff; // 0 - 1
    [SerializeField] private float heatMax;
    [SerializeField] private float velDiv;
    private Vector3 lastPlayerVel;
    private Vector3 frictionContactForce;

    [HideInInspector] public Vector3 heatFricWork;
    [HideInInspector] public Vector3 ResistForces;
    [HideInInspector] public Vector3 FrictionNormal;
    [HideInInspector] public bool HHAboveRail;
    [Header("Heat Convection")]
    [SerializeField] private float heatLossMult;
    [SerializeField] private AnimationCurve velocityConvectCurve; // x 0 - 1
    [SerializeField] private AnimationCurve heatAmbianceCurve; // x 0 - 1
    private bool contactingCon;

    [Header("Display")]
    [SerializeField] public float heat;
    [SerializeField] private float vibrationFreq;
    [SerializeField] private float energyKenetic; // mainly for display
    private float vibeTimer;

    [Header("Components")]
    private MovementStateInterface si;
    private PlayerMovement pm;
    private PlayerColliderManager cm;
    private Rigidbody rb;


    [SerializeField] Slider SPD_bar;
    [SerializeField] Slider Heat_bar;

    private void Start()
    {
        si = GetComponent<MovementStateInterface>();
        pm = GetComponent<PlayerMovement>();
        cm = GetComponent<PlayerColliderManager>();
        rb = GetComponent<Rigidbody>();
        frictionContactForce = Vector3.zero;
    }
    private void FixedUpdate()
    {
        energyKenetic = 0.5f * rb.mass * rb.linearVelocity.sqrMagnitude;// Ek = 0.5mv²

        FrictionNormal = FindNormal();
        contactingCon = FrictionNormal != Vector3.zero;
        if (contactingCon) // if touching surface but not new contact calc friction
            friction();
 
        StartCoroutine(UpdateAfterPhysics());
    }

    public void AddContactFrictionForce(Vector3 frameForce)
    {
        frictionContactForce += frameForce;
    }

    private IEnumerator UpdateAfterPhysics()
    {
        yield return new WaitForFixedUpdate();

        if (contactingCon)
            CalcFricitionAfterPhysics();
        airConvection();
        heat = Mathf.Clamp(heat, 0, heatMax);

        frictionContactForce = Vector3.zero;
    }

    private void Update()
    {
        hud();
    }

    private void friction()
    {
        lastPlayerVel = rb.linearVelocity;
    }

    private void CalcFricitionAfterPhysics()
    {
        FrictionNormal = FindNormal();
        
        ResistForces = frictionContactForce + pm.LinearFFrictForce;
        ResistForces = Vector3.ProjectOnPlane(ResistForces, FrictionNormal);

        if (Vector3.Dot(ResistForces, -rb.linearVelocity.normalized) <= 0)// if forces not resisting linearVelocity
        {
            heatFricWork = Vector3.zero;
            return;
        }
        
        Vector3 avgVel = (lastPlayerVel + rb.linearVelocity) / 2;

        heatFricWork = Vector3.Project(ResistForces, avgVel) * (avgVel.magnitude * Time.fixedDeltaTime); // W = F * d

        heat += heatFricWork.magnitude * contactFricEff;
    }

    private void airConvection()
    {
        float velocityMult = velocityConvectCurve.Evaluate(rb.linearVelocity.magnitude / velDiv); // # can change for windspeeds?
        float heatMult = heatAmbianceCurve.Evaluate(heat / heatMax);// # change for hotter/colder areas 
        float rate = velocityMult * heatMult * heatLossMult;

        heat -= rate * Time.fixedDeltaTime;
    }

    public bool subtarctHeat(float subHeat)
    {
        float newHeat = heat - subHeat;
        if (newHeat < 0)
            return false;
        heat = newHeat;
        return true;
    }

    private Vector3 FindNormal()
    {
        if (HHAboveRail)
            return FrictionNormal;

        if (cm.Grounded)
            return cm.GroundedNormal;

        if (cm.TouchingSurface)
            return cm.SurfaceNormal;
        
        return Vector3.zero;
    }

    private void hud()
    {
        // HUD
        vibeTimer += Time.deltaTime * vibrationFreq;
        if (vibeTimer > Mathf.PI * 8)
            vibeTimer -= Mathf.PI * 8;
        float vibes = Mathf.Sin(1.2f * vibeTimer)/3 + Mathf.Pow(Mathf.Sin(vibeTimer),2)/3 + Mathf.Pow(Mathf.Cos(2 * vibeTimer),2)/3; //up and down movement of bars based on time

        float mod_K = energyKenetic;
        float display_SPD = mod_K + Mathf.Pow(mod_K, 0.7f) * vibes * 0.3f;
        float mod_heat = heat;
        float display_heat = mod_heat + Mathf.Pow(mod_heat, 0.7f) * vibes * 0.3f;
        SPD_bar.value = Mathf.Clamp(display_SPD / heatMax , 0, 1); //The energy of the players speed blue bar
        Heat_bar.value = Mathf.Clamp(display_heat / heatMax, 0, 1); //The energy of the players heat orang bar
    }
}
