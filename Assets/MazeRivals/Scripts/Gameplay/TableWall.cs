using UnityEngine;

// Penghalang bola di atas meja. Footprint BoxCollider objek ini dicerminkan ke dunia 2D.
[RequireComponent(typeof(BoxCollider))]
public class TableWall : MonoBehaviour
{
    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
