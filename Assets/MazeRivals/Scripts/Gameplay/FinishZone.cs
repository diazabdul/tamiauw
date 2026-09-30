using UnityEngine;
using UnityEngine.Events;

public class FinishZone : MonoBehaviour
{
    public UnityEvent onBallFinish;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
            onBallFinish?.Invoke();
    }
}
