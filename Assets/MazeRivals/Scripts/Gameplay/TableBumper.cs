using System.Collections;
using UnityEngine;

// Bumper ala pinball. Posisi objek = pusat bumper di plane. Visual (opsional) berdenyut saat kena.
public class TableBumper : MonoBehaviour
{
    public float radius = 0.6f;
    [Tooltip("Kecepatan minimal bola setelah terpental (bisa melebihi ballMaxSpeed sesaat).")]
    public float strength = 9f;
    public Transform visual;

    Vector3 _baseScale;
    Coroutine _pulse;

    void Awake()
    {
        if (visual != null) _baseScale = visual.localScale;
    }

    public void Pulse()
    {
        if (visual == null || !isActiveAndEnabled) return;
        if (_pulse != null)
        {
            StopCoroutine(_pulse);
            visual.localScale = _baseScale;
        }
        _pulse = StartCoroutine(PulseRoutine());
    }

    IEnumerator PulseRoutine()
    {
        const float duration = 0.18f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            visual.localScale = _baseScale * (1f + 0.25f * k);
            yield return null;
        }
        visual.localScale = _baseScale;
        _pulse = null;
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.3f, 0.6f, 0.9f);
        Gizmos.DrawWireSphere(Vector3.zero, radius);
    }
}
