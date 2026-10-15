using UnityEngine;

// Dipasang oleh Plane2DWorld di collider pagar 2D. Meneruskan benturan bola ke dunia (untuk suara).
public class Wall2D : MonoBehaviour
{
    Plane2DWorld _world;

    public void Init(Plane2DWorld world) => _world = world;

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (_world == null || collision.rigidbody != _world.Body) return;
        _world.RaiseWallHit(collision.relativeVelocity.magnitude);
    }
}
