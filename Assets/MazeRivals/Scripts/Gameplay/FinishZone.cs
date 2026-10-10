using UnityEngine;
using UnityEngine.Events;

public class FinishZone : MonoBehaviour
{
    public UnityEvent onBallFinish;

    BoxCollider _box;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
            onBallFinish?.Invoke();
    }

    // Tes di bidang meja (sumbu y diabaikan), dipakai bola yang berjalan di simulasi 2D.
    public bool ContainsWorldPoint(Vector3 worldPoint, float padding)
    {
        if (_box == null) _box = GetComponent<BoxCollider>();
        if (_box == null) return false;

        Vector3 l = transform.InverseTransformPoint(worldPoint) - _box.center;
        return Mathf.Abs(l.x) <= _box.size.x * 0.5f + padding
            && Mathf.Abs(l.z) <= _box.size.z * 0.5f + padding;
    }
}
