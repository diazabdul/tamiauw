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

    // Meniru pose dan lensa kamera gameplay (Camera.main) supaya preview terlihat persis seperti di game.
    public static void CopyCamera(Camera cam, Camera src, float aspect)
    {
        cam.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
        cam.orthographic = src.orthographic;
        cam.fieldOfView = src.fieldOfView;
        cam.orthographicSize = src.orthographicSize;
        cam.nearClipPlane = src.nearClipPlane;
        cam.farClipPlane = src.farClipPlane;
        cam.clearFlags = src.clearFlags;
        cam.backgroundColor = src.backgroundColor;
        cam.cullingMask = src.cullingMask;
        cam.aspect = aspect;
    }

    // Mematikan sementara kucing pemain (model, syal, penanda peran) di scene. Kembalikan dengan Restore.
    public static List<Object> HideCats()
    {
        var hidden = new List<Object>();
        var roots = new List<Component>();
        roots.AddRange(Object.FindObjectsOfType<TableCatPresenter>());
        roots.AddRange(Object.FindObjectsOfType<RoleMarker>());
        foreach (var c in roots)
        {
            foreach (var r in c.GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
            foreach (var cv in c.GetComponentsInChildren<Canvas>())
                if (cv.enabled) { cv.enabled = false; hidden.Add(cv); }
        }
        return hidden;
    }

    // Cincin lantai dan ikon peran dibuat RoleMarker sebagai objek akar tersendiri saat Play (bukan anak kucing),
    // jadi dicari lewat nama. Dipanggil tiap frame rekaman karena ikon bisa muncul lagi saat ronde mulai.
    public static void HideRoleMarkers()
    {
        foreach (var r in Object.FindObjectsOfType<SpriteRenderer>())
        {
            if (!r.enabled) continue;
            for (Transform t = r.transform; t != null; t = t.parent)
                if (t.name.StartsWith("PenandaLantai_") || t.name.StartsWith("IkonPeran_")) { r.enabled = false; break; }
        }
    }

    public static void Restore(List<Object> hidden)
    {
        if (hidden == null) return;
        foreach (var o in hidden)
        {
            if (o == null) continue;
            if (o is Renderer r) r.enabled = true;
            else if (o is Canvas c) c.enabled = true;
        }
    }
}
