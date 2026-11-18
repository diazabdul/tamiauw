using System.Collections.Generic;
using System.IO;
using MoreMountains.Feedbacks;
using Tamiauw.Reaksi;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Tamiauw.Level3.EditorTools
{
    // Membangun Level 3 "Telenan Pisau" dari Level3TelenanPisauLayout.
    // Hanya bekerja di scene Level 3. Objek dasar (kamera, cahaya, MejaPivot, Tamy, dll.) dibuat sekali bila belum ada;
    // root Arena_TelenanPisau selalu dihapus lalu dibuat ulang (idempoten).
    // Tidak menyentuh file lama: aset lama hanya dibaca/diinstansiasi.
    public static class Level3TelenanPisauBuilder
    {
        // Lokasi mengikuti level lain: scene di Assets/Scenes, data di Config/Level Data, material di MazeRivals/Materials, mesh di Assets/Mesh.
        const string ScenePath = "Assets/Scenes/Level3_TelenanPisau.unity";
        const string DataDir = "Assets/MazeRivals/Config/Level Data";
        const string LayoutPath = DataDir + "/Level3TelenanPisauLayout.asset";
        const string LevelDataPath = DataDir + "/Level3_TelenanPisau.asset";
        const string MatDir = "Assets/MazeRivals/Materials/Level3";
        const string MeshDir = "Assets/Mesh/Level3";

        // Aset lama (hanya dibaca)
        const string BootstrapperPath = "Assets/Scenes/Bootstrapper.unity";
        const string GameConfigPath = "Assets/MazeRivals/Config/GameConfig.asset";
        const string TeksturPapanPath = "Assets/Mesh/KonterDapur/Batch1_Gameplay/ktr_board_talenan.png";
        const string MiauwFbx = "Assets/Mesh/Miauw.fbx";
        const string RootSistem = "Level3_Sistem";
        const string TamyFbx = "Assets/Mesh/Tamy.fbx";
        const string PiringFbx = "Assets/Mesh/Piring.fbx";
        const string IkanFbx = "Assets/Mesh/Ikan.fbx";
        const string TelurFbx = "Assets/Mesh/KonterDapur/Batch3_Dekorasi/ktr_prop_telur.fbx";
        const string KalengFbx = "Assets/Mesh/KonterDapur/Batch1_Gameplay/ktr_bumper_kaleng.fbx";

        public const string RootArena = "Arena_TelenanPisau";

        [MenuItem("Tools/Maze Rivals/Bangun Level 3 Telenan Pisau", priority = 24)]
        static void Bangun()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Level 3", "Hentikan Play Mode dulu.", "OK");
                return;
            }
            if (!PastikanSceneLevel3()) return;

            Scene scene = EditorSceneManager.GetActiveScene();
            Level3TelenanPisauLayout layout = AmbilAtauBuatLayout();

            Transform pivot = SiapkanDasarScene(scene, layout);
            GameObject arena = BangunArena(pivot, layout);
            BangunSistem(scene, pivot, layout);
            SiapkanLevelData(layout);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = arena;
            Debug.Log("[Level 3] Arena Telenan Pisau dibangun ulang di " + ScenePath +
                ". Uji lewat Tools > Maze Rivals > Play Scene > Play Current Scene.");
        }

        // ================================================================
        // Scene
        // ================================================================

        static bool PastikanSceneLevel3()
        {
            Scene aktif = EditorSceneManager.GetActiveScene();
            if (aktif.path == ScenePath) return true;

            if (File.Exists(ScenePath))
            {
                if (!EditorUtility.DisplayDialog("Level 3", "Builder hanya bekerja di scene\n" + ScenePath +
                    "\n\nBuka scene itu sekarang?", "Buka", "Batal")) return false;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return true;
            }

            if (!EditorUtility.DisplayDialog("Level 3", "Scene Level 3 belum ada.\nBuat scene baru di\n" + ScenePath + " ?",
                "Buat", "Batal")) return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            PastikanFolder(Path.GetDirectoryName(ScenePath));
            Scene baru = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(baru, ScenePath);
            return true;
        }

        static GameObject CariRoot(Scene scene, string nama)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == nama) return go;
            return null;
        }

        // Objek di luar arena: dibuat hanya kalau belum ada, supaya penyesuaian manual tidak hilang.
        static Transform SiapkanDasarScene(Scene scene, Level3TelenanPisauLayout layout)
        {
            if (CariRoot(scene, "BootstrapChecker") == null)
            {
                var checker = new GameObject("BootstrapChecker");
                var bc = checker.AddComponent<BootstrapChecker>();
                SetSceneReference(bc, "bootstrapperScene", BootstrapperPath);
            }

            if (CariRoot(scene, "Lingkungan") == null)
            {
                var lingkungan = new GameObject("Lingkungan");

                var cam = new GameObject("Main Camera");
                cam.tag = "MainCamera";
                cam.transform.SetParent(lingkungan.transform, false);
                var camera = cam.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.15f, 0.15f, 0.2f);
                camera.fieldOfView = 45f;
                cam.transform.localPosition = new Vector3(0f, 30f, 18f);
                cam.transform.localRotation = Quaternion.Euler(53f, 180f, 0f);
                cam.AddComponent<AudioListener>();

                var lightGo = new GameObject("Directional Light");
                lightGo.transform.SetParent(lingkungan.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.shadows = LightShadows.Soft;
                lightGo.transform.position = new Vector3(0f, 20f, 0f);
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

                GameObject lantai = Prim(PrimitiveType.Plane, "Lantai", lingkungan.transform, Vector3.zero, Vector3.zero,
                    new Vector3(8f, 1f, 6f), Mat("Lantai", new Color(0.76f, 0.7f, 0.6f)));
                lantai.transform.localPosition = Vector3.zero;
            }

            GameObject pivotGo = CariRoot(scene, "MejaPivot");
            if (pivotGo == null)
            {
                pivotGo = new GameObject("MejaPivot");
                pivotGo.transform.position = new Vector3(0f, 6f, 0f);
                var rb = pivotGo.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                var tableCtrl = pivotGo.AddComponent<TableController>();
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfigPath);
                SetSerialized(tableCtrl, "config", config);
            }

            // TableSurface selalu disetel ulang dari layout (kotak papan + gagang).
            var surface = pivotGo.GetComponent<TableSurface>();
            if (surface == null) surface = pivotGo.AddComponent<TableSurface>();
            surface.surfaceHeight = 0f;
            surface.center = (layout.BatasMin + layout.BatasMax) * 0.5f;
            surface.size = layout.BatasMax - layout.BatasMin;
            EditorUtility.SetDirty(surface);

            var batas = pivotGo.GetComponent<BatasPapanTelenan>();
            if (batas == null) batas = pivotGo.AddComponent<BatasPapanTelenan>();
            SetSerialized(batas, "layout", layout);
            SetSerialized(batas, "surface", surface);

            // Kaki meja Level 1 (berikut bingkainya) diam dan tertembus papan yang lebih besar saat miring.
            // Diganti penyangga tengah dengan sendi bola tepat di bawah titik putar papan.
            GameObject kakiLama = CariRoot(scene, "Meja_Kaki");
            if (kakiLama != null) Object.DestroyImmediate(kakiLama);
            GameObject penyanggaLama = CariRoot(scene, "Penyangga");
            if (penyanggaLama != null) Object.DestroyImmediate(penyanggaLama);
            BangunPenyangga(pivotGo.transform, layout);

            if (CariRoot(scene, "Tamy") == null)
            {
                var tamyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TamyFbx);
                if (tamyPrefab != null)
                {
                    // Sama seperti Level 1.
                    var tamy = (GameObject)PrefabUtility.InstantiatePrefab(tamyPrefab);
                    tamy.name = "Tamy";
                    tamy.transform.position = new Vector3(-16.3f, 0f, 0f);
                    tamy.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    tamy.transform.localScale = Vector3.one * 5.45f;
                    HapusCollider(tamy);
                }
            }

            if (CariRoot(scene, "Zona_Jatuh") == null)
            {
                var jatuh = new GameObject("Zona_Jatuh");
                jatuh.transform.position = new Vector3(0f, 3f, 0f);
                var col = jatuh.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(80f, 1f, 60f);
                jatuh.AddComponent<FallZone>();
            }

            return pivotGo.transform;
        }

        // Penyangga diam: alas, tiang, dan sendi bola. Sendi menyentuh sisi bawah papan saat datar; karena
        // pusatnya tepat di bawah titik putar, papan yang miring hanya bergeser beberapa cm di sekitarnya
        // (tersembunyi di dalam papan), tidak pernah menembus penyangga.
        static void BangunPenyangga(Transform pivot, Level3TelenanPisauLayout layout)
        {
            const float radiusSendi = 0.45f;
            const float radiusTiang = 0.28f;
            float bawahPapan = pivot.position.y - layout.tebalPapan;
            float ySendi = bawahPapan - radiusSendi;

            var root = new GameObject("Penyangga");
            root.transform.position = new Vector3(pivot.position.x, 0f, pivot.position.z);
            Material logam = Mat("Penyangga", new Color(0.32f, 0.3f, 0.3f), 0.6f, 0.55f);
            Material kayu = Mat("Penyangga_Alas", new Color(0.42f, 0.27f, 0.15f), 0f, 0.3f);

            Prim(PrimitiveType.Cylinder, "Alas", root.transform, new Vector3(0f, 0.08f, 0f), Vector3.zero,
                new Vector3(3.2f, 0.08f, 3.2f), kayu);
            Prim(PrimitiveType.Cylinder, "Tiang", root.transform, new Vector3(0f, ySendi * 0.5f, 0f), Vector3.zero,
                new Vector3(radiusTiang * 2f, ySendi * 0.5f, radiusTiang * 2f), logam);
            Prim(PrimitiveType.Sphere, "Sendi", root.transform, new Vector3(0f, ySendi, 0f), Vector3.zero,
                Vector3.one * radiusSendi * 2f, logam);
        }

        // ================================================================
        // Arena
        // ================================================================

        static GameObject BangunArena(Transform pivot, Level3TelenanPisauLayout layout)
        {
            Transform lama = pivot.Find(RootArena);
            if (lama != null) Object.DestroyImmediate(lama.gameObject);

            var root = new GameObject(RootArena);
            root.transform.SetParent(pivot, false);

            BangunPapan(root.transform, layout);
            BangunBibir(root.transform, layout);
            BangunPenandaTepiTerbuka(root.transform, layout);
            BangunLubang(root.transform, layout);
            BangunPagar(root.transform, layout);
            BangunStart(root.transform, layout);
            BangunFinish(root.transform, layout);

            Transform elemen = Anak(root.transform, "Elemen", Vector3.zero);
            BangunBantalanCepat(elemen, layout);
            BangunPisauCacah(elemen, layout);
            BangunGenangan(elemen, layout.kecap, layout.kecapPengaliDrag, layout.kecapKontrol, SfxId.ZoneSticky);
            BangunGenangan(elemen, layout.minyak, layout.minyakPengaliDrag, layout.minyakKontrol, SfxId.ZoneSlippery);
            BangunTelur(elemen, layout);
            BangunKaleng(elemen, layout);
            BangunPenggiling(elemen, layout);

            return root;
        }

        // ---------------- Papan ----------------

        static void BangunPapan(Transform root, Level3TelenanPisauLayout layout)
        {
            Mesh mesh = SimpanMesh("Papan_TelenanPisau", BuatMeshPapan(layout));

            Transform papan = Anak(root, "Papan", Vector3.zero);
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(papan, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;

            Material mat = layout.teksturPapan != null
                ? Mat("Papan_Kayu", Color.white, 0f, 0.25f, null, layout.teksturPapan)
                : Mat("Papan_Kayu", layout.warnaPapan, 0f, 0.25f);
            visual.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // Garis luar papan + gagang (CCW di bidang x-z).
        static List<Vector2> GarisLuarPapan(Level3TelenanPisauLayout l)
        {
            const int SegSudut = 8;
            var pts = new List<Vector2>();
            Vector2 min = l.PapanMin, max = l.PapanMax;
            float r = l.radiusSudutPapan;
            float rg = Mathf.Min(l.radiusSudutGagang, (l.gagangMax.y - l.gagangMin.y) * 0.5f);

            Busur(pts, new Vector2(min.x + r, min.y + r), r, 180f, 270f, SegSudut);
            Busur(pts, new Vector2(max.x - r, min.y + r), r, 270f, 360f, SegSudut);
            pts.Add(new Vector2(max.x, l.gagangMin.y));
            Busur(pts, new Vector2(l.gagangMax.x - rg, l.gagangMin.y + rg), rg, 270f, 360f, SegSudut);
            Busur(pts, new Vector2(l.gagangMax.x - rg, l.gagangMax.y - rg), rg, 0f, 90f, SegSudut);
            pts.Add(new Vector2(max.x, l.gagangMax.y));
            Busur(pts, new Vector2(max.x - r, max.y - r), r, 0f, 90f, SegSudut);
            Busur(pts, new Vector2(min.x + r, max.y - r), r, 90f, 180f, SegSudut);
            return pts;
        }

        static void Busur(List<Vector2> pts, Vector2 pusat, float r, float dari, float ke, int seg)
        {
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(dari, ke, i / (float)seg) * Mathf.Deg2Rad;
                pts.Add(pusat + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }

        static List<Vector2> Lingkaran(Vector2 pusat, float r, int seg, bool searahJarum)
        {
            var pts = new List<Vector2>(seg);
            for (int i = 0; i < seg; i++)
            {
                float a = (searahJarum ? -i : i) * Mathf.PI * 2f / seg;
                pts.Add(pusat + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return pts;
        }

        // Papan diekstrusi dengan lubang tembus. Permukaan atas di y = 0.
        static Mesh BuatMeshPapan(Level3TelenanPisauLayout l)
        {
            List<Vector2> luar = GarisLuarPapan(l);
            var lubang = new List<List<Vector2>>();
            foreach (Vector2 p in l.lubangRemah) lubang.Add(Lingkaran(p, l.radiusLubangRemah, 32, true));
            lubang.Add(Lingkaran(l.lubangGantungan, l.radiusLubangGantungan, 32, true));

            var titik = new List<Vector2>();
            var tris = new List<int>();
            if (!PoligonTriangulasi.Triangulasi(luar, lubang, titik, tris))
                Debug.LogError("[Level 3] Triangulasi papan gagal; periksa koordinat lubang.");

            float tebal = l.tebalPapan;
            Vector2 bMin = l.BatasMin, bMax = l.BatasMax;

            // UV atas mengikuti area permukaan pada tekstur talenan (baris atas gambar), sisi memakai pita bawah.
            Vector2 UvAtas(Vector2 p) => new Vector2(
                Mathf.Lerp(0.012f, 0.988f, Mathf.InverseLerp(bMin.x, bMax.x, p.x)),
                Mathf.Lerp(0.295f, 0.985f, Mathf.InverseLerp(bMin.y, bMax.y, p.y)));

            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var idx = new List<int>();

            // Atas
            int basis = v.Count;
            foreach (Vector2 p in titik) { v.Add(new Vector3(p.x, 0f, p.y)); uv.Add(UvAtas(p)); }
            for (int i = 0; i < tris.Count; i += 3) { idx.Add(basis + tris[i]); idx.Add(basis + tris[i + 2]); idx.Add(basis + tris[i + 1]); }

            // Bawah
            basis = v.Count;
            foreach (Vector2 p in titik) { v.Add(new Vector3(p.x, -tebal, p.y)); uv.Add(UvAtas(p)); }
            for (int i = 0; i < tris.Count; i += 3) { idx.Add(basis + tris[i]); idx.Add(basis + tris[i + 1]); idx.Add(basis + tris[i + 2]); }

            // Sisi: luar CCW, lubang CW -> normal selalu menjauhi kayu.
            var loops = new List<List<Vector2>>();
            var luarCcw = new List<Vector2>(luar);
            if (PoligonTriangulasi.Luas(luarCcw) < 0f) luarCcw.Reverse();
            loops.Add(luarCcw);
            loops.AddRange(lubang);

            foreach (var loop in loops)
            {
                for (int i = 0; i < loop.Count; i++)
                {
                    Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                    basis = v.Count;
                    v.Add(new Vector3(a.x, 0f, a.y));
                    v.Add(new Vector3(b.x, 0f, b.y));
                    v.Add(new Vector3(b.x, -tebal, b.y));
                    v.Add(new Vector3(a.x, -tebal, a.y));
                    uv.Add(new Vector2(0.05f, 0.26f));
                    uv.Add(new Vector2(0.95f, 0.26f));
                    uv.Add(new Vector2(0.95f, 0.025f));
                    uv.Add(new Vector2(0.05f, 0.025f));
                    idx.Add(basis); idx.Add(basis + 1); idx.Add(basis + 2);
                    idx.Add(basis); idx.Add(basis + 2); idx.Add(basis + 3);
                }
            }

            var mesh = new Mesh { name = "Papan_TelenanPisau" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------- Bibir tepi ----------------

        static void BangunBibir(Transform root, Level3TelenanPisauLayout l)
        {
            Transform bibir = Anak(root, "Bibir", Vector3.zero);
            Material mat = Mat("Bibir", l.warnaBibir, 0f, 0.3f);
            float sx = l.setengahBibir.x, sz = l.setengahBibir.y, r = l.radiusSudutBibir;
            int n = 0;

            void Seg(Vector2 a, Vector2 b, float tambahan)
            {
                if ((b - a).magnitude < 0.01f) return;
                SegmenDinding(bibir, "Bibir_" + (n++).ToString("00"), a, b, l.lebarBibir, l.tinggiBibir, tambahan, mat);
            }

            // Lurus (dengan dua bukaan)
            Seg(new Vector2(-sx + r, -sz), new Vector2(sx - r, -sz), 0f);
            Seg(new Vector2(-sx + r, sz), new Vector2(Mathf.Max(-sx + r, l.bukaanTepiX.x), sz), 0f);
            Seg(new Vector2(Mathf.Min(sx - r, l.bukaanTepiX.y), sz), new Vector2(sx - r, sz), 0f);
            Seg(new Vector2(-sx, -sz + r), new Vector2(-sx, sz - r), 0f);
            Seg(new Vector2(sx, -sz + r), new Vector2(sx, Mathf.Max(-sz + r, l.bukaanGagangZ.x)), 0f);
            Seg(new Vector2(sx, Mathf.Min(sz - r, l.bukaanGagangZ.y)), new Vector2(sx, sz - r), 0f);

            // Sudut membulat: beberapa segmen pendek yang sedikit tumpang tindih.
            var pusat = new[] { new Vector2(sx - r, -sz + r), new Vector2(sx - r, sz - r), new Vector2(-sx + r, sz - r), new Vector2(-sx + r, -sz + r) };
            var awal = new[] { 270f, 0f, 90f, 180f };
            for (int c = 0; c < 4; c++)
            {
                var pts = new List<Vector2>();
                Busur(pts, pusat[c], r, awal[c], awal[c] + 90f, 6);
                for (int i = 0; i < pts.Count - 1; i++) Seg(pts[i], pts[i + 1], 0.04f);
            }
        }

        // Kotak dinding (visual + TableWall) dari titik a ke b di bidang papan.
        static GameObject SegmenDinding(Transform parent, string nama, Vector2 a, Vector2 b, float lebar, float tinggi, float tambahan, Material mat)
        {
            Vector2 d = b - a;
            Vector2 m = (a + b) * 0.5f;
            float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            GameObject go = Prim(PrimitiveType.Cube, nama, parent, new Vector3(m.x, tinggi * 0.5f, m.y),
                new Vector3(0f, yaw, 0f), new Vector3(d.magnitude + tambahan, tinggi, lebar), mat, true);
            go.AddComponent<TableWall>();
            return go;
        }

        static void BangunPenandaTepiTerbuka(Transform root, Level3TelenanPisauLayout l)
        {
            Transform penanda = Anak(root, "Penanda_TepiTerbuka", Vector3.zero);
            Material merah = Mat("Garis_Merah", new Color(0.86f, 0.12f, 0.12f));
            Material putih = Mat("Garis_Putih", new Color(0.96f, 0.96f, 0.96f));

            float x0 = l.bukaanTepiX.x, x1 = l.bukaanTepiX.y;
            int jumlah = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 0.45f));
            float panjang = (x1 - x0) / jumlah;
            for (int i = 0; i < jumlah; i++)
            {
                float x = x0 + panjang * (i + 0.5f);
                Prim(PrimitiveType.Cube, "Garis_" + i, penanda, new Vector3(x, 0.006f, l.setengahBibir.y), Vector3.zero,
                    new Vector3(panjang, 0.012f, 0.18f), i % 2 == 0 ? merah : putih);
            }
        }

        static void BangunLubang(Transform root, Level3TelenanPisauLayout l)
        {
            Transform lubang = Anak(root, "Lubang", Vector3.zero);
            for (int i = 0; i < l.lubangRemah.Length; i++)
                Lubang(lubang, "Lubang_Remah_" + (i + 1), l.lubangRemah[i], l.radiusLubangRemah);
            Lubang(lubang, "Lubang_Gantungan", l.lubangGantungan, l.radiusLubangGantungan);
        }

        static void Lubang(Transform parent, string nama, Vector2 p, float r)
        {
            Transform t = Anak(parent, nama, new Vector3(p.x, 0f, p.y));
            t.gameObject.AddComponent<TableHole>().radius = r;
        }

        // ---------------- Pagar ----------------

        static void BangunPagar(Transform root, Level3TelenanPisauLayout l)
        {
            Transform pagarRoot = Anak(root, "Pagar", Vector3.zero);
            Material mentimun = Mat("Mentimun", l.warnaMentimun, 0f, 0.45f);
            Material wortel = Mat("Wortel", l.warnaWortel, 0f, 0.35f);
            Material daun = Mat("Daun", new Color(0.3f, 0.62f, 0.2f), 0f, 0.3f);
            Material baja = Mat("Baja", new Color(0.78f, 0.8f, 0.83f), 0.85f, 0.75f);
            Material kayuGelap = Mat("Kayu_Gelap", new Color(0.33f, 0.2f, 0.11f), 0f, 0.3f);
            Mesh kerucut = SimpanMesh("Kerucut_Wortel", BuatMeshKerucut(l.radiusWortelUjung / l.radiusWortelPangkal, 20));

            foreach (PagarItem p in l.pagar)
            {
                float panjang = p.xMax - p.xMin;
                if (panjang <= 0.01f) continue;
                Transform item = Anak(pagarRoot, "Pagar_" + p.nama, new Vector3((p.xMin + p.xMax) * 0.5f, 0f, p.z));
                Transform visual = Anak(item, "Visual", Vector3.zero);
                float lebarPenghalang;

                switch (p.jenis)
                {
                    case JenisPagar.Mentimun:
                    {
                        float r = l.radiusMentimun;
                        Prim(PrimitiveType.Capsule, "Mentimun", visual, new Vector3(0f, r, 0f), new Vector3(0f, 0f, 90f),
                            new Vector3(r * 2f, panjang * 0.5f, r * 2f), mentimun);
                        lebarPenghalang = r * 2f;
                        break;
                    }
                    case JenisPagar.Wortel:
                    {
                        float r = l.radiusWortelPangkal;
                        GameObject w = new GameObject("Wortel");
                        w.transform.SetParent(visual, false);
                        w.transform.localPosition = new Vector3(0f, r, 0f);
                        w.transform.localScale = new Vector3(panjang, r, r);
                        w.AddComponent<MeshFilter>().sharedMesh = kerucut;
                        w.AddComponent<MeshRenderer>().sharedMaterial = wortel;
                        // Daun di ujung tebal (+X).
                        float ujung = panjang * 0.5f;
                        Prim(PrimitiveType.Capsule, "Daun_1", visual, new Vector3(ujung + 0.12f, r + 0.12f, 0f), new Vector3(0f, 0f, -55f), new Vector3(0.09f, 0.3f, 0.09f), daun);
                        Prim(PrimitiveType.Capsule, "Daun_2", visual, new Vector3(ujung + 0.08f, r + 0.15f, 0.12f), new Vector3(30f, 0f, -35f), new Vector3(0.08f, 0.26f, 0.08f), daun);
                        Prim(PrimitiveType.Capsule, "Daun_3", visual, new Vector3(ujung + 0.08f, r + 0.15f, -0.12f), new Vector3(-30f, 0f, -35f), new Vector3(0.08f, 0.26f, 0.08f), daun);
                        lebarPenghalang = r * 2f;
                        break;
                    }
                    default:
                    {
                        float gagang = Mathf.Min(l.panjangGagangPisauDapur, panjang * 0.5f);
                        float bilah = panjang - gagang;
                        float h = l.tinggiBilahPisauDapur;
                        Prim(PrimitiveType.Cube, "Bilah", visual, new Vector3(-panjang * 0.5f + bilah * 0.5f, h * 0.5f, 0f), Vector3.zero,
                            new Vector3(bilah, h, l.tebalBilahPisauDapur), baja);
                        Prim(PrimitiveType.Cube, "Gagang", visual, new Vector3(panjang * 0.5f - gagang * 0.5f, 0.13f, 0f), Vector3.zero,
                            new Vector3(gagang, 0.24f, 0.22f), kayuGelap);
                        lebarPenghalang = 0.2f;
                        break;
                    }
                }

                // Penghalang untuk fisika 2D bola (terpisah dari visual agar FBX bisa menggantikan visual).
                Transform penghalang = Anak(item, "Penghalang", Vector3.zero);
                var box = penghalang.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(panjang, l.tinggiPenghalangPagar, lebarPenghalang);
                box.center = new Vector3(0f, l.tinggiPenghalangPagar * 0.5f, 0f);
                penghalang.gameObject.AddComponent<TableWall>();
            }
        }

        // ---------------- Start & Finish ----------------

        static void BangunStart(Transform root, Level3TelenanPisauLayout l)
        {
            Transform start = Anak(root, "Start", new Vector3(l.start.x, 0f, l.start.y));
            Prim(PrimitiveType.Cylinder, "Cakram", start, new Vector3(0f, 0.006f, 0f), Vector3.zero,
                new Vector3(l.radiusStart * 2f, 0.006f, l.radiusStart * 2f), Mat("Start", new Color(0.3f, 0.8f, 0.38f), 0f, 0.4f));
            // Dibaca Play Current Scene sebagai posisi spawn bola.
            Anak(root, "BallStart", new Vector3(l.start.x, 0f, l.start.y));
        }

        static void BangunFinish(Transform root, Level3TelenanPisauLayout l)
        {
            Transform finish = Anak(root, "Zona_Finish", new Vector3(l.finish.x, 0f, l.finish.y));
            var col = finish.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(l.sisiTriggerFinish, 1f, l.sisiTriggerFinish);
            col.center = new Vector3(0f, 0.5f, 0f);
            finish.gameObject.AddComponent<FinishZone>();

            Transform visual = Anak(finish, "Visual", Vector3.zero);
            float tinggiPiring = 0.08f;
            GameObject piring = PasangFbx(PiringFbx, visual, "Piring", Vector3.zero, 0f, l.radiusPiring * 2f, out Vector3 ukuranPiring);
            if (piring != null) tinggiPiring = ukuranPiring.y;
            else Prim(PrimitiveType.Cylinder, "Piring", visual, new Vector3(0f, 0.04f, 0f), Vector3.zero,
                new Vector3(l.radiusPiring * 2f, 0.04f, l.radiusPiring * 2f), Mat("Piring", new Color(0.95f, 0.95f, 0.93f), 0f, 0.7f));

            GameObject ikan = PasangFbx(IkanFbx, visual, "Ikan", new Vector3(0f, tinggiPiring, 0f), 30f, 1.1f, out _);
            if (ikan == null)
                Prim(PrimitiveType.Capsule, "Ikan", visual, new Vector3(0f, tinggiPiring + 0.15f, 0f), new Vector3(0f, 30f, 90f),
                    new Vector3(0.3f, 0.5f, 0.2f), Mat("Ikan", new Color(0.55f, 0.65f, 0.75f), 0.3f, 0.6f));

            // Cincin glow (berdenyut di tahap mekanik).
            Mesh cincin = SimpanMesh("Cincin_Finish", BuatMeshCincin(l.radiusDalamCincin, l.radiusLuarCincin, 48));
            var ring = new GameObject("Cincin_Glow");
            ring.transform.SetParent(finish, false);
            ring.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            ring.AddComponent<MeshFilter>().sharedMesh = cincin;
            ring.AddComponent<MeshRenderer>().sharedMaterial = Mat("Cincin_Finish", l.warnaCincin, 0f, 0.5f, l.warnaCincin * 1.5f);

            // Sachet makanan kucing (dekorasi di atas papan, ikut miring).
            Prim(PrimitiveType.Cube, "Sachet", root, l.posisiSachet, new Vector3(-12f, 25f, 0f),
                new Vector3(0.8f, 1.6f, 0.1f), Mat("Sachet", new Color(0.95f, 0.45f, 0.38f), 0.2f, 0.6f));
        }

        // ---------------- Elemen + mekanik ----------------

        static void BangunBantalanCepat(Transform parent, Level3TelenanPisauLayout l)
        {
            Transform b = Anak(parent, "BantalanCepat", new Vector3(l.pusatBantalan.x, 0f, l.pusatBantalan.y));
            Transform visual = Anak(b, "Visual", Vector3.zero);
            Prim(PrimitiveType.Cube, "Alas", visual, new Vector3(0f, 0.01f, 0f), Vector3.zero,
                new Vector3(l.ukuranBantalan.x, 0.02f, l.ukuranBantalan.y), Mat("Bantalan", new Color(1f, 0.78f, 0.2f), 0f, 0.4f));

            // Tiga panah "<" menunjuk ke -X; masing-masing satu objek agar bisa dianimasikan.
            Material panah = Mat("Bantalan_Panah", new Color(0.45f, 0.22f, 0.05f));
            var daftarPanah = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                Transform satu = Anak(visual, "Panah_" + i, new Vector3((i - 1) * 0.55f, 0f, 0f));
                Vector2 ujung = new Vector2(-0.25f, 0f);
                Batang(satu, "a", ujung, new Vector2(0.15f, 0.45f), 0.1f, 0.03f, panah);
                Batang(satu, "b", ujung, new Vector2(0.15f, -0.45f), 0.1f, 0.03f, panah);
                daftarPanah[i] = satu;
            }

            var c = b.gameObject.AddComponent<BantalanCepat>();
            c.ukuran = l.ukuranBantalan;
            c.arah = new Vector2(-1f, 0f);
            c.kecepatanMin = l.bantalanKecepatanMin;
            c.panah = daftarPanah;
            c.jarakPanah = 0.55f;
        }

        static void BangunPisauCacah(Transform parent, Level3TelenanPisauLayout l)
        {
            Material baja = Mat("Baja", new Color(0.78f, 0.8f, 0.83f), 0.85f, 0.75f);
            Material kayuGelap = Mat("Kayu_Gelap", new Color(0.33f, 0.2f, 0.11f), 0f, 0.3f);
            Material peringatan = Mat("Peringatan_Merah", new Color(0.9f, 0.1f, 0.1f), 0f, 0.2f, new Color(0.8f, 0.05f, 0.05f));
            Vector3 u = l.ukuranBilahCacah;

            for (int i = 0; i < l.xPisauCacah.Length; i++)
            {
                Transform pisau = Anak(parent, "PisauCacah_" + (i + 1), new Vector3(l.xPisauCacah[i], 0f, l.zPisauCacah));

                // Bilah: titik pivot di sisi bawah, digerakkan naik-turun oleh PisauCacah.
                Transform bilah = Anak(pisau, "Bilah", new Vector3(0f, l.yBawahBilahAtas, 0f));
                Transform visual = Anak(bilah, "Visual", Vector3.zero);
                Prim(PrimitiveType.Cube, "Bilah", visual, new Vector3(0f, u.y * 0.5f, 0f), Vector3.zero, u, baja);
                Prim(PrimitiveType.Cube, "Gagang", visual, new Vector3(0f, u.y - 0.25f, u.z * 0.5f + 0.65f), Vector3.zero,
                    new Vector3(0.22f, 0.3f, 1.3f), kayuGelap);

                GameObject decal = Prim(PrimitiveType.Cube, "Peringatan", pisau, new Vector3(0f, 0.008f, 0f), Vector3.zero,
                    new Vector3(l.ukuranDecalPeringatan.x, 0.006f, l.ukuranDecalPeringatan.y), peringatan);
                decal.SetActive(false);

                var c = pisau.gameObject.AddComponent<PisauCacah>();
                c.bilah = bilah;
                c.peringatan = decal;
                c.periode = l.pisauPeriode;
                c.offset = i * l.pisauSelisih;
                c.yAtas = l.yBawahBilahAtas;
                c.ukuranBilah = new Vector2(u.x, u.z);

                // Getar papan saat bilah menghantam: Feel, lewat kanal shaker meja yang sudah ada (GameFeedbacks).
                MMF_Player getar = BuatGetarPapan(pisau, "Getar_Hantam");
                UnityEventTools.AddPersistentListener(c.onHantam, new UnityAction(getar.PlayFeedbacks));
            }
        }

        // MMF_RotationShake tanpa TargetShaker = disiarkan ke kanal 0, yang didengar MMRotationShaker milik
        // TableShakeSource di GameFeedbacks (Bootstrapper). Tidak membuat TableShakeSource kedua.
        static MMF_Player BuatGetarPapan(Transform parent, string nama)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(parent, false);
            var player = go.AddComponent<MMF_Player>();
            var f = (MMF_RotationShake)player.AddFeedback(typeof(MMF_RotationShake));
            f.ChannelMode = MMChannelModes.Int;
            f.Channel = 0;
            f.Duration = 0.18f;
            f.ShakeRange = 0.8f;
            f.ShakeSpeed = 45f;
            f.ShakeMainDirection = new Vector3(1f, 0f, 1f);
            f.UseAttenuation = true;
            f.AttenuationCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            return player;
        }

        static void BangunGenangan(Transform parent, GenanganItem g, float pengaliDrag, float kontrol, SfxId suara)
        {
            Transform t = Anak(parent, "Genangan_" + g.nama, new Vector3(g.pusat.x, 0f, g.pusat.y));
            Prim(PrimitiveType.Cylinder, "Visual", t, new Vector3(0f, 0.005f, 0f), Vector3.zero,
                new Vector3(g.rx * 2f, 0.003f, g.rz * 2f), Mat("Genangan_" + g.nama, g.warna, 0f, 0.9f));

            var z = t.gameObject.AddComponent<ZonaGenangan>();
            z.radius = new Vector2(g.rx, g.rz);
            z.pengaliDrag = pengaliDrag;
            z.kontrolPemain = kontrol;
            z.suaraMasuk = suara;
        }

        static void BangunTelur(Transform parent, Level3TelenanPisauLayout l)
        {
            Transform telur = Anak(parent, "Telur", new Vector3(l.telur.x, 0f, l.telur.y));
            Transform utuh = Anak(telur, "Utuh", Vector3.zero);
            if (PasangFbx(TelurFbx, utuh, "Visual", Vector3.zero, 0f, l.radiusTelur * 2f, out _) == null)
                Prim(PrimitiveType.Sphere, "Visual", utuh, new Vector3(0f, l.radiusTelur * 1.3f, 0f), Vector3.zero,
                    new Vector3(l.radiusTelur * 2f, l.radiusTelur * 2.6f, l.radiusTelur * 2f), Mat("Cangkang_Telur", new Color(0.97f, 0.93f, 0.85f), 0f, 0.5f));

            // Muncul setelah telur pecah: kuning telur licin + pecahan cangkang.
            Transform pecah = Anak(telur, "Pecah", Vector3.zero);
            Prim(PrimitiveType.Cylinder, "Putih", pecah, new Vector3(0f, 0.004f, 0f), Vector3.zero,
                new Vector3(l.radiusKuningTelur.x * 2.5f, 0.003f, l.radiusKuningTelur.y * 2.5f), Mat("Putih_Telur", new Color(0.97f, 0.97f, 0.94f), 0f, 0.9f));
            Prim(PrimitiveType.Cylinder, "Kuning", pecah, new Vector3(0f, 0.007f, 0f), Vector3.zero,
                new Vector3(l.radiusKuningTelur.x * 2f, 0.004f, l.radiusKuningTelur.y * 2f), Mat("Kuning_Telur", new Color(1f, 0.78f, 0.12f), 0f, 0.9f));

            Material cangkang = Mat("Cangkang_Telur", new Color(0.97f, 0.93f, 0.85f), 0f, 0.5f);
            var pecahan = new[] { new Vector3(0.55f, 0f, 0.3f), new Vector3(-0.4f, 0f, 0.5f), new Vector3(0.2f, 0f, -0.6f),
                                  new Vector3(-0.65f, 0f, -0.2f), new Vector3(0.75f, 0f, -0.35f) };
            for (int i = 0; i < pecahan.Length; i++)
                Prim(PrimitiveType.Cube, "Cangkang_" + i, pecah, pecahan[i] + new Vector3(0f, 0.04f, 0f), new Vector3(15f * i, 37f * i, 20f),
                    new Vector3(0.16f, 0.05f, 0.11f), cangkang);

            var kuning = pecah.gameObject.AddComponent<ZonaGenangan>();
            kuning.radius = l.radiusKuningTelur;
            kuning.pengaliDrag = l.minyakPengaliDrag;
            kuning.kontrolPemain = l.minyakKontrol;
            kuning.suaraMasuk = SfxId.ZoneSlippery;
            pecah.gameObject.SetActive(false);

            var c = telur.gameObject.AddComponent<TelurPecah>();
            c.utuh = utuh.gameObject;
            c.pecah = pecah.gameObject;
            c.radius = l.radiusTelur;
        }

        static void BangunKaleng(Transform parent, Level3TelenanPisauLayout l)
        {
            for (int i = 0; i < l.kaleng.Length; i++)
            {
                Transform k = Anak(parent, "Kaleng_" + (i + 1), new Vector3(l.kaleng[i].x, 0f, l.kaleng[i].y));
                if (PasangFbx(KalengFbx, k, "Visual", Vector3.zero, 0f, l.radiusKaleng * 2f, out _) == null)
                    Prim(PrimitiveType.Cylinder, "Visual", k, new Vector3(0f, l.tinggiKaleng * 0.5f, 0f), Vector3.zero,
                        new Vector3(l.radiusKaleng * 2f, l.tinggiKaleng * 0.5f, l.radiusKaleng * 2f), Mat("Kaleng", new Color(0.7f, 0.74f, 0.8f), 0.7f, 0.6f));

                var c = k.gameObject.AddComponent<KalengGeser>();
                c.layout = l;
                c.radius = l.radiusKaleng;
                c.massa = l.kalengMassa;
                c.pantulan = l.kalengPantulan;
                c.sudutMinGeser = l.kalengSudutMinGeser;
            }
        }

        static void BangunPenggiling(Transform parent, Level3TelenanPisauLayout l)
        {
            Transform p = Anak(parent, "Penggiling", new Vector3(l.xPenggiling, 0f, l.zAwalPenggiling));
            // Badan berputar mengelilingi sumbu X saat menggelinding.
            Transform badan = Anak(p, "Badan", new Vector3(0f, l.radiusPenggiling, 0f));
            float r = l.radiusPenggiling, L = l.panjangBadanPenggiling, g = l.panjangGagangPenggiling;
            Prim(PrimitiveType.Cylinder, "Silinder", badan, Vector3.zero, new Vector3(0f, 0f, 90f),
                new Vector3(r * 2f, L * 0.5f, r * 2f), Mat("Penggiling", new Color(0.88f, 0.74f, 0.52f), 0f, 0.35f));
            Material gagang = Mat("Penggiling_Gagang", new Color(0.62f, 0.42f, 0.24f), 0f, 0.35f);
            Prim(PrimitiveType.Cylinder, "Gagang_Kanan", badan, new Vector3(L * 0.5f + g * 0.5f, 0f, 0f), new Vector3(0f, 0f, 90f),
                new Vector3(0.24f, g * 0.5f, 0.24f), gagang);
            Prim(PrimitiveType.Cylinder, "Gagang_Kiri", badan, new Vector3(-L * 0.5f - g * 0.5f, 0f, 0f), new Vector3(0f, 0f, 90f),
                new Vector3(0.24f, g * 0.5f, 0.24f), gagang);

            var c = p.gameObject.AddComponent<PenggilingAdonan>();
            c.badan = badan;
            c.radius = r;
            c.panjangTotal = L + g * 2f;
            c.batasZ = l.batasZPenggiling;
            c.massa = l.penggilingMassa;
            c.pantulan = 0.1f;
        }

        // ---------------- Sistem Level 3 + Miauw ----------------

        // Dibuat ulang setiap kali builder dijalankan (objek milik Level 3 saja, di luar MejaPivot).
        static void BangunSistem(Scene scene, Transform pivot, Level3TelenanPisauLayout layout)
        {
            GameObject lama = CariRoot(scene, RootSistem);
            if (lama != null) Object.DestroyImmediate(lama);

            var sistem = new GameObject(RootSistem);
            sistem.AddComponent<Level3Bola>();

            var jatuh = sistem.AddComponent<JatuhRapi>();
            jatuh.layout = layout;
            jatuh.surface = pivot.GetComponent<TableSurface>();

            var kaca = sistem.AddComponent<BolaKaca>();
            kaca.materialKaca = MatTransparan("Bola_Kaca", Color.white, 0.92f);

            // Miauw di dalam bola (mengikuti bola saat runtime; diletakkan di start untuk pratinjau editor).
            var miauwRoot = new GameObject("Miauw");
            miauwRoot.transform.SetParent(sistem.transform, false);
            miauwRoot.transform.position = pivot.TransformPoint(new Vector3(layout.start.x, 0.5f, layout.start.y));
            var ekspresi = miauwRoot.AddComponent<MiauwEkspresi>();
            ekspresi.koreksiYaw = layout.yawMiauw;
            miauwRoot.transform.localScale = Vector3.one * layout.skalaMiauw;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MiauwFbx);
            if (prefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                model.name = "Model";
                model.transform.SetParent(miauwRoot.transform, false);
                HapusCollider(model);
                ekspresi.model = model;
                ekspresi.mataNormal = CariDalam(model.transform, "Mata_Normal");
                ekspresi.mataSenang = CariDalam(model.transform, "Mata_Senang");
                ekspresi.mataPanik = CariDalam(model.transform, "Mata_Panik");
                if (ekspresi.mataNormal == null || ekspresi.mataPanik == null)
                    Debug.LogWarning("[Level 3] Mata_Normal / Mata_Panik tidak ditemukan di Miauw.fbx.");
            }
            else
            {
                Debug.LogWarning("[Level 3] Miauw.fbx tidak ditemukan di " + MiauwFbx);
            }
        }

        // ================================================================
        // Data
        // ================================================================

        static Level3TelenanPisauLayout AmbilAtauBuatLayout()
        {
            var layout = AssetDatabase.LoadAssetAtPath<Level3TelenanPisauLayout>(LayoutPath);
            if (layout != null) return layout;

            PastikanFolder(DataDir);
            layout = ScriptableObject.CreateInstance<Level3TelenanPisauLayout>();
            layout.teksturPapan = AssetDatabase.LoadAssetAtPath<Texture2D>(TeksturPapanPath);
            AssetDatabase.CreateAsset(layout, LayoutPath);
            Debug.Log("[Level 3] Layout default dibuat di " + LayoutPath);
            return layout;
        }

        // LevelData baru untuk Level 3 (belum didaftarkan ke LevelRegistry; itu butuh persetujuan terpisah).
        static void SiapkanLevelData(Level3TelenanPisauLayout layout)
        {
            var data = AssetDatabase.LoadAssetAtPath<LevelData>(LevelDataPath);
            if (data == null)
            {
                PastikanFolder(DataDir);
                data = ScriptableObject.CreateInstance<LevelData>();
                data.levelName = "Telenan Pisau";
                data.ambience = LevelAmbience.Kitchen;
                data.roundDuration = 90f;
                data.maxPitch = 12f;
                data.maxRoll = 12f;
                data.description = "Level 3: papan telenan dengan pisau cacah, genangan, kaleng, dan penggiling adonan.";
                AssetDatabase.CreateAsset(data, LevelDataPath);
            }

            data.ballSpawnPosition = new Vector3(layout.start.x, 6.5f, layout.start.y);
            EditorUtility.SetDirty(data);

            var so = new SerializedObject(data);
            SerializedProperty guid = so.FindProperty("scene.guid");
            if (guid != null)
            {
                guid.stringValue = AssetDatabase.AssetPathToGUID(ScenePath);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ================================================================
        // Mesh prosedural kecil
        // ================================================================

        // Kerucut terpancung sepanjang X (-0.5..0.5): radius rasioUjung di -X, 1 di +X. Skala (panjang, r, r).
        static Mesh BuatMeshKerucut(float rasioUjung, int seg)
        {
            var v = new List<Vector3>();
            var idx = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                v.Add(new Vector3(-0.5f, c * rasioUjung, s * rasioUjung));
                v.Add(new Vector3(0.5f, c, s));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                idx.Add(a); idx.Add(c); idx.Add(b);
                idx.Add(b); idx.Add(c); idx.Add(d);
            }
            // Tutup kedua ujung.
            int pusatKiri = v.Count; v.Add(new Vector3(-0.5f, 0f, 0f));
            int pusatKanan = v.Count; v.Add(new Vector3(0.5f, 0f, 0f));
            for (int i = 0; i < seg; i++)
            {
                idx.Add(pusatKiri); idx.Add(i * 2 + 2); idx.Add(i * 2);
                idx.Add(pusatKanan); idx.Add(i * 2 + 1); idx.Add(i * 2 + 3);
            }

            var mesh = new Mesh { name = "Kerucut_Wortel" };
            mesh.SetVertices(v);
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Cincin datar menghadap atas.
        static Mesh BuatMeshCincin(float rDalam, float rLuar, int seg)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var idx = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * rDalam);
                v.Add(d * rLuar);
                uv.Add(new Vector2(i / (float)seg, 0f));
                uv.Add(new Vector2(i / (float)seg, 1f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, dd = a + 3;
                idx.Add(a); idx.Add(c); idx.Add(b);
                idx.Add(b); idx.Add(c); idx.Add(dd);
            }
            var mesh = new Mesh { name = "Cincin_Finish" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Simpan sebagai aset; kalau sudah ada, isinya diganti supaya referensi tetap utuh.
        static Mesh SimpanMesh(string nama, Mesh baru)
        {
            PastikanFolder(MeshDir);
            string path = MeshDir + "/" + nama + ".asset";
            var lama = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (lama == null)
            {
                AssetDatabase.CreateAsset(baru, path);
                return baru;
            }
            lama.Clear();
            lama.indexFormat = baru.indexFormat;
            int n = baru.vertexCount;
            lama.SetVertices(baru.vertices);
            if (baru.normals.Length == n) lama.SetNormals(baru.normals);
            if (baru.tangents.Length == n) lama.SetTangents(baru.tangents);
            if (baru.uv.Length == n) lama.SetUVs(0, baru.uv);
            lama.SetTriangles(baru.triangles, 0);
            lama.RecalculateBounds();
            EditorUtility.SetDirty(lama);
            Object.DestroyImmediate(baru);
            return lama;
        }

        // ================================================================
        // Helper umum
        // ================================================================

        static Transform Anak(Transform parent, string nama, Vector3 posisiLokal)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = posisiLokal;
            return go.transform;
        }

        static GameObject Prim(PrimitiveType tipe, string nama, Transform parent, Vector3 pos, Vector3 rotEuler, Vector3 skala,
            Material mat, bool simpanCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(tipe);
            go.name = nama;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rotEuler);
            go.transform.localScale = skala;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!simpanCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // Balok tipis dari titik a ke b (visual saja).
        static void Batang(Transform parent, string nama, Vector2 a, Vector2 b, float lebar, float tinggi, Material mat)
        {
            Vector2 d = b - a, m = (a + b) * 0.5f;
            float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Prim(PrimitiveType.Cube, nama, parent, new Vector3(m.x, 0.02f + tinggi * 0.5f, m.y), new Vector3(0f, yaw, 0f),
                new Vector3(d.magnitude, tinggi, lebar), mat);
        }

        // Instansiasi FBX lama di dalam wadah, diskalakan agar lebar terbesarnya (X/Z) = ukuran, alas di y = 0.
        static GameObject PasangFbx(string path, Transform parent, string nama, Vector3 posLokal, float yaw, float ukuran, out Vector3 ukuranAkhir)
        {
            ukuranAkhir = Vector3.zero;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;

            var wadah = new GameObject(nama);
            wadah.transform.SetParent(parent, false);
            wadah.transform.localPosition = posLokal;
            wadah.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Quaternion rot = inst.transform.localRotation;
            Vector3 skala = inst.transform.localScale;
            inst.transform.position = Vector3.zero;
            HapusCollider(inst);

            if (!HitungBounds(inst, out Bounds b) || Mathf.Max(b.size.x, b.size.z) < 1e-4f)
            {
                inst.transform.SetParent(wadah.transform, false);
                return wadah;
            }

            float s = ukuran / Mathf.Max(b.size.x, b.size.z);
            inst.transform.SetParent(wadah.transform, false);
            inst.transform.localRotation = rot;
            inst.transform.localScale = skala * s;
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z) * s;
            ukuranAkhir = b.size * s;
            return wadah;
        }

        static bool HitungBounds(GameObject go, out Bounds b)
        {
            b = default;
            bool ada = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!ada) { b = r.bounds; ada = true; }
                else b.Encapsulate(r.bounds);
            }
            return ada;
        }

        static void HapusCollider(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
        }

        static Transform CariDalam(Transform parent, string nama)
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == nama) return t;
            return null;
        }

        // Material baru milik Level 3 (dibuat atau diperbarui di folder Level 3 saja).
        // Material Standard mode Fade (tembus pandang), alfa diambil dari _Color.
        static Material MatTransparan(string nama, Color warna, float smoothness)
        {
            Material mat = Mat(nama, warna, 0.1f, smoothness);
            mat.SetFloat("_Mode", 2f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Mat(string nama, Color warna, float metallic = 0f, float smoothness = 0.3f,
            Color? emisi = null, Texture2D tekstur = null)
        {
            PastikanFolder(MatDir);
            string path = MatDir + "/L3_" + nama + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = warna;
            mat.mainTexture = tekstur;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            if (emisi.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emisi.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void SetSerialized(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogWarning("[Level 3] Field '" + field + "' tidak ditemukan di " + target.GetType().Name);
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetSceneReference(Object target, string field, string scenePath)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field + ".guid");
            if (prop == null) return;
            prop.stringValue = AssetDatabase.AssetPathToGUID(scenePath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PastikanFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            PastikanFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
