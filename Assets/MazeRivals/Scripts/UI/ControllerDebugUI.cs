using UnityEngine;

public class ControllerDebugUI : MonoBehaviour
{
    const string PrefKey = "MazeRivals.ControllerDebugUI.Show";

    [SerializeField] SerialControllerManager serialManager;
    [SerializeField] ArduinoPlayerInput arduinoA;
    [SerializeField] ArduinoPlayerInput arduinoB;
    [Tooltip("Tampilkan panel saat pertama kali dijalankan. Setelah itu pilihan terakhir (tombol toggle) diingat.")]
    [SerializeField] bool showOnStart = true;
    [SerializeField] KeyCode toggleKey = KeyCode.F1;

    bool _show;

    void Start()
    {
        _show = PlayerPrefs.GetInt(PrefKey, showOnStart ? 1 : 0) == 1;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            _show = !_show;
            PlayerPrefs.SetInt(PrefKey, _show ? 1 : 0);
        }
    }

    void OnGUI()
    {
        if (!_show || serialManager == null) return;

        float w = 320;
        float h = 160;
        float margin = 10;
        float y = Screen.height - h - margin;

        DrawControllerBox(1, new Rect(margin, y, w, h));
        DrawControllerBox(2, new Rect(Screen.width - w - margin, y, w, h));

        var hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(Screen.width * 0.5f - 150, Screen.height - 26, 300, 20),
            "Tekan " + toggleKey + " untuk sembunyikan panel", hint);
    }

    void DrawControllerBox(int playerId, Rect rect)
    {
        ControllerData data = serialManager.GetData(playerId);

        GUI.Box(rect, "Controller Player " + playerId);

        float x = rect.x + 10;
        float y = rect.y + 22;
        float lineH = 18;

        if (!data.connected)
        {
            GUI.color = Color.red;
            GUI.Label(new Rect(x, y, 300, lineH), "TIDAK TERHUBUNG");
            GUI.color = Color.white;
            return;
        }

        GUI.color = Color.green;
        GUI.Label(new Rect(x, y, 300, lineH), "TERHUBUNG");
        GUI.color = Color.white;
        y += lineH;

        GUI.Label(new Rect(x, y, 300, lineH),
            "Pitch: " + data.pitch.ToString("F1") + "  Roll: " + data.roll.ToString("F1"));
        y += lineH;

        GUI.Label(new Rect(x, y, 300, lineH),
            "Joy X: " + data.joyX + "  Joy Y: " + data.joyY);
        y += lineH;

        GUI.Label(new Rect(x, y, 300, lineH),
            "Skill: " + (data.skill == 1 ? "DITEKAN" : "-") +
            "  BACK: " + (data.back == 1 ? "DITEKAN" : "-"));
        y += lineH;

        if (GUI.Button(new Rect(x, y, 100, 22), "Identifikasi"))
            serialManager.SendIdentify(playerId);
        y += 26;

        // Tampilkan data yang sudah diproses
        ArduinoPlayerInput arduino = (playerId == 1) ? arduinoA : arduinoB;
        if (arduino != null && arduino.IsConnected)
        {
            GUI.color = Color.cyan;
            GUI.Label(new Rect(x, y, 300, lineH),
                "Tilt: " + arduino.Tilt.x.ToString("F2") + ", " + arduino.Tilt.y.ToString("F2") +
                "  Move: " + arduino.Move.x.ToString("F2") + ", " + arduino.Move.y.ToString("F2"));
            GUI.color = Color.white;
        }
    }
}
