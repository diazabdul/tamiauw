using System.Collections.Generic;
using UnityEngine;

// Pembuat mesh prosedural untuk kompor dan api (tanpa aset eksternal).
public static class StoveMeshes
{
    // Bubut: profil (radius, tinggi) diputar mengelilingi sumbu Y. Hasil double-sided supaya aman dilihat dari mana saja.
    public static Mesh Lathe(Vector2[] profile, int segments)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        int rows = profile.Length;
        for (int i = 0; i < rows; i++)
            for (int s = 0; s <= segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
            }
        int stride = segments + 1;
        for (int i = 0; i < rows - 1; i++)
            for (int s = 0; s < segments; s++)
            {
                int a = i * stride + s, b = a + 1, c = a + stride, d = c + 1;
                t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c);
            }
        var m = new Mesh { name = "Lathe" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static Mesh _flame;
    // Lidah api bentuk tetesan terbalik, tinggi 1, lebar dasar 1 (di-scale oleh pemakai).
    public static Mesh FlameMesh()
    {
        if (_flame != null) return _flame;
        _flame = Lathe(new[] {
            new Vector2(0.00f, 0.00f), new Vector2(0.30f, 0.04f), new Vector2(0.42f, 0.20f), new Vector2(0.36f, 0.42f),
            new Vector2(0.22f, 0.66f), new Vector2(0.10f, 0.86f), new Vector2(0.00f, 1.00f) }, 10);
        _flame.name = "FlameMesh";
        return _flame;
    }
}
