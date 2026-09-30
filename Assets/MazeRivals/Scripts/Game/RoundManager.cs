using UnityEngine;

public enum GameState { WaitingToStart, Playing, SwapScreen, MatchEnd }

public class RoundManager : MonoBehaviour
{
    [SerializeField] GameConfig config;
    [SerializeField] BallController ballController;
    [SerializeField] TableController tableController;
    [SerializeField] InputProvider inputProvider;
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] GameUI gameUI;
    [SerializeField] ParticleEffects particleEffects;
    [SerializeField] Material ballMatPlayerA;
    [SerializeField] Material ballMatPlayerB;

    Vector3 _ballStartPos;
    int _currentRound;
    float _timer;
    GameState _state;

    bool _playerAIsTable;
    int _livesRemaining;
    float _respawnTimer;
    bool _isRespawning;

    public void SetBallStartPosition(Vector3 pos) => _ballStartPos = pos;

    void Start()
    {
        if (ballController != null)
            _ballStartPos = ballController.transform.position;

        var finishZone = FindObjectOfType<FinishZone>();
        if (finishZone != null)
            finishZone.onBallFinish.AddListener(OnBallFinish);

        var fallZone = FindObjectOfType<FallZone>();
        if (fallZone != null)
            fallZone.onBallFell.AddListener(OnBallFell);

        scoreManager.Reset();
        StartMatch();
    }

    void StartMatch()
    {
        _currentRound = 0;
        _playerAIsTable = true;
        scoreManager.Reset();
        ShowSwapScreen();
    }

    void ShowSwapScreen()
    {
        _state = GameState.SwapScreen;
        SetGameFrozen(true);

        string playerARole = _playerAIsTable ? "Tamy (MEJA)" : "Miauw (BOLA)";
        string playerBRole = _playerAIsTable ? "Miauw (BOLA)" : "Tamy (MEJA)";

        string msg;
        if (_currentRound == 0)
            msg = "TAMIAUW RIVALS\n\nPemain A: " + playerARole + "\nPemain B: " + playerBRole;
        else
            msg = "TUKAR PERAN!\n\nPemain A sekarang jadi " + playerARole
                + "\nPemain B sekarang jadi " + playerBRole;

        gameUI.ShowSwapScreen(msg);
        gameUI.UpdateScore(scoreManager.ScoreA, scoreManager.ScoreB);
    }

    void StartRound()
    {
        _currentRound++;
        _state = GameState.Playing;
        _timer = config.roundDuration;
        _livesRemaining = config.ballLives;
        _isRespawning = false;
        _respawnTimer = 0f;

        ResetBall();
        ResetTable();
        tableController.ResetSkill();
        ballController.ResetSkill();
        WireInput();
        UpdateBallColor();

        gameUI.HideAll();
        gameUI.UpdateRound(_currentRound, config.roundsPerMatch);
        gameUI.UpdatePlayerPanels(_playerAIsTable);
        gameUI.UpdateTimer(_timer);
        gameUI.UpdateLives(_livesRemaining);
        gameUI.UpdateTrapCooldown(0f);
        gameUI.UpdateBoostCooldown(0f);

        SetGameFrozen(false);
    }

    void UpdateBallColor()
    {
        bool ballIsPlayerA = !_playerAIsTable;
        Material mat = ballIsPlayerA ? ballMatPlayerA : ballMatPlayerB;
        if (mat != null)
        {
            var renderer = ballController.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = mat;
        }
    }

    void Update()
    {
        switch (_state)
        {
            case GameState.SwapScreen:
                if (Input.GetKeyDown(KeyCode.Space))
                    StartRound();
                break;

            case GameState.Playing:
                _timer -= Time.deltaTime;
                gameUI.UpdateTimer(_timer);
                gameUI.UpdateTrapCooldown(tableController.TrapCooldownRemaining);
                gameUI.UpdateBoostCooldown(ballController.BoostCooldownRemaining);

                if (_isRespawning)
                {
                    _respawnTimer -= Time.deltaTime;
                    if (_respawnTimer <= 0f)
                    {
                        _isRespawning = false;
                        ResetBall();
                        WireInput();
                    }
                }

                if (_timer <= 0f)
                    OnTimeUp();
                break;

            case GameState.MatchEnd:
                if (Input.GetKeyDown(KeyCode.R))
                {
                    gameUI.HideAll();
                    StartMatch();
                }
                break;
        }
    }

    public void OnBallFinish()
    {
        if (_state != GameState.Playing || _isRespawning) return;

        if (particleEffects != null)
            particleEffects.PlayFinishEffect(ballController.transform.position);

        float elapsed = config.roundDuration - _timer;
        bool ballIsPlayerA = !_playerAIsTable;
        scoreManager.AddWin(ballIsPlayerA);
        scoreManager.RecordFinishTime(ballIsPlayerA, elapsed);

        string winner = ballIsPlayerA ? "Pemain A" : "Pemain B";
        Debug.Log("MIAUW FINISH! " + winner + " (Miauw) menang ronde " + _currentRound
            + " dalam " + elapsed.ToString("F1") + " detik");

        EndRound();
    }

    public void OnBallFell()
    {
        if (_state != GameState.Playing || _isRespawning) return;

        if (particleEffects != null)
            particleEffects.PlayFallEffect(ballController.transform.position);

        _livesRemaining--;
        gameUI.UpdateLives(_livesRemaining);

        if (_livesRemaining <= 0)
        {
            bool tableIsPlayerA = _playerAIsTable;
            scoreManager.AddWin(tableIsPlayerA);

            string winner = tableIsPlayerA ? "Pemain A" : "Pemain B";
            Debug.Log("NYAWA HABIS! " + winner + " (Tamy) menang ronde " + _currentRound);

            EndRound();
        }
        else
        {
            Debug.Log("Miauw jatuh! Sisa nyawa: " + _livesRemaining);
            ballController.Inject(null);
            Rigidbody rb = ballController.GetComponent<Rigidbody>();
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            ballController.transform.position = _ballStartPos + Vector3.up * 2f;

            _isRespawning = true;
            _respawnTimer = config.respawnDelay;
        }
    }

    void OnTimeUp()
    {
        bool tableIsPlayerA = _playerAIsTable;
        scoreManager.AddWin(tableIsPlayerA);

        string winner = tableIsPlayerA ? "Pemain A" : "Pemain B";
        Debug.Log("WAKTU HABIS! " + winner + " (Tamy) menang ronde " + _currentRound);

        EndRound();
    }

    void EndRound()
    {
        SetGameFrozen(true);
        tableController.ResetSkill();
        gameUI.UpdateScore(scoreManager.ScoreA, scoreManager.ScoreB);

        if (_currentRound >= config.roundsPerMatch)
        {
            _state = GameState.MatchEnd;
            string result = "MATCH SELESAI!\n\n"
                + "Pemain A: " + scoreManager.ScoreA + " poin\n"
                + "Pemain B: " + scoreManager.ScoreB + " poin\n\n"
                + "Pemenang: " + scoreManager.GetWinner();
            gameUI.ShowMatchEnd(result);
        }
        else
        {
            _playerAIsTable = !_playerAIsTable;
            ShowSwapScreen();
        }
    }

    void ResetBall()
    {
        Rigidbody rb = ballController.GetComponent<Rigidbody>();
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        ballController.transform.position = _ballStartPos;
    }

    void ResetTable()
    {
        tableController.GetComponent<Rigidbody>().MoveRotation(Quaternion.identity);
    }

    void WireInput()
    {
        inputProvider.SetRoles(_playerAIsTable);
        tableController.Inject(inputProvider.TableInput);
        ballController.Inject(inputProvider.BallInput);
    }

    void SetGameFrozen(bool frozen)
    {
        if (frozen)
        {
            Time.timeScale = 0f;
            tableController.Inject(null);
            ballController.Inject(null);
            Rigidbody rb = ballController.GetComponent<Rigidbody>();
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }
}
