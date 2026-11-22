using System.Collections.Generic;
using UnityEngine;

// Pembingkaian kamera 2.5D untuk foto dan rekaman preview papan (dipakai builder thumbnail dan perekam preview).
public static class LevelPreviewRig
{
    public const float Pitch = 40f;   // derajat di atas horizon (90 = lurus dari atas)

    // Mengatur kamera ortografis supaya seluruh papan (anak MejaPivot) pas di bingkai. False kalau papan tidak punya renderer.
    public static bool Frame(Camera cam, Transform pivot, float aspect, float pitch = Pitch)
    {
        bool any = false;
        Bounds local = new Bounds();
        foreach (var r in pivot.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = pivot.InverseTransformPoint(c);
                if (!any) { local = new Bounds(p, Vector3.zero); any = true; } else local.Encapsulate(p);
            }
        }
        if (!any) return false;

        float rad = pitch * Mathf.Deg2Rad;
        Vector3 dir = pivot.TransformDirection(new Vector3(0f, -Mathf.Sin(rad), -Mathf.Cos(rad)));   // melihat dari sisi +Z papan ke arah -Z (sisi pemain)
        Vector3 center = pivot.TransformPoint(local.center);

        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        cam.aspect = aspect;
        cam.transform.rotation = Quaternion.LookRotation(dir, pivot.up);
        cam.transform.position = center - dir * 80f;

        // Ukur kotak papan di ruang kamera, lalu geser dan skalakan supaya pas.
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 v = cam.transform.InverseTransformPoint(pivot.TransformPoint(corner));
            minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
            minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y);
        }
        cam.transform.position += cam.transform.right * ((minX + maxX) * 0.5f) + cam.transform.up * ((minY + maxY) * 0.5f);
        float halfW = (maxX - minX) * 0.5f * 1.06f, halfH = (maxY - minY) * 0.5f * 1.06f;
        cam.orthographicSize = Mathf.Max(halfH, halfW / aspect);
        return true;
    }

    // Mematikan sementara semua renderer di luar papan (meja dapur, rak, latar) supaya tidak menghalangi kamera.
    // Partikel dan bola tetap tampil. Kembalikan dengan Restore.
    public static List<Renderer> Isolate(Transform pivot)
    {
        var hidden = new List<Renderer>();
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (r.transform.IsChildOf(pivot)) continue;
            if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
            if (r.GetComponentInParent<BallController>() != null) continue;
            r.enabled = false;
            hidden.Add(r);
        }
        return hidden;
    }

    public static void Restore(List<Renderer> hidden)
    {
        if (hidden == null) return;
        foreach (var r in hidden) if (r != null) r.enabled = true;
    }
}
