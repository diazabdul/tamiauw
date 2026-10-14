#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Jembatan editor -> runtime untuk "Play Current Scene". Editor menyimpan permintaan di SessionState,
// lalu hook ini (sebelum scene pertama dimuat) mengubahnya menjadi PendingScene atau PendingLevel di GameSceneLoader.
public static class EditorPlayRequest
{
    public const string Key = "MazeRivals.PlayRequest";

    [System.Serializable]
    public class Request
    {
        public string sceneName;
        public bool temporary;       // true = level belum terdaftar; LevelData dibuat sementara di memori
        public string levelName;
        public float spawnX;
        public float spawnZ;
        public float roundDuration;
        public float maxPitch = 12f;
        public float maxRoll = 12f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        string json = SessionState.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return;

        // Sekali pakai: Play berikutnya tanpa permintaan baru berjalan normal.
        SessionState.EraseString(Key);

        Request request = JsonUtility.FromJson<Request>(json);
        if (request == null || string.IsNullOrEmpty(request.sceneName)) return;

        if (!request.temporary)
        {
            GameSceneLoader.PendingScene = request.sceneName;
            return;
        }

        var data = ScriptableObject.CreateInstance<LevelData>();
        data.hideFlags = HideFlags.HideAndDontSave;
        data.levelName = string.IsNullOrEmpty(request.levelName) ? request.sceneName : request.levelName;
        data.sceneNameOverride = request.sceneName;
        data.ballSpawnPosition = new Vector3(request.spawnX, 0f, request.spawnZ);
        data.roundDuration = request.roundDuration;
        data.maxPitch = request.maxPitch;
        data.maxRoll = request.maxRoll;
        data.hiddenInMenu = true;
        GameSceneLoader.PendingLevel = data;
    }
}
#endif
