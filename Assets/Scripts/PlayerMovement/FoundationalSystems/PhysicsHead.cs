using UnityEngine;

public class PhysicsHead : MonoBehaviour
{
    [Header("PhysicsHead")] 
    [SerializeField] private LayerMask whatIsGround;
    [SerializeField] private float maxImpartForce;
    [SerializeField] private float impartSpringMult;
    [Header("Components")] 
    [SerializeField] private Transform targetTransform;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform jointTransform;
    [SerializeField] private Transform RotationHolderChild;
    private ConfigurableJoint joint;


    private void Start()
    {
        joint = GetComponent<ConfigurableJoint>();
        joint.connectedAnchor = playerTransform.InverseTransformPoint(jointTransform.position);
    }

    private void Update()
    {
        RotationHolderChild.rotation = targetTransform.rotation;
    }
    private void FixedUpdate()
    {
        HeadMovement();
    }

    private void HeadMovement()
    {
        //calc target position
        Vector3 relativeDesiPos = playerTransform.InverseTransformPoint(targetTransform.position);
        joint.targetPosition = -relativeDesiPos + joint.connectedAnchor;
    }
}
