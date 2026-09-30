using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    int _scoreA;
    int _scoreB;
    float _totalFinishTimeA;
    float _totalFinishTimeB;

    public int ScoreA => _scoreA;
    public int ScoreB => _scoreB;
    public float TotalFinishTimeA => _totalFinishTimeA;
    public float TotalFinishTimeB => _totalFinishTimeB;

    public void AddWin(bool isPlayerA)
    {
        if (isPlayerA) _scoreA++;
        else _scoreB++;
    }

    public void RecordFinishTime(bool isPlayerA, float time)
    {
        if (isPlayerA) _totalFinishTimeA += time;
        else _totalFinishTimeB += time;
    }

    public void Reset()
    {
        _scoreA = 0;
        _scoreB = 0;
        _totalFinishTimeA = 0f;
        _totalFinishTimeB = 0f;
    }

    public string GetWinner()
    {
        if (_scoreA > _scoreB) return "Pemain A";
        if (_scoreB > _scoreA) return "Pemain B";
        if (_totalFinishTimeA > 0 && _totalFinishTimeB > 0)
        {
            if (_totalFinishTimeA < _totalFinishTimeB) return "Pemain A (tiebreak: waktu finish)";
            if (_totalFinishTimeB < _totalFinishTimeA) return "Pemain B (tiebreak: waktu finish)";
        }
        else if (_totalFinishTimeA > 0) return "Pemain A (tiebreak: waktu finish)";
        else if (_totalFinishTimeB > 0) return "Pemain B (tiebreak: waktu finish)";
        return "Seri";
    }
}
