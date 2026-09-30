using UnityEngine;

public class ControllerDebugUI : MonoBehaviour
{
    [SerializeField] SerialControllerManager serialManager;
    [SerializeField] ArduinoPlayerInput arduinoA;
    [SerializeField] ArduinoPlayerInput arduinoB;

    bool _show = true;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            _show = !_show;
    }

    void OnGUI()
    {
        if (!_show || serialManager == null) return;

        float w = 320;
        float h = 160;
        float margin = 10;

        DrawControllerBox(1, new Rect(margin, margin, w, h));
        DrawControllerBox(2, new Rect(margin, margin + h + margin, w, h));

        GUI.Label(new Rect(margin, margin + (h + margin) * 2, w, 20),
            "Tekan F1 untuk sembunyikan/tampilkan");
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
            "  SW: " + (data.sw == 1 ? "DITEKAN" : "-"));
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
