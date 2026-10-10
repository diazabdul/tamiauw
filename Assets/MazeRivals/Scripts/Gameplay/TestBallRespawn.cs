using UnityEngine;

public class TestBallRespawn : MonoBehaviour
{
    [SerializeField] Vector3 startPos;

    void Update()
    {
        if (transform.position.y < 2f)
        {
            transform.position = startPos;
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
