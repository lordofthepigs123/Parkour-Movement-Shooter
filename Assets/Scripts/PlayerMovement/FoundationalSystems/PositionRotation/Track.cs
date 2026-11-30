using UnityEngine;

public class Track : MonoBehaviour
{
    [SerializeField] Transform trackTransform;

    private void Update()
    {
        transform.position = trackTransform.position;
    }
}
