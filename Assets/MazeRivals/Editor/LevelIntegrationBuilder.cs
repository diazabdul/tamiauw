using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Memasang lingkungan dapur (konter, backsplash, props), kucing MEJA, kucing BOLA, penanda peran dan uap panci
// ke scene Level_Playable_UTS. Aman dijalankan ulang: objek hasil sebelumnya diganti.
public static class LevelIntegrationBuilder
{
    const string ScenePath = "Assets/Scenes/Level_Playable_UTS.unity";
    const string EnvName = "Lingkungan_Dapur";

    [MenuItem("Tools/Maze Rivals/Pasang Kucing + Dapur ke Level_Playable_UTS", priority = 32)]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null)
        {
            EditorUtility.DisplayDialog("Integrasi Level", "MejaPivot tidak ditemukan di " + ScenePath, "OK");
            return;
        }
        Transform pivot = pivotGO.transform;

        GameObject old = GameObject.Find(EnvName);
        if (old != null) Object.DestroyImmediate(old);

        ShowcaseSceneBuilder.BuildKitchenEnv(pivot, EnvName);

        // kucing meja (membuat juga alas konter bila withPerch=true; di sini ubin konter sudah jadi alasnya)
        TableCatPresenter table = CatStageBuilder.InstallCat(pivot, false, false);
        if (table == null) return;
        TableCatPresenter ball = CatStageBuilder.InstallCat(pivot, false, true);
        if (ball == null) return;

        ApplyCartoonLighting(pivot, EnvName, table.transform, ball.transform);
        foreach (Transform root in new[] { GameObject.Find(EnvName).transform, table.transform, ball.transform, pivot })
            ApplyToon(root);
        BoardStyleBuilder.Apply(pivot);
        OilBlobBuilder.Apply(pivot);
        GlueBlobBuilder.Apply(pivot);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = table.gameObject;
        Debug.Log("Level_Playable_UTS: lingkungan dapur, KucingMeja dan KucingBola dipasang dan scene disimpan. Tekan Play.");
    }

    // Tampilan kartun: tanpa shadow dinamis, ambient datar, dan bayangan bulat lembut sebagai penanda kedalaman.
    static void ApplyCartoonLighting(Transform pivot, string envName, params Transform[] cats)
    {
        foreach (Light l in Object.FindObjectsOfType<Light>())
            if (l.type == LightType.Directional)
            {
                l.shadows = LightShadows.None;
                l.intensity = 0.65f;
            }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);

        float counterY = pivot.position.y - 0.3f;

        // bola dibuat saat Play: pasang spawner bayangan di pivot meja
        var sp = pivot.GetComponent<BallBlobShadowSpawner>();
        if (sp == null) sp = pivot.gameObject.AddComponent<BallBlobShadowSpawner>();
        sp.surface = pivot;

        // kucing di atas konter
        foreach (Transform c in cats)
        {
            var bs = c.GetComponent<BlobShadow>() ?? c.gameObject.AddComponent<BlobShadow>();
            bs.surface = null;
            bs.worldY = counterY;
            bs.size = 8f;
            bs.maxHeight = 3f;
            bs.color = new Color(0.04f, 0.06f, 0.16f, 0.6f);
        }

        // props besar di konter (bukan ubin/dinding/rak)
        GameObject env = GameObject.Find(envName);
        if (env == null) return;
        foreach (Transform t in env.transform)
        {
            string n = t.name;
            if (n.Contains("ktr_env_") || n.StartsWith("Dinding") || n.StartsWith("Jendela") || n.StartsWith("Rak_") || n.StartsWith("Lampu") || n.StartsWith("Konter")) continue;
            if (n.Contains("rak_") || n.Contains("perkakas")) continue;
            var rends = t.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) continue;
            Bounds bd = rends[0].bounds;
            foreach (Renderer r in rends) bd.Encapsulate(r.bounds);
            if (Mathf.Abs(bd.min.y - counterY) > 0.4f || bd.size.y < 0.4f) continue;
            var bs = t.gameObject.AddComponent<BlobShadow>();
            bs.surface = null;
            bs.worldY = counterY;
            bs.size = Mathf.Max(bd.size.x, bd.size.z) * 1.9f;
            bs.maxHeight = 3f;
            bs.color = new Color(0.04f, 0.06f, 0.16f, 0.6f);
        }
    }

    // Mengganti material Standard (opak) menjadi MazeRivals/ToonLit. Material baru disimpan sebagai aset; aset asli tidak diubah.
    static void ApplyToon(Transform root)
    {
        Shader toon = Shader.Find("MazeRivals/ToonLit");
        if (toon == null) { Debug.LogWarning("Shader MazeRivals/ToonLit tidak ditemukan."); return; }
        const string dir = "Assets/MazeRivals/Materials/Toon";
        if (!AssetDatabase.IsValidFolder("Assets/MazeRivals/Materials")) AssetDatabase.CreateFolder("Assets/MazeRivals", "Materials");
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/MazeRivals/Materials", "Toon");
        var cache = new Dictionary<Material, Material>();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is SpriteRenderer || r is LineRenderer || r is TrailRenderer) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                if (src == null || src.shader == null || src.shader.name != "Standard") continue;
                if (src.HasProperty("_Mode") && src.GetFloat("_Mode") > 0.5f) continue;   // lewati material transparan
                if (!cache.TryGetValue(src, out Material dst))
                {
                    string path = dir + "/Toon_" + src.name.Replace('/', '_') + "_" + ShortGuid(src) + ".mat";
                    dst = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (dst == null)
                    {
                        dst = new Material(toon) { name = "Toon_" + src.name };
                        AssetDatabase.CreateAsset(dst, path);
                    }
                    dst.shader = toon;
                    dst.SetTexture("_MainTex", src.mainTexture);
                    dst.mainTextureScale = src.mainTextureScale;
                    dst.mainTextureOffset = src.mainTextureOffset;
                    dst.SetColor("_Color", src.HasProperty("_Color") ? src.color : Color.white);
                    EditorUtility.SetDirty(dst);
                    cache[src] = dst;
                }
                mats[i] = dst;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
        AssetDatabase.SaveAssets();
    }

    static string ShortGuid(Material m)
    {
        string g = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m));
        return g.Length >= 6 ? g.Substring(0, 6) : "x";
    }
}
