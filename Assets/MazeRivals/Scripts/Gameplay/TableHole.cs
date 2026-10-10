using UnityEngine;

// Lubang di meja. Posisi objek = pusat lubang (x, z lokal meja).
public class TableHole : MonoBehaviour
{
    public float radius = 0.8f;

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(Vector3.zero, radius);
    }
}
