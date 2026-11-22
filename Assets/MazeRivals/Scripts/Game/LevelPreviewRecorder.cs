#if UNITY_EDITOR
using System.IO;
using System.Collections;
using UnityEditor;
using UnityEngine;

// Hanya Editor. Dijalankan oleh Tools > Maze Rivals > Level > Rekam Preview: saat Play, level dimainkan lewat Bootstrapper,
// lalu loop pendek papan (2.5D) direkam sebagai JPG berurutan dengan efek aslinya (kompor, gelembung, dll), kemudian Play dihentikan.
public class LevelPreviewRecorder : MonoBehaviour
{
    public const string Key = "MazeRivals.PreviewRec";
    public const string DoneKey = "MazeRivals.PreviewRecDone";

    [System.Serializable]
    public class Job
    {
        public string outDir;
        public string levelAsset;
        public int frames = 48;
        public int fps = 12;
        public int width = 1024;
        public int height = 576;
        public int trapFrame = 6;      // frame saat semua kompor dinyalakan (peringatan 1 dtk + api 2 dtk)
        public float settle = 2.5f;    // detik menunggu intro level selesai
        public bool hasCam;            // pose kamera gameplay dari scene (dibaca Editor sebelum Play)
        public Vector3 camPos;
        public Quaternion camRot = Quaternion.identity;
        public bool camOrtho;
        public float camFov = 60f;
        public float camOrthoSize = 5f;
        public float camNear = 0.3f;
        public float camFar = 1000f;
        public int camClear = (int)CameraClearFlags.Skybox;
        public Color camBg = Color.black;
        public int camMask = -1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string json = SessionState.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return;
        SessionState.EraseString(Key);   // sekali pakai

        var job = JsonUtility.FromJson<Job>(json);
        var go = new GameObject("LevelPreviewRecorder");
        DontDestroyOnLoad(go);
        var rec = go.AddComponent<LevelPreviewRecorder>();
        rec.StartCoroutine(rec.Run(job));
    }

    IEnumerator Run(Job job)
    {
        Transform pivot = null;
        float t0 = Time.realtimeSinceStartup;
        while (pivot == null)
        {
            var g = GameObject.Find("MejaPivot");
            if (g != null) pivot = g.transform;
            if (Time.realtimeSinceStartup - t0 > 45f) { Fail("MejaPivot tidak ditemukan setelah 45 detik."); yield break; }
            yield return null;
        }
        yield return new WaitForSecondsRealtime(job.settle);

        var camGo = new GameObject("PreviewCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(255, 230, 194, 255);
        cam.allowHDR = false;
        cam.allowMSAA = false;
        // Kucing dimatikan (Play berhenti setelah rekaman, jadi tidak perlu dipulihkan).
        foreach (var c in FindObjectsOfType<TableCatPresenter>()) c.gameObject.SetActive(false);
        foreach (var m in FindObjectsOfType<RoleMarker>()) m.gameObject.SetActive(false);

        float aspect = (float)job.width / job.height;
        bool framed;
        if (job.hasCam)
        {
            // Pose kamera gameplay dari scene, bukan Camera.main saat ini (intro bisa sedang menggerakkannya).
            cam.transform.SetPositionAndRotation(job.camPos, job.camRot);
            cam.orthographic = job.camOrtho;
            cam.fieldOfView = job.camFov;
            cam.orthographicSize = job.camOrthoSize;
            cam.nearClipPlane = job.camNear;
            cam.farClipPlane = job.camFar;
            cam.clearFlags = (CameraClearFlags)job.camClear;
            cam.backgroundColor = job.camBg;
            cam.cullingMask = job.camMask;
            cam.aspect = aspect;
            framed = true;
        }
        else framed = LevelPreviewRig.Frame(cam, pivot, aspect);
        if (!framed) { Destroy(camGo); Fail("Papan tidak punya renderer."); yield break; }

        var rt = new RenderTexture(job.width, job.height, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var tex = new Texture2D(job.width, job.height, TextureFormat.RGB24, false);

        if (Directory.Exists(job.outDir)) Directory.Delete(job.outDir, true);
        Directory.CreateDirectory(job.outDir);

        Time.captureFramerate = job.fps;   // waktu game maju tetap 1/fps per frame, jadi rekaman mulus
        for (int i = 0; i < job.frames; i++)
        {
            if (i == job.trapFrame)
                foreach (var s in StoveTrap.All.ToArray()) s.Activate();

            yield return new WaitForEndOfFrame();
            LevelPreviewRig.HideRoleMarkers();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, job.width, job.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(job.outDir, "frame_" + i.ToString("00") + ".jpg"), tex.EncodeToJPG(88));
        }
        Time.captureFramerate = 0;

        foreach (var s in StoveTrap.All.ToArray()) s.ForceReset();
        cam.targetTexture = null;
        Destroy(rt);
        Destroy(tex);
        Destroy(camGo);

        SessionState.SetString(DoneKey, JsonUtility.ToJson(job));
        EditorApplication.isPlaying = false;
    }

    static void Fail(string message)
    {
        Debug.LogError("Rekam preview gagal: " + message);
        Time.captureFramerate = 0;
        EditorApplication.isPlaying = false;
    }
}
#endif
