using System.IO;
using UnityEditor;
using UnityEngine;

// Menyimpan tangkapan Main Camera (tanpa HUD) ke Captures/kamera.png di folder project. Untuk memeriksa tampilan latar.
public static class CameraCapture
{
    [MenuItem("Tools/Maze Rivals/Simpan Tangkapan Kamera", priority = 90)]
    static void Capture()
    {
        Camera cam = Camera.main;
        if (cam == null) { Debug.LogWarning("Main Camera tidak ditemukan."); return; }
        var rt = new RenderTexture(1920, 1080, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        cam.targetTexture = old;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Directory.CreateDirectory("Captures");
        File.WriteAllBytes("Captures/kamera.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("Tangkapan kamera disimpan: " + Path.GetFullPath("Captures/kamera.png"));
    }
}
