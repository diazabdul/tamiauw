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

    // True bila PLAYER_ID firmware tidak cocok dengan slot COM-nya (kabel/port tertukar).
    bool _idMismatch1;
    bool _idMismatch2;

    public bool HasIdMismatch(int playerId)
    {
        if (playerId == 1) return _idMismatch1;
        if (playerId == 2) return _idMismatch2;
        return false;
    }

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
        PollMessages(serialPlayer1, 1, ref _data1, ref _connected1, ref _idMismatch1);
        PollMessages(serialPlayer2, 2, ref _data2, ref _connected2, ref _idMismatch2);
    }

    void PollMessages(SerialController sc, int expectedId, ref ControllerData data, ref bool connected, ref bool idMismatch)
    {
        if (sc == null || !sc.isActiveAndEnabled) return;

        string msg = sc.ReadSerialMessage();
        if (msg == null) return;

        if (ReferenceEquals(msg, SerialController.SERIAL_DEVICE_CONNECTED))
        {
            bool changed = !connected;
            SetConnected(expectedId, ref connected, true);
            data.connected = true;
            if (changed) Debug.Log("Controller Player " + expectedId + " terhubung");
            return;
        }

        if (ReferenceEquals(msg, SerialController.SERIAL_DEVICE_DISCONNECTED))
        {
            bool changed = connected;
            SetConnected(expectedId, ref connected, false);
            data.connected = false;
            idMismatch = false;  // dievaluasi ulang saat tersambung lagi
            if (changed) Debug.Log("Controller Player " + expectedId + " terputus");
            return;
        }

        // Parse D,<id>,<pitch>,<roll>,<joyX>,<joyY>,<skill>,<back>
        if (msg.StartsWith("D,"))
        {
            ParseDataLine(msg, ref data);
            data.connected = true;
            SetConnected(expectedId, ref connected, true);
            CheckPlayerId(expectedId, data.playerId, ref idMismatch);
        }
    }

    // Bandingkan PLAYER_ID dari firmware dengan slot COM. Peringatan hanya dicetak saat status berubah.
    static void CheckPlayerId(int expectedId, int reportedId, ref bool idMismatch)
    {
        if (reportedId == 0) return;  // belum ada baris valid yang ter-parse

        bool mismatch = reportedId != expectedId;
        if (mismatch == idMismatch) return;

        idMismatch = mismatch;
        if (mismatch)
            Debug.LogWarning("Slot COM Player " + expectedId + " menerima data dari firmware PLAYER_ID=" + reportedId
                + ". Port kemungkinan tertukar: tukar port di SerialController atau upload ulang firmware dengan PLAYER_ID yang benar.");
        else
            Debug.Log("PLAYER_ID Player " + expectedId + " sudah cocok dengan slot COM.");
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
        int joyX, joyY, skill, back;

        if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out pitch)) return;
        if (!float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out roll)) return;
        if (!int.TryParse(parts[4], out joyX)) return;
        if (!int.TryParse(parts[5], out joyY)) return;
        if (!int.TryParse(parts[6], out skill)) return;
        if (!int.TryParse(parts[7], out back)) return;

        data.playerId = id;
        data.pitch = pitch;
        data.roll = roll;
        data.joyX = joyX;
        data.joyY = joyY;
        data.skill = skill;
        data.back = back;
    }

    void OnApplicationQuit()
    {
        SendOff(1);
        SendOff(2);
    }
}
