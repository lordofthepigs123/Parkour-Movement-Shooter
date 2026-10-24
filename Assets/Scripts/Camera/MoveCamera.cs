using UnityEngine;

public class MoveCamera : MonoBehaviour
{
    [Header("MoveCamera")]
    public float cameraUpDis;
    public float cameraForwardDis;

    [HideInInspector] public bool rolling;

    [Header("Components")]
    public Transform headPos;

    void Update()
    {
        Vector3 desiPos = headPos.position;
        desiPos += headPos.up * cameraUpDis + headPos.forward * cameraForwardDis;
        transform.position = desiPos;
    }
}
