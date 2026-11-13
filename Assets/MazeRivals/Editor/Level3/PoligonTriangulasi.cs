using System.Collections.Generic;
using UnityEngine;

namespace Tamiauw.Level3.EditorTools
{
    // Triangulasi poligon 2D berlubang: lubang disambung ke tepi luar (bridging), lalu ear clipping.
    // Hasil segitiga berorientasi CCW di bidang (x, y).
    public static class PoligonTriangulasi
    {
        const float Eps = 1e-6f;

        public static bool Triangulasi(List<Vector2> luar, List<List<Vector2>> lubang,
            List<Vector2> titikHasil, List<int> segitiga)
        {
            var poly = new List<Vector2>(luar);
            if (Luas(poly) < 0f) poly.Reverse();

            // Lubang harus CW; disambung mulai dari yang paling kanan.
            var daftar = new List<List<Vector2>>();
            foreach (var h in lubang)
            {
                var c = new List<Vector2>(h);
                if (Luas(c) > 0f) c.Reverse();
                daftar.Add(c);
            }
            daftar.Sort((a, b) => MaxX(b).CompareTo(MaxX(a)));

            foreach (var h in daftar)
            {
                if (!Sambung(poly, h, out poly))
                {
                    Debug.LogError("Triangulasi: gagal menyambung lubang ke tepi luar.");
                    return false;
                }
            }

            titikHasil.Clear();
            titikHasil.AddRange(poly);
            return EarClip(poly, segitiga);
        }

        public static float Luas(List<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 u = p[i], v = p[(i + 1) % p.Count];
                a += u.x * v.y - v.x * u.y;
            }
            return a * 0.5f;
        }

        static float MaxX(List<Vector2> p)
        {
            float m = float.MinValue;
            foreach (var v in p) m = Mathf.Max(m, v.x);
            return m;
        }

        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

        static bool DalamSegitiga(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(a, b, p), d2 = Cross(b, c, p), d3 = Cross(c, a, p);
            bool adaNeg = d1 < -Eps || d2 < -Eps || d3 < -Eps;
            bool adaPos = d1 > Eps || d2 > Eps || d3 > Eps;
            return !(adaNeg && adaPos);
        }

        // Metode Eberly: sinar dari titik paling kanan lubang ke +x, cari titik luar yang terlihat.
        static bool Sambung(List<Vector2> poly, List<Vector2> hole, out List<Vector2> hasil)
        {
            hasil = poly;
            int mi = 0;
            for (int i = 1; i < hole.Count; i++)
                if (hole[i].x > hole[mi].x) mi = i;
            Vector2 m = hole[mi];

            int n = poly.Count;
            int edge = -1;
            float bestX = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                if ((a.y > m.y) == (b.y > m.y)) continue;
                float t = (m.y - a.y) / (b.y - a.y);
                float x = a.x + t * (b.x - a.x);
                if (x < m.x - Eps || x >= bestX) continue;
                bestX = x;
                edge = i;
            }
            if (edge < 0) return false;

            Vector2 hit = new Vector2(bestX, m.y);
            int next = (edge + 1) % n;
            int pi = poly[edge].x > poly[next].x ? edge : next;
            Vector2 p = poly[pi];

            // Titik refleks di dalam segitiga (m, hit, p) menghalangi; pilih yang sudutnya terkecil terhadap sinar.
            float bestSudut = float.MaxValue;
            float bestJarak = float.MaxValue;
            int pilihan = -1;
            for (int j = 0; j < n; j++)
            {
                if (j == pi) continue;
                Vector2 v = poly[j];
                Vector2 prev = poly[(j - 1 + n) % n], nx = poly[(j + 1) % n];
                if (Cross(prev, v, nx) > Eps) continue; // cembung, tidak menghalangi
                if (!DalamSegitiga(v, m, hit, p)) continue;
                Vector2 d = v - m;
                float sudut = Mathf.Atan2(Mathf.Abs(d.y), d.x);
                float jarak = d.sqrMagnitude;
                if (sudut < bestSudut - Eps || (Mathf.Abs(sudut - bestSudut) <= Eps && jarak < bestJarak))
                {
                    bestSudut = sudut;
                    bestJarak = jarak;
                    pilihan = j;
                }
            }
            if (pilihan >= 0) pi = pilihan;

            hasil = new List<Vector2>(n + hole.Count + 2);
            for (int i = 0; i <= pi; i++) hasil.Add(poly[i]);
            for (int k = 0; k <= hole.Count; k++) hasil.Add(hole[(mi + k) % hole.Count]);
            for (int i = pi; i < n; i++) hasil.Add(poly[i]);
            return true;
        }

        static bool EarClip(List<Vector2> pts, List<int> tris)
        {
            tris.Clear();
            var idx = new List<int>(pts.Count);
            for (int i = 0; i < pts.Count; i++) idx.Add(i);

            int pengaman = pts.Count * pts.Count;
            while (idx.Count > 3 && pengaman-- > 0)
            {
                bool dapat = false;
                int c = idx.Count;
                for (int i = 0; i < c; i++)
                {
                    int ia = idx[(i - 1 + c) % c], ib = idx[i], ic = idx[(i + 1) % c];
                    Vector2 a = pts[ia], b = pts[ib], cc = pts[ic];
                    if (Cross(a, b, cc) <= Eps) continue; // refleks / segaris

                    bool terhalang = false;
                    for (int j = 0; j < c; j++)
                    {
                        int k = idx[j];
                        if (k == ia || k == ib || k == ic) continue;
                        Vector2 q = pts[k];
                        // Titik duplikat dari jembatan lubang diabaikan.
                        if (q == a || q == b || q == cc) continue;
                        if (DalamSegitiga(q, a, b, cc)) { terhalang = true; break; }
                    }
                    if (terhalang) continue;

                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    idx.RemoveAt(i);
                    dapat = true;
                    break;
                }

                if (!dapat)
                {
                    // Buang titik paling segaris (degenerate) lalu coba lagi.
                    int buang = 0;
                    float minAbs = float.MaxValue;
                    for (int i = 0; i < c; i++)
                    {
                        float cr = Mathf.Abs(Cross(pts[idx[(i - 1 + c) % c]], pts[idx[i]], pts[idx[(i + 1) % c]]));
                        if (cr < minAbs) { minAbs = cr; buang = i; }
                    }
                    if (minAbs > 1e-3f)
                    {
                        Debug.LogWarning("Triangulasi: tidak menemukan ear, sisa " + c + " titik.");
                        return false;
                    }
                    idx.RemoveAt(buang);
                }
            }

            if (idx.Count == 3 && Cross(pts[idx[0]], pts[idx[1]], pts[idx[2]]) > Eps)
            {
                tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]);
            }
            return true;
        }
    }
}
