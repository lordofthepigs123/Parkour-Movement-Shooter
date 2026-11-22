using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

public class PlayerCam : MonoBehaviour
{
    [Header("PlayerCam")]
    public float globalFov;
    [SerializeField] float sensX;
    [SerializeField] float sensY;
    [SerializeField] float fovMult;
    [SerializeField] float lockSpdMult;
    [SerializeField] AnimationCurve rollCurve;
    [SerializeField] AnimationCurve correctRatioCurve;


    [Header("Components")]
    [SerializeField] Transform orientation;
    [SerializeField] Transform camHolder;
    [SerializeField] Rigidbody rb;
    private MoveCamera mc;

    public float xRotation;// -180 - 180
    public float yRotation;// -180 - 180
    public bool inverse_y;
    public bool fwdLocked;
    private Vector3 cameraAxis;
    private Vector3 lastAxis;
    private Dictionary<MonoBehaviour, Vector3> tilts = new Dictionary<MonoBehaviour, Vector3>();
    private Tween toNewAxis;
    private float correctRatio; 

    private bool doRoll;
    private Vector3 rollAxis;
    private float rollTimer;
    private float applyRatio;

    private float mouseX;
    private float mouseY;
    private bool slowRotate;
    private float barrelAngle;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        mc = camHolder.GetComponent<MoveCamera>();
        cameraAxis = Vector3.up;
        toNewAxis = DOTween.Sequence();
    }

    public void DoSlowRotation(float RotationModifier)
    {
        slowRotate = true;
        mouseX = Input.GetAxisRaw("Mouse X") * Time.deltaTime * sensX * 10f;
        mouseY = Input.GetAxisRaw("Mouse Y") * Time.deltaTime * sensY * 10f;

        mouseX = Mathf.Clamp(mouseX, -10 / RotationModifier, 10 / RotationModifier);
        mouseY = Mathf.Clamp(mouseY, -10 / RotationModifier, 10 / RotationModifier);
    }

    private void Update()
    {
        DoFov();//set Fov
        if (toNewAxis.active) FixCameraAxisLerp();

        UpdateMouseRotation();//get mouse input
        ApplyCameraRotations();
    }

    private void UpdateMouseRotation()
    {
        if (!slowRotate)
        {
            mouseX = Input.GetAxisRaw("Mouse X") * Time.deltaTime * sensX * 10f;
            mouseY = Input.GetAxisRaw("Mouse Y") * Time.deltaTime * sensY * 10f;
        }
        else
            slowRotate = false;

        xRotation -= mouseY;//add input
        
        if (!inverse_y)
            yRotation += mouseX;
        else
            yRotation -= mouseX;
        //mod yrotation
        if (yRotation > 180)
            yRotation -= 360;
        else if (yRotation < -180)
            yRotation += 360;
        //mod xrotation
        if (xRotation > 180)
            xRotation -= 360;
        else if (xRotation < -180)
            xRotation += 360;

        if (xRotation > 90 || xRotation < -90)
            inverse_y = true;
        else
            inverse_y = false;

        if (fwdLocked) //try to lock x so that it is not inversed
            DoLock(lockSpdMult * Time.deltaTime);
    }
    
    private void ApplyCameraRotations()
    {
        orientation.rotation = Quaternion.Euler(0, yRotation, 0);

        //set rotation of cam
        Quaternion roll = Quaternion.identity;
        if (doRoll)
            roll = RollApply();

        //add wallRun axis and roll
        Quaternion camRot = roll * Quaternion.FromToRotation(Vector3.up, cameraAxis) * Quaternion.Euler(xRotation, yRotation, 0);
        if (barrelAngle != 0)//barrel roll
        {
            camHolder.rotation = Quaternion.AngleAxis(barrelAngle, camRot * Vector3.forward) * camRot;
        }
        else
        {
            camHolder.rotation = camRot;
        }
    }

    private void DoLock(float lerp)
    {
        inverse_y = false;
        if (xRotation > 90)
            xRotation -= Mathf.Lerp(0, xRotation - 90, lerp);
        else if (xRotation < -90)
            xRotation -= Mathf.Lerp(0, xRotation + 90, lerp);
    }

    private void DoFov()//set Fov based on speed
    {
        float newFov = Mathf.Clamp(globalFov + rb.linearVelocity.magnitude * fovMult, 0, globalFov + 30);
        GetComponent<Camera>().DOFieldOfView(newFov, 0.25f);
    }

    public void DoTilt(Vector3 addAxis, float strength, MonoBehaviour behaviour) // run every time new tilt is added or updated
    {
        if (float.IsNaN(addAxis.x))
            return;
        //add to tracked tilts
        tilts[behaviour] = addAxis.normalized * strength;

        DoNewAxis();
    }

    public void RemoveTilt(MonoBehaviour behaviour) // remove existing tilts
    {
        tilts.Remove(behaviour);

        DoNewAxis();
    }

    private void DoNewAxis()
    {
        Vector3 newAxis = Vector3.zero;
        if (tilts.Count == 0)
            newAxis = Vector3.up;
        else
        {
            foreach (Vector3 axis in tilts.Values)
            {
                newAxis += axis;
            }
            newAxis.Normalize();
        }
        lastAxis = cameraAxis;
        toNewAxis = DOTween.To(() => cameraAxis, x => cameraAxis = x, newAxis, 0.25f);//#duration

        //calc x correction strength - bump
        correctRatio = correctRatioCurve.Evaluate(Vector3.Angle(cameraAxis, newAxis));
    }

    private void FixCameraAxisLerp()
    {
        //get the current mouse rotation and find shift in x as a result of current lerp to new axis
        Quaternion tempDif = Quaternion.FromToRotation(lastAxis, cameraAxis);
        Quaternion mouseRot = Quaternion.Euler(xRotation, yRotation, 0);
        Vector3 angleNormal = mouseRot * Vector3.right;
        Vector3 start = Vector3.ProjectOnPlane(mouseRot * Vector3.forward, angleNormal);
        Vector3 end = Vector3.ProjectOnPlane(tempDif * mouseRot * Vector3.forward, angleNormal);
        float angleDif = Vector3.SignedAngle(start, end, angleNormal);
        
        //apply undo angle

        xRotation -= angleDif * correctRatio;

        lastAxis = cameraAxis;
    }

    public void DoRecoil(Vector3 tRotation, float snappiness)
    {
        //camHolder.DOLocalRotate(tRotation, Time.fixedDeltaTime * snappiness);
    }

    /*
    public void DoBarrel(float dir, int fix, float dur)
    {
        xRotation = -xRotation + 180 * fix + dir * 20 * 2;
        yRotation += 180;
        barrelAngle += 180 * (int)dir;
        sequence.Kill();
        sequence = DOTween.Sequence();
        sequence.Append(DOTween.To(() => barrelAngle, x => barrelAngle = x, 0, dur));//start tweening angle
    }
    */

    public void DoRoll(Vector3 dir, float dur)
    {
        doRoll = true;
        rollAxis = dir;
        rollTimer = dur;
        applyRatio = 0;
        DOTween.To(() => applyRatio, x => applyRatio = x, 1, dur).SetEase(rollCurve);
    }

    public void DoShrink(float dur) //#
    {
        mc.rolling = true;
        DOVirtual.DelayedCall(dur, () => 
        {
            mc.rolling = false;
        });
    }

    private Quaternion RollApply()
    {
        rollTimer -= Time.deltaTime;
        if (rollTimer < 0)
            doRoll = false;

        return Quaternion.AngleAxis(applyRatio * 360, rollAxis);
    }
}
