using UnityEngine;

public class SimpleSpine : MonoBehaviour
{
    [Header("SimpleSpine")]
    [SerializeField] private Transform trackedSpine;
    [SerializeField] private Transform pivotTransform;
    [SerializeField] private Transform tipTransform;
    [SerializeField] private float lerpMult;
    [SerializeField] private Transform tracker2;
    private float mple2Length;
    private void Start()
    {
        mple2Length = (tipTransform.position - transform.position).magnitude;
    }
    private void Update()
    {  
        //central tracking position: soft lerp towards simple Rig
        transform.position = OribitalPosLerp(transform.position, trackedSpine.position, lerpMult * Time.deltaTime, pivotTransform);
        //setup secondary tracking position rotation: offset tip to make bone length consistent
        tracker2.position = PushOutPosition(transform.position, tipTransform.position, mple2Length);
        tracker2.rotation = tipTransform.rotation;
    }

    private Vector3 OribitalPosLerp(Vector3 start, Vector3 end, float t, Transform orbit)
    {
        start = orbit.InverseTransformPoint(start);
        end = orbit.InverseTransformPoint(end);
        //intermediate magnitude lerp
        t = Mathf.Clamp(t, 0, 1);
        float newMag = Mathf.Lerp(start.magnitude, end.magnitude, t);

        Quaternion angDis = Quaternion.FromToRotation(start, end);
        //propotionalise displacement quaternion by t
        Quaternion angApply = Quaternion.Slerp(Quaternion.identity, angDis, t);
        
        return orbit.TransformPoint(angApply * (start.normalized * newMag));
    }

    private Vector3 PushOutPosition(Vector3 anchor, Vector3 pos, float mag)
    {
        Vector3 dis = pos - anchor;
        Vector3 pushOutPosition = anchor + dis.normalized * mag;

        return pushOutPosition;
    }
}
