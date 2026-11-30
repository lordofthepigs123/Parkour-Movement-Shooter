using UnityEngine;
using DG.Tweening;

public class ProceduralRecoil : MonoBehaviour
{
    [SerializeField] PlayerStats ps;
    [SerializeField] ComboCounter cc;
    [SerializeField] PlayerColliderManager cm;
    [SerializeField] Rigidbody rb;
    [SerializeField] Transform cam;
    [SerializeField] PlayerCam pc;
    [SerializeField] float recoilX;
    [SerializeField] float recoilY;
    [SerializeField] float recoilZ;
    [SerializeField] float kickBackZ;
    [SerializeField] float boostForce;

    public float snappiness, returnAmount;

    private Vector3 currentRotation, targetRotation, targetPosition, initialGunPosition;
    private Tweener rotateTween, gunPosTween;

    private void Start()
    {
        initialGunPosition = transform.localPosition;
        rotateTween = transform.DOLocalRotate(targetRotation, Time.fixedDeltaTime * snappiness).SetAutoKill(false)
        .Pause(); // continous rotate tween

        gunPosTween = transform.DOLocalMove(targetPosition, Time.fixedDeltaTime * snappiness).SetAutoKill(false)
        .Pause(); // continous gun Position
    }

    private void Update()
    {
        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, Time.deltaTime * returnAmount);
        rotateTween.ChangeEndValue(targetRotation, Time.fixedDeltaTime * snappiness, true).Restart();
        pc.DoRecoil(targetRotation, snappiness); //camera

        cam.localRotation = Quaternion.Euler(currentRotation);

        back(); // kick back
    }

    public void recoil()
    {
        targetPosition -= new Vector3(0, 0, kickBackZ);
        targetRotation += new Vector3(recoilX, Random.Range(-recoilY, recoilY), Random.Range(-recoilZ, recoilZ));
        recoilBoost();
    }
    

    private void back()
    {
        targetPosition = Vector3.Lerp(targetPosition, initialGunPosition, Time.deltaTime * returnAmount);
        gunPosTween.ChangeEndValue(targetPosition, Time.fixedDeltaTime * snappiness, true).Restart();
    }

    private void recoilBoost()
    {
        if (!cm.Grounded)
        {
            float newBoostForce = boostForce;
            rb.AddForce(-cam.forward * newBoostForce, ForceMode.Impulse);
            cc.onRecoilBoost();
        }
    }
}
