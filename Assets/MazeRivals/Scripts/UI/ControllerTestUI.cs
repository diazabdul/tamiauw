using UnityEngine;

public class ControllerTestUI : MonoBehaviour
{
    [SerializeField] TestControllerInput testInput;
    [SerializeField] ArduinoPlayerInput arduinoInput;
    [SerializeField] SerialControllerManager serialManager;
    [SerializeField] TableController tableController;
    [SerializeField] BallController ballController;

    void OnGUI()
    {
        float panelW = 320;
        float panelH = 520;
        float x = Screen.width - panelW - 10;
        float y = 10;

        GUI.Box(new Rect(x, y, panelW, panelH), "UJI COBA CONTROLLER");
        x += 10;
        y += 25;
        float lineH = 22;
        float btnH = 30;

        // --- Status koneksi ---
        bool connected = arduinoInput != null && arduinoInput.IsConnected;
        GUI.color = connected ? Color.green : Color.red;
        GUI.Label(new Rect(x, y, 300, lineH), connected ? "CONTROLLER TERHUBUNG" : "CONTROLLER TIDAK TERHUBUNG");
        GUI.color = Color.white;
        y += lineH + 5;

        if (!connected)
        {
            GUI.Label(new Rect(x, y, 300, lineH * 2), "Aktifkan SerialPlayer1 di\nHierarchy lalu Play ulang");
            return;
        }

        // --- Raw data ---
        ControllerData data = serialManager.GetData(1);
        GUI.Label(new Rect(x, y, 300, lineH), "Pitch: " + data.pitch.ToString("F1") + "  Roll: " + data.roll.ToString("F1"));
        y += lineH;
        GUI.Label(new Rect(x, y, 300, lineH), "Joy X: " + data.joyX + "  Joy Y: " + data.joyY);
        y += lineH;
        GUI.Label(new Rect(x, y, 300, lineH),
            "Skill: " + (data.skill == 1 ? "DITEKAN" : "-") +
            "  BACK: " + (data.back == 1 ? "DITEKAN" : "-"));
        y += lineH + 5;

        // --- Processed data dari ArduinoPlayerInput ---
        GUI.color = Color.cyan;
        GUI.Label(new Rect(x, y, 300, lineH),
            "Tilt: " + arduinoInput.Tilt.x.ToString("F2") + ", " + arduinoInput.Tilt.y.ToString("F2"));
        y += lineH;
        GUI.Label(new Rect(x, y, 300, lineH),
            "Move: " + arduinoInput.Move.x.ToString("F2") + ", " + arduinoInput.Move.y.ToString("F2"));
        GUI.color = Color.white;
        y += lineH + 10;

        // --- Kontrol Meja ---
        GUI.Label(new Rect(x, y, 300, lineH), "KONTROL MEJA:");
        y += lineH;

        bool tableGyro = testInput.TableSource == ControlSource.Gyro;
        GUI.color = tableGyro ? Color.green : Color.gray;
        if (GUI.Button(new Rect(x, y, 140, btnH), "Gyro (MPU)"))
            testInput.TableSource = ControlSource.Gyro;
        GUI.color = !tableGyro ? Color.green : Color.gray;
        if (GUI.Button(new Rect(x + 150, y, 140, btnH), "Analog (Joy)"))
            testInput.TableSource = ControlSource.Analog;
        GUI.color = Color.white;
        y += btnH + 5;

        // --- Kontrol Bola ---
        GUI.Label(new Rect(x, y, 300, lineH), "KONTROL BOLA:");
        y += lineH;

        bool ballAnalog = testInput.BallSource == ControlSource.Analog;
        GUI.color = ballAnalog ? Color.green : Color.gray;
        if (GUI.Button(new Rect(x, y, 140, btnH), "Analog (Joy)"))
            testInput.BallSource = ControlSource.Analog;
        GUI.color = !ballAnalog ? Color.green : Color.gray;
        if (GUI.Button(new Rect(x + 150, y, 140, btnH), "Gyro (MPU)"))
            testInput.BallSource = ControlSource.Gyro;
        GUI.color = Color.white;
        y += btnH + 10;

        // --- Output setelah profil ---
        GUI.color = Color.yellow;
        GUI.Label(new Rect(x, y, 300, lineH),
            "Meja [" + (testInput.TableSource == ControlSource.Gyro ? "GYRO" : "ANALOG") + "]: "
            + testInput.Tilt.x.ToString("F2") + ", " + testInput.Tilt.y.ToString("F2"));
        y += lineH;
        GUI.Label(new Rect(x, y, 300, lineH),
            "Bola [" + (testInput.BallSource == ControlSource.Gyro ? "GYRO" : "ANALOG") + "]: "
            + testInput.Move.x.ToString("F2") + ", " + testInput.Move.y.ToString("F2"));
        GUI.color = Color.white;
        y += lineH + 5;

        // --- Info profil aktif ---
        ControlProfile tp = testInput.GetActiveTableProfile();
        ControlProfile bp = testInput.GetActiveBallProfile();

        GUI.color = new Color(0.8f, 0.8f, 0.8f);
        if (tp != null)
            GUI.Label(new Rect(x, y, 300, lineH),
                "Meja: sens=" + tp.sensitivity.ToString("F1")
                + " dz=" + tp.deadzone.ToString("F2")
                + " sm=" + tp.smoothing.ToString("F2")
                + (tp.invertX ? " invX" : "") + (tp.invertY ? " invY" : ""));
        else
            GUI.Label(new Rect(x, y, 300, lineH), "Profil Meja: (tidak ada)");
        y += lineH;

        if (bp != null)
            GUI.Label(new Rect(x, y, 300, lineH),
                "Bola: sens=" + bp.sensitivity.ToString("F1")
                + " dz=" + bp.deadzone.ToString("F2")
                + " sm=" + bp.smoothing.ToString("F2")
                + (bp.invertX ? " invX" : "") + (bp.invertY ? " invY" : ""));
        else
            GUI.Label(new Rect(x, y, 300, lineH), "Profil Bola: (tidak ada)");
        GUI.color = Color.white;
        y += lineH + 10;

        // --- Tombol aksi ---
        if (GUI.Button(new Rect(x, y, 140, btnH), "Identifikasi"))
            serialManager.SendIdentify(1);

        if (GUI.Button(new Rect(x + 150, y, 140, btnH), "Kalibrasi Tilt"))
            arduinoInput.StartCalibration();
    }
}
