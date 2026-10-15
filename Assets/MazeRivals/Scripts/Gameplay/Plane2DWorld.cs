using System.Collections.Generic;
using UnityEngine;

// Dunia Physics2D tersembunyi: pagar statis + satu Rigidbody2D bola, dalam koordinat plane meja.
// Dibuat saat level dimuat dan ikut terhapus bersama scene level.
public class Plane2DWorld : MonoBehaviour
{
    public struct HoleInfo
    {
        public Vector2 position;
        public float radius;
    }

    public struct ZoneInfo
    {
        public ZoneType type;
        public ZoneShape shape;
        public Vector2 center;
        public float radius;
        public Vector2 halfSize;
        public Vector2 forward;
        public Vector2 right;
        public float strength;

        public bool Contains(Vector2 p)
        {
            Vector2 d = p - center;
            if (shape == ZoneShape.Circle)
                return d.sqrMagnitude <= radius * radius;
            return Mathf.Abs(Vector2.Dot(d, right)) <= halfSize.x
                && Mathf.Abs(Vector2.Dot(d, forward)) <= halfSize.y;
        }
    }

    readonly List<HoleInfo> _holes = new List<HoleInfo>();
    readonly List<ZoneInfo> _zones = new List<ZoneInfo>();

    public Rigidbody2D Body { get; private set; }
    public IReadOnlyList<HoleInfo> Holes => _holes;
    public IReadOnlyList<ZoneInfo> Zones => _zones;

    public event System.Action<Vector2, float> BumperHit;
    public void RaiseBumperHit(Vector2 direction, float strength) => BumperHit?.Invoke(direction, strength);

    // Kecepatan benturan bola dengan pagar (untuk suara).
    public event System.Action<float> WallHit;
    public void RaiseWallHit(float speed) => WallHit?.Invoke(speed);

    public static Plane2DWorld Create(TableSurface table, GameConfig config, float ballRadius)
    {
        var go = new GameObject("[Plane2D]");
        var world = go.AddComponent<Plane2DWorld>();
        world.Build(table, config, ballRadius);
        return world;
    }

    void Build(TableSurface table, GameConfig config, float ballRadius)
    {
        var wallMat = new PhysicsMaterial2D("PlaneWall") { friction = 0f, bounciness = config.wallBounciness };
        var ballMat = new PhysicsMaterial2D("PlaneBall") { friction = 0f, bounciness = 0f };

        // Hanya marker yang aktif (GameObject aktif dan komponen enabled) yang dihitung.
        foreach (var wall in table.GetComponentsInChildren<TableWall>(false))
        {
            if (!wall.enabled) continue;
            BuildWall(table, wall, wallMat);
        }

        foreach (var hole in table.GetComponentsInChildren<TableHole>(false))
        {
            if (!hole.enabled) continue;
            Vector2 p = table.WorldToPlane(hole.transform.position);
            _holes.Add(new HoleInfo { position = p, radius = hole.radius });
        }

        foreach (var zone in table.GetComponentsInChildren<TablePlaneZone>(false))
        {
            if (!zone.enabled) continue;
            Vector3 f = table.transform.InverseTransformDirection(zone.transform.forward);
            Vector2 forward = new Vector2(f.x, f.z);
            forward = forward.sqrMagnitude < 1e-4f ? Vector2.up : forward.normalized;

            _zones.Add(new ZoneInfo
            {
                type = zone.type,
                shape = zone.shape,
                center = table.WorldToPlane(zone.transform.position),
                radius = zone.radius,
                halfSize = zone.size * 0.5f,
                forward = forward,
                right = new Vector2(forward.y, -forward.x),
                strength = zone.strength
            });
        }

        foreach (var bumper in table.GetComponentsInChildren<TableBumper>(false))
        {
            if (!bumper.enabled) continue;
            Vector2 c = table.WorldToPlane(bumper.transform.position);
            var go = new GameObject("Bumper_" + bumper.name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(c.x, c.y, 0f);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = bumper.radius;
            col.sharedMaterial = wallMat;
            go.AddComponent<Bumper2D>().Init(this, bumper, c);
        }

        var ballGO = new GameObject("Ball2D");
        ballGO.transform.SetParent(transform, false);
        Body = ballGO.AddComponent<Rigidbody2D>();
        Body.gravityScale = 0f;
        Body.freezeRotation = true;
        Body.drag = config.ballLinearDrag;
        Body.interpolation = RigidbodyInterpolation2D.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Body.sleepMode = RigidbodySleepMode2D.NeverSleep;

        var circle = ballGO.AddComponent<CircleCollider2D>();
        circle.radius = ballRadius;
        circle.sharedMaterial = ballMat;

        Body.simulated = false;
    }

    void BuildWall(TableSurface table, TableWall wall, PhysicsMaterial2D mat)
    {
        var box = wall.GetComponent<BoxCollider>();
        if (box == null) return;

        var footprint = new List<Vector2>(8);
        Vector3 h = box.size * 0.5f;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 world = box.transform.TransformPoint(box.center + new Vector3(sx * h.x, sy * h.y, sz * h.z));
                    footprint.Add(table.WorldToPlane(world));
                }

        List<Vector2> hull = ConvexHull(footprint);
        if (hull.Count < 3)
        {
            Debug.LogWarning("TableWall '" + wall.name + "' terlalu tipis untuk dicerminkan ke 2D.", wall);
            return;
        }

        var go = new GameObject("Wall_" + wall.name);
        go.transform.SetParent(transform, false);
        var poly = go.AddComponent<PolygonCollider2D>();
        poly.SetPath(0, hull);
        poly.sharedMaterial = mat;
        go.AddComponent<Wall2D>().Init(this);
    }

    static List<Vector2> ConvexHull(List<Vector2> points)
    {
        points.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

        var hull = new List<Vector2>();
        for (int pass = 0; pass < 2; pass++)
        {
            int start = hull.Count;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 p = points[i];
                while (hull.Count >= start + 2 && Cross(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 1e-5f)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            hull.RemoveAt(hull.Count - 1);
            points.Reverse();
        }
        return hull;
    }

    static float Cross(Vector2 o, Vector2 a, Vector2 b)
    {
        return (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
    }
}
