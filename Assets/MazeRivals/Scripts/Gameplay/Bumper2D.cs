using UnityEngine;

// Dipasang oleh Plane2DWorld di collider bumper 2D. Meneruskan tabrakan bola ke dunia dan marker.
public class Bumper2D : MonoBehaviour
{
    Plane2DWorld _world;
    TableBumper _marker;
    Vector2 _center;

    public void Init(Plane2DWorld world, TableBumper marker, Vector2 center)
    {
        _world = world;
        _marker = marker;
        _center = center;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (_world == null || collision.rigidbody != _world.Body) return;

        Vector2 dir = collision.rigidbody.position - _center;
        if (dir.sqrMagnitude < 1e-6f) dir = Vector2.up;

        _world.RaiseBumperHit(dir.normalized, _marker.strength);
        _marker.Pulse();
    }
}
