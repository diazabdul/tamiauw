using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    int _scoreA;
    int _scoreB;
    float _totalFinishTimeA;
    float _totalFinishTimeB;
    float _bestFinishA = -1f;
    float _bestFinishB = -1f;

    public int ScoreA => _scoreA;
    public int ScoreB => _scoreB;
    public float TotalFinishTimeA => _totalFinishTimeA;
    public float TotalFinishTimeB => _totalFinishTimeB;

    // Waktu finish tercepat selama match; negatif bila pemain itu belum pernah finish.
    public float BestFinishA => _bestFinishA;
    public float BestFinishB => _bestFinishB;

    public void AddWin(bool isPlayerA)
    {
        if (isPlayerA) _scoreA++;
        else _scoreB++;
    }

    public void RecordFinishTime(bool isPlayerA, float time)
    {
        if (isPlayerA)
        {
            _totalFinishTimeA += time;
            if (_bestFinishA < 0f || time < _bestFinishA) _bestFinishA = time;
        }
        else
        {
            _totalFinishTimeB += time;
            if (_bestFinishB < 0f || time < _bestFinishB) _bestFinishB = time;
        }
    }

    public void Reset()
    {
        _scoreA = 0;
        _scoreB = 0;
        _totalFinishTimeA = 0f;
        _totalFinishTimeB = 0f;
        _bestFinishA = -1f;
        _bestFinishB = -1f;
    }
}
