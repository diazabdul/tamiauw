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
    Plane2DWorld _planeWorld;
    Vector2 _ballStartPlane;
    float _roundDuration;
    int _currentRound;
    float _timer;
    GameState _state = GameState.Idle;

    bool _playerAIsTable;
    int _livesRemaining;
    float _respawnTimer;
    bool _isRespawning;

    FinishZone _finishZone;
    FallZone[] _fallZones;

    float _baseFixedDeltaTime;
    float _calloutTimer;

    void Awake()
    {
        _baseFixedDeltaTime = Time.fixedDeltaTime;
    }

    void OnEnable() => TableEvents.PunishmentStarted += OnPunishmentStarted;

    void OnDisable()
    {
        TableEvents.PunishmentStarted -= OnPunishmentStarted;
        if (_calloutTimer > 0f) SetTimeScale(1f);
        _calloutTimer = 0f;
    }

    // Slow motion singkat agar pemain sadar hukuman meja aktif.
    void OnPunishmentStarted(TablePunishment type, float duration)
    {
        TablePunishmentSettings settings = config.punishment;
        if (_state != GameState.Playing || settings == null || settings.calloutDuration <= 0f) return;

        _calloutTimer = settings.calloutDuration;
        SetTimeScale(settings.calloutTimeScale);
    }

    void UpdateCallout()
    {
        if (_calloutTimer <= 0f) return;

        _calloutTimer -= Time.unscaledDeltaTime;
        if (_calloutTimer <= 0f && _state == GameState.Playing)
            SetTimeScale(1f);
    }

    // fixedDeltaTime ikut diskalakan supaya fisika tetap halus saat slow motion.
    void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = scale > 0f ? _baseFixedDeltaTime * scale : _baseFixedDeltaTime;
    }

    public void SetBallStartPosition(Vector3 pos) => _ballStartPlane = new Vector2(pos.x, pos.z);

    public void OnLevelLoaded(LevelData level)
    {
        _ballStartPlane = new Vector2(level.ballSpawnPosition.x, level.ballSpawnPosition.z);
        _roundDuration = level.roundDuration > 0f ? level.roundDuration : config.roundDuration;

        _tableController = FindObjectOfType<TableController>();
        if (_tableController == null)
        {
            Debug.LogError("TableController tidak ditemukan di level scene!");
            return;
        }

        TableSurface surface = FindObjectOfType<TableSurface>();
        if (surface == null)
        {
            Debug.LogError("TableSurface tidak ditemukan di level scene! Jalankan Build All Scenes, atau tambahkan TableSurface ke MejaPivot.");
            return;
        }

        _tableController.SetLevel(level);

        // Bind zones
        BindZones();

        // Show ball, lalu hubungkan ke dunia 2D level ini
        ballController.gameObject.SetActive(true);
        _planeWorld = Plane2DWorld.Create(surface, config, ballController.Radius);
        ballController.BindLevel(surface, _planeWorld, _finishZone);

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
        _calloutTimer = 0f;
        SetTimeScale(1f);

        if (ballController != null)
        {
            ballController.Unbind();
            ballController.gameObject.SetActive(false);
        }
        if (_planeWorld != null)
            Destroy(_planeWorld.gameObject);
        _planeWorld = null;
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

        string playerARole = _playerAIsTable ? "Miauw (MEJA)" : "Tamy (BOLA)";
        string playerBRole = _playerAIsTable ? "Tamy (BOLA)" : "Miauw (MEJA)";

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
        _timer = _roundDuration;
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
        UpdateCallout();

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
                gameUI.UpdateTiltMeter(_tableController.TiltHoldValue);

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

        float elapsed = _roundDuration - _timer;
        bool ballIsPlayerA = !_playerAIsTable;
        scoreManager.AddWin(ballIsPlayerA);
        scoreManager.RecordFinishTime(ballIsPlayerA, elapsed);

        string winner = ballIsPlayerA ? "Pemain A" : "Pemain B";
        Debug.Log("TAMY FINISH! " + winner + " (Tamy) menang ronde " + _currentRound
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
            Debug.Log("NYAWA HABIS! " + winner + " (Miauw) menang ronde " + _currentRound);

            EndRound();
        }
        else
        {
            Debug.Log("Tamy jatuh! Sisa nyawa: " + _livesRemaining);
            ballController.Inject(null);
            ballController.PlaceAtRest(_ballStartPlane);

            _isRespawning = true;
            _respawnTimer = config.respawnDelay;
        }
    }

    void OnTimeUp()
    {
        bool tableIsPlayerA = _playerAIsTable;
        scoreManager.AddWin(tableIsPlayerA);

        string winner = tableIsPlayerA ? "Pemain A" : "Pemain B";
        Debug.Log("WAKTU HABIS! " + winner + " (Miauw) menang ronde " + _currentRound);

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
        ballController.ResetTo(_ballStartPlane);
    }

    void ResetTable()
    {
        _tableController.ResetTilt();
    }

    void WireInput()
    {
        inputProvider.SetRoles(_playerAIsTable);
        _tableController.Inject(inputProvider.TableInput);
        ballController.Inject(inputProvider.BallInput);
    }

    void SetGameFrozen(bool frozen)
    {
        _calloutTimer = 0f;
        if (frozen)
        {
            SetTimeScale(0f);
            if (_tableController != null) _tableController.Inject(null);
            ballController.Inject(null);
            ballController.Freeze();
        }
        else
        {
            SetTimeScale(1f);
        }
    }
}
