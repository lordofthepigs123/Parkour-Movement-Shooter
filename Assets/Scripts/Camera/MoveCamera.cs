using UnityEngine;

public class MoveCamera : MonoBehaviour
{
    [Header("MoveCamera")]
    [SerializeField] private Vector3 cameraDisplaceDis;
    [HideInInspector] public bool rolling;

    [Header("Components")]
    public Transform headPos;

    void Update()
    {
        transform.position = headPos.TransformPoint(cameraDisplaceDis);
    }
}
