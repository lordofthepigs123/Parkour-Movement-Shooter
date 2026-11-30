using UnityEngine;

public class SimpleSpine : MonoBehaviour
{
    [Header("SimpleSpine")]
    [SerializeField] private Transform trackedSpine;
    [SerializeField] private Transform pivotTransform;
    [SerializeField] private Transform colTipTransform;
    [SerializeField] private float lerpMult;
    [SerializeField] private Transform tracker2;
    private float startTrackerDis;

    private void Start()
    {
        startTrackerDis = (colTipTransform.position - transform.position).magnitude;
    }

    private void Update()
    {  
        //central tracking position: soft lerp towards simple Rig
        transform.position = OribitalPosLerp(transform.position, trackedSpine.position, lerpMult * Time.deltaTime, pivotTransform);
        //setup secondary tracking position rotation: offset tip to make bone length consistent
        tracker2.position = FindSetDistancePoint();
        tracker2.rotation = colTipTransform.rotation;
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

    private Vector3 FindSetDistancePoint()
    {
        Vector3 scaletrackerDis = (colTipTransform.position - transform.position).normalized * startTrackerDis;
        return transform.position + scaletrackerDis;
    }
}
