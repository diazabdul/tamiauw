using UnityEngine;

public enum ZoneType { Sticky, Slippery, BoostPad, Fan }
public enum ZoneShape { Circle, Box }

// Zona di permukaan meja yang mengubah gerak bola. Taruh di objek tanpa skala (visual sebagai child).
// Arah BoostPad/Fan = sumbu depan (biru) objek ini.
public class TablePlaneZone : MonoBehaviour
{
    public ZoneType type = ZoneType.Sticky;
    public ZoneShape shape = ZoneShape.Circle;
    [Tooltip("Radius (bentuk Circle).")]
    public float radius = 1.5f;
    [Tooltip("Lebar (x) dan panjang (y) searah sumbu depan (bentuk Box).")]
    public Vector2 size = new Vector2(3f, 3f);
    [Tooltip("Sticky: tambahan drag. Slippery: pengali drag (0 = tanpa hambatan). BoostPad: tambahan kecepatan saat masuk. Fan: percepatan dorong.")]
    public float strength = 4f;

    void OnDrawGizmos()
    {
        Color c;
        switch (type)
        {
            case ZoneType.Sticky: c = new Color(0.9f, 0.6f, 0.1f); break;
            case ZoneType.Slippery: c = new Color(0.3f, 0.6f, 1f); break;
            case ZoneType.BoostPad: c = new Color(0.2f, 0.9f, 0.3f); break;
            default: c = new Color(0.8f, 0.8f, 0.9f); break;
        }
        Gizmos.color = c;

        if (shape == ZoneShape.Circle)
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, new Vector3(1f, 0.01f, 1f));
            Gizmos.DrawWireSphere(Vector3.zero, radius);
        }
        else
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 0f, size.y));
        }

        if (type == ZoneType.BoostPad || type == ZoneType.Fan)
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawRay(Vector3.zero, Vector3.forward * 1.5f);
            Gizmos.DrawRay(Vector3.forward * 1.5f, new Vector3(-0.3f, 0f, -0.3f));
            Gizmos.DrawRay(Vector3.forward * 1.5f, new Vector3(0.3f, 0f, -0.3f));
        }
    }
}
