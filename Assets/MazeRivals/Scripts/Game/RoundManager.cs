using UnityEngine;

public enum GameState { Idle, WaitingToStart, Playing, SwapScreen, MatchEnd }

public class RoundManager : MonoBehaviour
{
    [SerializeField] GameConfig config;
    [SerializeField] BallController ballController;
    [SerializeField] InputProvider inputProvider;
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] GameUI gameUI;
    [SerializeField] ParticleEffects particleEffects;
    [SerializeField] Material ballMatPlayerA;
    [SerializeField] Material ballMatPlayerB;

    TableController _tableController;
    Vector3 _ballStartPos;
    int _currentRound;
    float _timer;
    GameState _state = GameState.Idle;

    bool _playerAIsTable;
    int _livesRemaining;
    float _respawnTimer;
    bool _isRespawning;

    FinishZone _finishZone;
    FallZone[] _fallZones;

    public void SetBallStartPosition(Vector3 pos) => _ballStartPos = pos;

    public void OnLevelLoaded(LevelData level)
    {
        _ballStartPos = level.ballSpawnPosition;

        _tableController = FindObjectOfType<TableController>();
        if (_tableController == null)
        {
            Debug.LogError("TableController tidak ditemukan di level scene!");
            return;
        }

        _tableController.SetLevel(level);

        // Wire ball table reference
        ballController.SetTableTransform(_tableController.transform);

        // Bind zones
        BindZones();

        // Show ball and start
        ballController.gameObject.SetActive(true);
        if (gameUI != null) gameUI.gameObject.SetActive(true);

        scoreManager.Reset();
        StartMatch();
    }

    void BindZones()
    {
        // Unbind previous
        if (_finishZone != null)
            _finishZone.onBallFinish.RemoveListener(OnBallFinish);
        if (_fallZones != null)
        {
            foreach (var fz in _fallZones)
                if (fz != null) fz.onBallFell.RemoveListener(OnBallFell);
        }

        // Bind new
        _finishZone = FindObjectOfType<FinishZone>();
        if (_finishZone != null)
            _finishZone.onBallFinish.AddListener(OnBallFinish);

        _fallZones = FindObjectsOfType<FallZone>();
        if (_fallZones != null)
        {
            foreach (var fz in _fallZones)
                if (fz != null) fz.onBallFell.AddListener(OnBallFell);
        }
    }

    public void OnLevelUnloading()
    {
        _state = GameState.Idle;
        Time.timeScale = 1f;

        if (ballController != null)
            ballController.gameObject.SetActive(false);
        if (gameUI != null)
        {
            gameUI.HideAll();
            gameUI.gameObject.SetActive(false);
        }

        _tableController = null;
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
        _tableController.ResetSkill();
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
            case GameState.Idle:
                break;

            case GameState.SwapScreen:
                if (Input.GetKeyDown(KeyCode.Space))
                    StartRound();
                break;

            case GameState.Playing:
                _timer -= Time.deltaTime;
                gameUI.UpdateTimer(_timer);
                gameUI.UpdateTrapCooldown(_tableController.TrapCooldownRemaining);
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
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    ReturnToMenu();
                }
                break;
        }
    }

    void ReturnToMenu()
    {
        OnLevelUnloading();
        if (GameSceneLoader.Instance != null)
            GameSceneLoader.Instance.LoadMainMenu();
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
        _tableController.ResetSkill();
        gameUI.UpdateScore(scoreManager.ScoreA, scoreManager.ScoreB);

        if (_currentRound >= config.roundsPerMatch)
        {
            _state = GameState.MatchEnd;
            string result = "MATCH SELESAI!\n\n"
                + "Pemain A: " + scoreManager.ScoreA + " poin\n"
                + "Pemain B: " + scoreManager.ScoreB + " poin\n\n"
                + "Pemenang: " + scoreManager.GetWinner()
                + "\n\nTekan R untuk main lagi\nTekan ESC untuk ke menu";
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
        _tableController.GetComponent<Rigidbody>().MoveRotation(Quaternion.identity);
    }

    void WireInput()
    {
        inputProvider.SetRoles(_playerAIsTable);
        _tableController.Inject(inputProvider.TableInput);
        ballController.Inject(inputProvider.BallInput);
    }

    void SetGameFrozen(bool frozen)
    {
        if (frozen)
        {
            Time.timeScale = 0f;
            if (_tableController != null) _tableController.Inject(null);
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
