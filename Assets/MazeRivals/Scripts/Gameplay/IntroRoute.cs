using System.Collections.Generic;
using UnityEngine;

// Menghitung jalur bola dari titik awal ke finish secara otomatis (grid + A*), dari dinding, lubang, bumper, dan kompor di level.
// Dipakai intro ronde untuk menyorot jalur. Mengembalikan titik-titik di koordinat bidang meja (x, z lokal), atau null kalau gagal.
public static class IntroRoute
{
    const float Cell = 0.3f;

    struct Poly { public List<Vector2> pts; }
    struct Circ { public Vector2 c; public float r; }

    public static List<Vector2> Compute(TableSurface table, Vector2 start, Vector2 goal, float ballRadius)
    {
        if (table == null) return null;
        float inflate = ballRadius + 0.12f;

        var polys = new List<Poly>();
        var circs = new List<Circ>();
        foreach (var wall in table.GetComponentsInChildren<TableWall>(false))
        {
            if (!wall.enabled) continue;
            var box = wall.GetComponent<BoxCollider>();
            if (box == null) continue;
            var pts = new List<Vector2>(8);
            Vector3 h = box.size * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        pts.Add(table.WorldToPlane(box.transform.TransformPoint(box.center + new Vector3(sx * h.x, sy * h.y, sz * h.z))));
            var hull = Hull(pts);
            if (hull.Count >= 3) polys.Add(new Poly { pts = hull });
        }
        foreach (var hole in table.GetComponentsInChildren<TableHole>(false))
            if (hole.enabled) circs.Add(new Circ { c = table.WorldToPlane(hole.transform.position), r = hole.radius });
        foreach (var b in table.GetComponentsInChildren<TableBumper>(false))
            if (b.enabled) circs.Add(new Circ { c = table.WorldToPlane(b.transform.position), r = b.radius });
        for (int i = 0; i < StoveTrap.All.Count; i++)
            circs.Add(new Circ { c = table.WorldToPlane(StoveTrap.All[i].transform.position), r = StoveTrap.All[i].radius });

        Vector2 min = table.center - table.size * 0.5f;
        int nx = Mathf.CeilToInt(table.size.x / Cell), ny = Mathf.CeilToInt(table.size.y / Cell);
        if (nx < 4 || ny < 4 || nx * ny > 40000) return null;

        var clear = new float[nx * ny];
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                Vector2 p = min + new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
                float d = Mathf.Min(
                    Mathf.Min(p.x - min.x, min.x + table.size.x - p.x),
                    Mathf.Min(p.y - min.y, min.y + table.size.y - p.y));
                for (int i = 0; i < polys.Count; i++) d = Mathf.Min(d, PolyDist(polys[i].pts, p));
                for (int i = 0; i < circs.Count; i++) d = Mathf.Min(d, (p - circs[i].c).magnitude - circs[i].r);
                clear[y * nx + x] = d;
            }

        int s = NearestFree(clear, nx, ny, min, start, inflate);
        int g = NearestFree(clear, nx, ny, min, goal, inflate);
        if (s < 0 || g < 0) return null;

        // A* 8 arah; biaya naik saat dekat rintangan supaya jalur cenderung di tengah lorong
        var cost = new float[nx * ny];
        var from = new int[nx * ny];
        for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; from[i] = -1; }
        var open = new SortedSet<(float f, int i)>();
        cost[s] = 0f;
        open.Add((Heur(s, g, nx), s));
        bool found = false;
        while (open.Count > 0)
        {
            var top = open.Min; open.Remove(top);
            int cur = top.i;
            if (cur == g) { found = true; break; }
            int cx = cur % nx, cy = cur / nx;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int px = cx + dx, py = cy + dy;
                    if (px < 0 || py < 0 || px >= nx || py >= ny) continue;
                    int ni = py * nx + px;
                    if (clear[ni] < inflate) continue;
                    if (dx != 0 && dy != 0 && (clear[cy * nx + px] < inflate || clear[py * nx + cx] < inflate)) continue;
                    float len = (dx != 0 && dy != 0) ? 1.4142f : 1f;
                    float soft = Mathf.Max(0f, (inflate + 0.7f) - clear[ni]) * 2.5f;
                    float c = cost[cur] + len * (1f + soft);
                    if (c < cost[ni])
                    {
                        cost[ni] = c; from[ni] = cur;
                        open.Add((c + Heur(ni, g, nx), ni));
                    }
                }
        }
        if (!found) return null;

        var cells = new List<Vector2>();
        for (int i = g; i != -1; i = from[i])
            cells.Add(min + new Vector2((i % nx + 0.5f) * Cell, (i / nx + 0.5f) * Cell));
        cells.Reverse();
        cells.Insert(0, start);
        cells.Add(goal);

        // Sederhanakan lewat garis pandang, haluskan, lalu ratakan jaraknya
        var simple = new List<Vector2> { cells[0] };
        int a = 0;
        while (a < cells.Count - 1)
        {
            int b = cells.Count - 1;
            while (b > a + 1 && !LineClear(clear, nx, ny, min, cells[a], cells[b], inflate * 0.95f)) b--;
            simple.Add(cells[b]);
            a = b;
        }
        for (int it = 0; it < 3; it++) simple = Chaikin(simple);
        return Resample(simple, 0.3f);
    }

    static float Heur(int i, int g, int nx)
    {
        float dx = Mathf.Abs(i % nx - g % nx), dy = Mathf.Abs(i / nx - g / nx);
        return (dx + dy) + (1.4142f - 2f) * Mathf.Min(dx, dy);
    }

    static int NearestFree(float[] clear, int nx, int ny, Vector2 min, Vector2 p, float inflate)
    {
        int cx = Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / Cell), 0, nx - 1);
        int cy = Mathf.Clamp(Mathf.FloorToInt((p.y - min.y) / Cell), 0, ny - 1);
        for (int r = 0; r < 25; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= nx || y >= ny) continue;
                    if (clear[y * nx + x] >= inflate) return y * nx + x;
                }
        return -1;
    }

    static bool LineClear(float[] clear, int nx, int ny, Vector2 min, Vector2 a, Vector2 b, float need)
    {
        float len = (b - a).magnitude;
        int steps = Mathf.Max(1, Mathf.CeilToInt(len / 0.12f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / Cell), 0, nx - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((p.y - min.y) / Cell), 0, ny - 1);
            if (clear[y * nx + x] < need) return false;
        }
        return true;
    }

    static List<Vector2> Chaikin(List<Vector2> pts)
    {
        if (pts.Count < 3) return pts;
        var o = new List<Vector2> { pts[0] };
        for (int i = 0; i < pts.Count - 1; i++)
        {
            o.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.25f));
            o.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.75f));
        }
        o.Add(pts[pts.Count - 1]);
        return o;
    }

    static List<Vector2> Resample(List<Vector2> pts, float step)
    {
        var o = new List<Vector2> { pts[0] };
        float acc = 0f;
        for (int i = 1; i < pts.Count; i++)
        {
            Vector2 a = pts[i - 1], b = pts[i];
            float seg = (b - a).magnitude;
            while (acc + seg >= step)
            {
                float t = (step - acc) / seg;
                a = Vector2.Lerp(a, b, t);
                o.Add(a);
                seg = (b - a).magnitude;
                acc = 0f;
            }
            acc += seg;
        }
        if ((o[o.Count - 1] - pts[pts.Count - 1]).sqrMagnitude > 0.01f) o.Add(pts[pts.Count - 1]);
        return o;
    }

    // Jarak titik ke poligon cembung: 0 di dalam.
    static float PolyDist(List<Vector2> poly, Vector2 p)
    {
        bool inside = true;
        float best = float.MaxValue;
        int n = poly.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % n];
            Vector2 ab = b - a;
            float cr = ab.x * (p.y - a.y) - ab.y * (p.x - a.x);
            if (cr < 0f) inside = false;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
        }
        return inside ? 0f : best;
    }

    static List<Vector2> Hull(List<Vector2> points)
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

    static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
}
