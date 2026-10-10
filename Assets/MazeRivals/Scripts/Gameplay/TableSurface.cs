using UnityEngine;

// Marker di MejaPivot. Koordinat plane: x = x lokal meja, y = z lokal meja.
public class TableSurface : MonoBehaviour
{
    [Tooltip("Tinggi permukaan atas meja (y lokal MejaPivot).")]
    public float surfaceHeight;
    [Tooltip("Pusat area meja di plane (x, z lokal).")]
    public Vector2 center;
    [Tooltip("Ukuran area meja di plane. Bola yang pusatnya keluar area ini jatuh.")]
    public Vector2 size = new Vector2(24f, 12f);

    public bool Contains(Vector2 p)
    {
        return Mathf.Abs(p.x - center.x) <= size.x * 0.5f
            && Mathf.Abs(p.y - center.y) <= size.y * 0.5f;
    }

    public Vector3 PlaneToWorld(Vector2 p, float lift)
    {
        return transform.TransformPoint(new Vector3(p.x, surfaceHeight + lift, p.y));
    }

    public Vector2 WorldToPlane(Vector3 world)
    {
        Vector3 l = transform.InverseTransformPoint(world);
        return new Vector2(l.x, l.z);
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        Gizmos.DrawWireCube(new Vector3(center.x, surfaceHeight, center.y), new Vector3(size.x, 0f, size.y));
    }
}
