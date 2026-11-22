using System;
using UnityEngine;
using System.Globalization;

public class SerialControllerManager : MonoBehaviour
{
    [Header("Controller Player 1")]
    [SerializeField] SerialController serialPlayer1;

    [Header("Controller Player 2")]
    [SerializeField] SerialController serialPlayer2;

    // Dipanggil hanya saat status koneksi sebuah controller berubah (playerId, terhubung).
    public static event Action<int, bool> ConnectionChanged;

    ControllerData _data1;
    ControllerData _data2;
    bool _connected1;
    bool _connected2;

    public ControllerData GetData(int playerId)
    {
        if (playerId == 1) return _data1;
        if (playerId == 2) return _data2;
        return default;
    }

    public bool IsConnected(int playerId)
    {
        if (playerId == 1) return _connected1;
        if (playerId == 2) return _connected2;
        return false;
    }

    public void SendCommand(int playerId, char command)
    {
        SerialController sc = GetSerial(playerId);
        if (sc != null)
            sc.SendSerialMessage(command.ToString());
    }

    public void SendRole(int playerId, char role) => SendCommand(playerId, role);
    public void SendOff(int playerId) => SendCommand(playerId, 'O');
    public void SendIdentify(int playerId) => SendCommand(playerId, 'I');

    SerialController GetSerial(int playerId)
    {
        if (playerId == 1) return serialPlayer1;
        if (playerId == 2) return serialPlayer2;
        return null;
    }

    void Update()
    {
        PollMessages(serialPlayer1, 1, ref _data1, ref _connected1);
        PollMessages(serialPlayer2, 2, ref _data2, ref _connected2);
    }

    void PollMessages(SerialController sc, int expectedId, ref ControllerData data, ref bool connected)
    {
        if (sc == null || !sc.isActiveAndEnabled) return;

        string msg = sc.ReadSerialMessage();
        if (msg == null) return;

        if (ReferenceEquals(msg, SerialController.SERIAL_DEVICE_CONNECTED))
        {
            SetConnected(expectedId, ref connected, true);
            data.connected = true;
            Debug.Log("Controller Player " + expectedId + " terhubung");
            return;
        }

        if (ReferenceEquals(msg, SerialController.SERIAL_DEVICE_DISCONNECTED))
        {
            SetConnected(expectedId, ref connected, false);
            data.connected = false;
            Debug.Log("Controller Player " + expectedId + " terputus");
            return;
        }

        // Parse D,<id>,<pitch>,<roll>,<joyX>,<joyY>,<skill>,<sw>
        if (msg.StartsWith("D,"))
        {
            ParseDataLine(msg, ref data);
            data.connected = true;
            SetConnected(expectedId, ref connected, true);
        }
    }

    static void SetConnected(int playerId, ref bool field, bool value)
    {
        if (field == value) return;
        field = value;
        ConnectionChanged?.Invoke(playerId, value);
    }

    void ParseDataLine(string line, ref ControllerData data)
    {
        string[] parts = line.Split(',');
        if (parts.Length < 8) return;

        int id;
        if (!int.TryParse(parts[1], out id)) return;

        float pitch, roll;
        int joyX, joyY, skill, sw;

        if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out pitch)) return;
        if (!float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out roll)) return;
        if (!int.TryParse(parts[4], out joyX)) return;
        if (!int.TryParse(parts[5], out joyY)) return;
        if (!int.TryParse(parts[6], out skill)) return;
        if (!int.TryParse(parts[7], out sw)) return;

        data.playerId = id;
        data.pitch = pitch;
        data.roll = roll;
        data.joyX = joyX;
        data.joyY = joyY;
        data.skill = skill;
        data.sw = sw;
    }

    void OnApplicationQuit()
    {
        SendOff(1);
        SendOff(2);
    }
}
