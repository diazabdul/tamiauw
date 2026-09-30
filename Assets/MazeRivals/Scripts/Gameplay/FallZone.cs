using UnityEngine;
using UnityEngine.Events;

public class FallZone : MonoBehaviour
{
    public UnityEvent onBallFell;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
            onBallFell?.Invoke();
    }
}
