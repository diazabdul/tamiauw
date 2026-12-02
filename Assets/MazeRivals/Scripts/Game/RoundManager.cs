using UnityEngine;

public enum GameState { Idle, WaitingToStart, Playing, SwapScreen, MatchEnd, Paused, Intro, Celebration }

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

    void OnDestroy() => SkillRules.Enabled = true;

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

    string _recordKey;
    LevelData _levelData;
    RoundIntro _intro;
    RoundCelebration _celebration;
    bool _roundWinnerIsA;

    public void OnLevelLoaded(LevelData level)
    {
        _recordKey = level.levelName;
        _levelData = level;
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
        SkillRules.Enabled = level.skillsEnabled;
        Sfx.Ambience(level.ambience);

        // Bind zones
        BindZones();
        StartPad.Ensure(surface, _ballStartPlane);   // penanda titik start bola

        // Show ball, lalu hubungkan ke dunia 2D level ini
        ballController.gameObject.SetActive(true);
        _planeWorld = Plane2DWorld.Create(surface, config, ballController.Radius);
        ballController.BindLevel(surface, _planeWorld, _finishZone);

        if (gameUI != null) gameUI.gameObject.SetActive(true);

        scoreManager.Reset();
        Debug.Log("[RoundManager] OnLevelLoaded " + level.levelName + " isTutorial=" + level.isTutorial, level);
        if (level.isTutorial) { RunTutorial(surface); return; }
        StartMatch();
    }

    TutorialDirector _tutorial;

    // Level 0: tidak ada match. Bola dan meja dijalankan autopilot oleh TutorialDirector.
    void RunTutorial(TableSurface surface)
    {
        _state = GameState.Intro;
        gameUI.HideAll();
        gameUI.gameObject.SetActive(false);   // tutorial tanpa HUD pertandingan
        SetTimeScale(1f);
        ResetTable();
        UpdateBallColor();
        ballController.PlaceAtRest(_ballStartPlane);
        CatStageEvents.RaiseRoundStarted(true);
        ApplyPlayerIdentity();
        if (_tutorial == null) _tutorial = gameObject.AddComponent<TutorialDirector>();
        _tutorial.Run(ballController, _tableController, surface, FinishTutorial);
    }

    void FinishTutorial()
    {
        GameSettings.SetTutorialSeen(GameSceneLoader.TutorialPart);
        GameSceneLoader loader = GameSceneLoader.Instance;
        LevelData next = GameSceneLoader.AfterTutorial;
        GameSceneLoader.AfterTutorial = null;
        if (next != null && loader != null)
        {
            OnLevelUnloading();
            loader.LoadLevel(next);
        }
        else
        {
            ReturnToMenu(GameSceneLoader.TutorialReturnScreen);
        }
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
        if (_finishZone != null && _finishZone.GetComponentInChildren<FinishFlag>() == null)
            _finishZone.gameObject.AddComponent<FinishFlag>();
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
        if (_intro != null) _intro.Cancel();
        if (_tutorial != null) _tutorial.Cancel();
        Sfx.StopLoops();
        Sfx.Ambience(LevelAmbience.None);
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
        if (_intro != null) _intro.Cancel();
        _currentRound = 0;
        _playerAIsTable = true;
        scoreManager.Reset();
        ShowSwapScreen();
    }

    void ShowSwapScreen()
    {
        _state = GameState.SwapScreen;
        SetGameFrozen(true);

        GameSceneLoader loader = GameSceneLoader.Instance;
        MatchSetup match = loader != null ? loader.Match : null;
        if (match != null) match.EnsureDefaults(loader.Cats);

        _swapSoundTimer = _currentRound == 0 ? -1f : SwapSoundDelay;
        gameUI.ShowSwapScreen(_currentRound == 0, _currentRound + 1, config.roundsPerMatch, _playerAIsTable,
            match != null ? match.A : null, match != null ? match.B : null,
            _levelData != null ? _levelData.levelName : null, scoreManager.ScoreA, scoreManager.ScoreB,
            MatchRules.DeuceNumber(_currentRound + 1, config.roundsPerMatch), config.deucePairs * 2);
        gameUI.UpdateScore(scoreManager.ScoreA, scoreManager.ScoreB);
    }

    // Dari layar peran: masuk ke intro ronde (fly-in, bola muncul, hitung mundur), lalu BeginPlaying dipanggil saat GO.
    void StartRound()
    {
        bool firstRound = _currentRound == 0;
        _state = GameState.Intro;

        // Panduan singkat tampil sekali sebelum match pertama (bisa dilewati; dibuka lagi dari menu Pause).
        if (firstRound && !GameSettings.HowToPlaySeen)
        {
            HowToPlayOverlay.Open(StartRound);
            return;
        }
        gameUI.HideAll();
        SetTimeScale(1f);   // efek dunia (api, gelembung, dll) tetap hidup selama intro; input masih terkunci

        ResetTable();
        UpdateBallColor();
        ballController.PlaceAtRest(_ballStartPlane);
        CatStageEvents.RaiseRoundStarted(_playerAIsTable);

        gameUI.UpdateRound(_currentRound + 1, config.roundsPerMatch);
        gameUI.UpdatePlayerPanels(_playerAIsTable);
        ApplyPlayerIdentity();
        gameUI.UpdateTimer(_roundDuration);
        gameUI.UpdateLives(config.ballLives);

        if (_intro == null) _intro = gameObject.AddComponent<RoundIntro>();
        _intro.Run(this, ballController.gameObject, firstRound, _levelData, _currentRound + 1, config.roundsPerMatch,
                   () => Input.GetKeyDown(KeyCode.Space) || ConfirmPressed(), BeginPlaying);
    }

    void BeginPlaying()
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

        _intenseMusic = false;
        _lastTickSecond = 99;
        _swapSoundTimer = -1f;
        Sfx.Music(MusicId.Game);
        Sfx.Play(SfxId.RoundStart);

        gameUI.HideAll();
        gameUI.UpdateRound(_currentRound, config.roundsPerMatch);
        gameUI.UpdatePlayerPanels(_playerAIsTable);
        ApplyPlayerIdentity();
        gameUI.UpdateTimer(_timer);
        gameUI.UpdateLives(_livesRemaining);
        gameUI.UpdateTrapCooldown(0f, config.trapCooldown);
        gameUI.UpdateBoostCooldown(0f, config.boostCooldown);

        SetGameFrozen(false);
    }

    // Warna bola mengikuti aksen kucing pemain yang sedang jadi bola. Tanpa kucing, jatuh ke material lama.
    void UpdateBallColor()
    {
        bool ballIsPlayerA = !_playerAIsTable;
        var renderer = ballController.GetComponent<Renderer>();
        if (renderer == null) return;

        GameSceneLoader loader = GameSceneLoader.Instance;
        PlayerSlot slot = loader != null ? loader.Match.Get(ballIsPlayerA) : null;

        if (slot != null && slot.cat != null)
        {
            Material baseMat = ballMatPlayerA != null ? ballMatPlayerA : ballMatPlayerB;
            if (baseMat != null) renderer.sharedMaterial = baseMat;

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_Color", slot.cat.accentColor);
            renderer.SetPropertyBlock(block);
            return;
        }

        renderer.SetPropertyBlock(null);
        Material mat = ballIsPlayerA ? ballMatPlayerA : ballMatPlayerB;
        if (mat != null) renderer.sharedMaterial = mat;
    }

    void ApplyPlayerIdentity()
    {
        GameSceneLoader loader = GameSceneLoader.Instance;
        if (loader == null) return;

        loader.Match.EnsureDefaults(loader.Cats);
        gameUI.ApplyIdentity(loader.Match.A, loader.Match.B);
    }

    // ================================================================
    // Jeda
    // ================================================================

    float _pausedTimeScale = 1f;
    bool _intenseMusic;

    // Suara
    bool _roundBallWon;
    int _lastTickSecond = 99;
    float _swapSoundTimer = -1f;

    const float MatchEndInputDelay = 0.5f;
    float _matchEndInputTime;
    const float SwapSoundDelay = 1.7f; // setelah jingle hasil ronde selesai

    void PauseGame()
    {
        PauseMenuUI menu = gameUI != null ? gameUI.PauseMenu : null;
        if (menu == null) return;

        _state = GameState.Paused;
        _pausedTimeScale = Time.timeScale;
        SetTimeScale(0f);

        // Input dilepas supaya tombol skill tidak tertekan saat menu terbuka.
        if (_tableController != null) _tableController.Inject(null);
        ballController.Inject(null);

        menu.Open(ResumeGame, RestartMatch, () => ReturnToMenu(MenuScreen.Home));
    }

    void ResumeGame()
    {
        if (_state != GameState.Paused) return;

        gameUI.PauseMenu.Close();
        Sfx.Play(SfxId.UiPauseClose);
        _state = GameState.Playing;
        SetTimeScale(_pausedTimeScale);

        if (!_isRespawning) WireInput();
    }

    // Mengulang match dari awal dengan kucing dan level yang sama.
    void RestartMatch()
    {
        gameUI.PauseMenu.Close();
        _calloutTimer = 0f;
        _tableController.ResetSkill();
        ballController.ResetSkill();
        StartMatch();
    }

    void Update()
    {
        if (_state != GameState.Paused) UpdateCallout();

        switch (_state)
        {
            case GameState.Idle:
                break;

            case GameState.Intro:
                break;   // RoundIntro mengatur urutannya

            case GameState.Paused:
                gameUI.PauseMenu.Tick(inputProvider != null ? inputProvider.MenuAny : null);
                break;

            case GameState.SwapScreen:
                if (_swapSoundTimer > 0f)
                {
                    _swapSoundTimer -= Time.unscaledDeltaTime;
                    if (_swapSoundTimer <= 0f) Sfx.Play(SfxId.RoundSwap);
                }

                // Tiap pemain menekan tombolnya sendiri; layar menutup setelah keduanya siap.
                if (gameUI.TickSwapScreen(inputProvider != null ? inputProvider.MenuA : null,
                                          inputProvider != null ? inputProvider.MenuB : null))
                    StartRound();
                break;

            case GameState.Playing:
                if (inputProvider != null && inputProvider.MenuAny.BackPressed)
                {
                    PauseGame();
                    break;
                }

                _timer -= Time.deltaTime;

                // 10 detik terakhir: musik beralih ke versi intens.
                if (!_intenseMusic && _timer <= 10f && _roundDuration > 10f)
                {
                    _intenseMusic = true;
                    Sfx.Music(MusicId.GameIntense);
                }

                PlayTimerTick();

                gameUI.UpdateTimer(_timer);
                gameUI.UpdateTrapCooldown(_tableController.TrapCooldownRemaining, config.trapCooldown);
                gameUI.UpdateBoostCooldown(ballController.BoostCooldownRemaining, config.boostCooldown);
                gameUI.UpdateTiltMeter(_tableController.TiltHoldValue);

                if (_isRespawning)
                {
                    _respawnTimer -= Time.deltaTime;
                    if (_respawnTimer <= 0f)
                    {
                        _isRespawning = false;
                        ResetBall();
                        BallSpawnFx.Play(ballController.gameObject, false);   // efek muncul + suara respawn
                        WireInput();
                    }
                }

                if (_timer <= 0f)
                    OnTimeUp();
                break;

            case GameState.MatchEnd:
                // Jeda singkat supaya tombol yang masih ditekan di akhir ronde tidak langsung memilih.
                if (Time.unscaledTime < _matchEndInputTime) break;

                // Main lagi kembali ke pemilihan kucing (seperti game fighting).
                // Keyboard: R / Esc. Controller: Skill (Play again) / Back (Main menu).
                if (Input.GetKeyDown(KeyCode.R) || ConfirmPressed())
                    ReturnToMenu(MenuScreen.CatSelect);
                else if (Input.GetKeyDown(KeyCode.Escape) || (inputProvider != null && inputProvider.MenuAny.BackPressed))
                    ReturnToMenu(MenuScreen.Home);
                break;
        }
    }

    // Tik tiap detik di 10 detik terakhir; 3 detik terakhir lebih mendesak.
    void PlayTimerTick()
    {
        int second = Mathf.CeilToInt(_timer);
        if (second == _lastTickSecond || second > 10 || second <= 0) return;

        _lastTickSecond = second;
        Sfx.Play(second <= 3 ? SfxId.RoundTickUrgent : SfxId.RoundTick);
    }

    // Jingle hasil ronde (atau match di ronde terakhir). Bola menang: jingle menunggu suara finish selesai.
    // Dua pemain berbagi layar, jadi: bola finish = menang, meja menang = jingle lucu "kalah".
    void PlayRoundEndSound(MatchDecision decision)
    {
        float delay = _roundBallWon ? 0.9f : 0.2f;

        if (decision.Over)
        {
            Sfx.Play(decision.outcome == MatchOutcome.Draw ? SfxId.MatchDraw : SfxId.MatchWin, 1f, 1f, delay);
            Sfx.DuckMusic(0.3f, 3.5f);
            return;
        }

        Sfx.Play(_roundBallWon ? SfxId.RoundWin : SfxId.RoundLose, 1f, 1f, delay);
        Sfx.DuckMusic(0.35f, 2.4f);
    }

    // Konfirmasi dari perangkat mana pun (keyboard atau Arduino).
    bool ConfirmPressed() => inputProvider != null && inputProvider.MenuAny.ConfirmPressed;

    void ReturnToMenu(MenuScreen screen)
    {
        OnLevelUnloading();
        if (GameSceneLoader.Instance != null)
            GameSceneLoader.Instance.LoadMainMenu(screen);
    }

    public void OnBallFinish()
    {
        if (_state != GameState.Playing || _isRespawning) return;

        if (particleEffects != null)
            particleEffects.PlayFinishEffect(ballController.transform.position);

        float elapsed = _roundDuration - _timer;
        bool ballIsPlayerA = !_playerAIsTable;
        scoreManager.AddWin(ballIsPlayerA);
        _roundWinnerIsA = ballIsPlayerA;
        scoreManager.RecordFinishTime(ballIsPlayerA, elapsed);
        LevelRecords.Submit(_recordKey, elapsed);

        string winner = ballIsPlayerA ? "Pemain A" : "Pemain B";
        Debug.Log("BALL FINISH! " + winner + " (BALL) menang ronde " + _currentRound
            + " dalam " + elapsed.ToString("F1") + " detik");

        _roundBallWon = true;
        Sfx.Play(SfxId.BallFinish);
        gameUI.ShowRoundOutcome(ballIsPlayerA);
        CatStageEvents.RaiseRoundEnded(false);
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
            _roundWinnerIsA = tableIsPlayerA;

            string winner = tableIsPlayerA ? "Pemain A" : "Pemain B";
            Debug.Log("NYAWA HABIS! " + winner + " (TABLE) menang ronde " + _currentRound);

            _roundBallWon = false;
            gameUI.ShowRoundOutcome(tableIsPlayerA);
            CatStageEvents.RaiseRoundEnded(true);
            EndRound();
        }
        else
        {
            Sfx.Play(SfxId.LifeLost);
            Debug.Log("Bola jatuh! Sisa nyawa: " + _livesRemaining);
            gameUI.FlashExpression(!_playerAIsTable, CatExpression.Panic, 1.2f);
            CatStageEvents.RaiseBallFell();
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
        _roundWinnerIsA = tableIsPlayerA;

        string winner = tableIsPlayerA ? "Pemain A" : "Pemain B";
        Debug.Log("WAKTU HABIS! " + winner + " (TABLE) menang ronde " + _currentRound);

        _roundBallWon = false;
        gameUI.ShowRoundOutcome(tableIsPlayerA);
        CatStageEvents.RaiseRoundEnded(true);
        EndRound();
    }

    void EndRound()
    {
        SetGameFrozen(true);
        _tableController.ResetSkill();
        gameUI.UpdateScore(scoreManager.ScoreA, scoreManager.ScoreB);

        // Aturan menang (menang lebih awal, deuce, batas deuce) ada di MatchRules.
        MatchDecision decision = MatchRules.Evaluate(scoreManager.ScoreA, scoreManager.ScoreB, _currentRound,
            config.roundsPerMatch, config.deucePairs, scoreManager.TotalFinishTimeA, scoreManager.TotalFinishTimeB);
        PlayRoundEndSound(decision);

        // Seri penuh: langsung ke hasil tanpa selebrasi.
        if (decision.outcome == MatchOutcome.Draw) { ContinueOrEnd(decision); return; }

        // Selebrasi dulu (singkat tiap ronde, panjang di akhir match), baru layar peran / hasil.
        _state = GameState.Celebration;
        bool winnerIsA = decision.Over ? decision.outcome == MatchOutcome.WinA : _roundWinnerIsA;
        RunCelebration(decision.Over, winnerIsA, () =>
        {
            SetGameFrozen(true);
            ContinueOrEnd(decision);
        });
    }

    void RunCelebration(bool matchEnd, bool winnerIsA, System.Action onDone)
    {
        GameSceneLoader loader = GameSceneLoader.Instance;
        MatchSetup match = loader != null ? loader.Match : null;
        PlayerSlot slot = match != null ? match.Get(winnerIsA) : null;

        var info = new RoundCelebration.Info
        {
            matchEnd = matchEnd,
            winnerIsBallCat = winnerIsA == !_playerAIsTable,   // pemenang sedang menjadi bola?
            winnerName = slot != null && !string.IsNullOrWhiteSpace(slot.nickname) ? slot.nickname : (winnerIsA ? "Player A" : "Player B"),
            scoreText = winnerIsA ? scoreManager.ScoreA + " - " + scoreManager.ScoreB : scoreManager.ScoreB + " - " + scoreManager.ScoreA,
            accent = slot != null && slot.cat != null ? slot.cat.accentColor : Color.white
        };
        if (_celebration == null) _celebration = gameObject.AddComponent<RoundCelebration>();
        _celebration.Run(info, () => ConfirmPressed(), SetTimeScale, a => gameUI.SetHudAlpha(a), onDone);
    }

    // Layar hasil match kalau sudah selesai; kalau belum, tukar peran dan tampilkan layar peran ronde berikutnya.
    void ContinueOrEnd(MatchDecision decision)
    {
        if (decision.Over)
        {
            _state = GameState.MatchEnd;
            _matchEndInputTime = Time.unscaledTime + MatchEndInputDelay;
            GameSceneLoader loader = GameSceneLoader.Instance;
            MatchSetup match = loader != null ? loader.Match : null;
            gameUI.ShowMatchResults(match != null ? match.A : null, match != null ? match.B : null,
                scoreManager.ScoreA, scoreManager.ScoreB, scoreManager.BestFinishA, scoreManager.BestFinishB,
                decision.PlayerAWon, decision.reason);
        }
        else
        {
            _playerAIsTable = !_playerAIsTable;
            ShowSwapScreen();
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // ---------------- alat uji (panel debug F9, MatchDebugPanel) ----------------
    public GameState DebugState => _state;
    public int DebugRoundsPlayed => _currentRound;
    public bool DebugPlayerAIsTable => _playerAIsTable;
    public int DebugRegulation => config.roundsPerMatch;
    public int DebugDeucePairs => config.deucePairs;
    public ScoreManager DebugScore => scoreManager;

    // Langsung ke kondisi skor tertentu seolah ronde terakhir baru selesai: menampilkan layar hasil atau layar ronde berikutnya.
    public void DebugApplyState(int scoreA, int scoreB, int roundsPlayed, float totalTimeA, float totalTimeB)
    {
        if (_tableController == null || ballController == null) return;
        if (_intro != null) _intro.Cancel();
        scoreManager.DebugSet(scoreA, scoreB, totalTimeA, totalTimeB);
        _currentRound = roundsPlayed;
        _playerAIsTable = roundsPlayed % 2 == 1;   // peran ronde yang baru selesai (ronde 1: A meja); ContinueOrEnd menukarnya
        SetGameFrozen(true);
        gameUI.UpdateScore(scoreManager.ScoreA, scoreManager.ScoreB);
        MatchDecision d = MatchRules.Evaluate(scoreA, scoreB, roundsPlayed, config.roundsPerMatch, config.deucePairs, totalTimeA, totalTimeB);
        _roundBallWon = true;
        PlayRoundEndSound(d);
        ContinueOrEnd(d);
    }

    // Menangkan ronde yang sedang berjalan untuk pemain tertentu lewat jalur asli (efek dan suara ikut jalan).
    public void DebugForceRoundWin(bool playerAWins)
    {
        if (_state != GameState.Playing) return;
        bool aIsBall = !_playerAIsTable;
        if (playerAWins == aIsBall) OnBallFinish();
        else OnTimeUp();
    }

    // Pratinjau selebrasi tanpa mengubah alur match.
    public void DebugPreviewCelebration(bool matchEnd)
    {
        RunCelebration(matchEnd, true, () => { SetTimeScale(1f); gameUI.SetHudAlpha(1f); });
    }

    // Lewati layar peran (anggap kedua pemain siap).
    public void DebugSkipSwapScreen()
    {
        if (_state == GameState.SwapScreen) StartRound();
    }
#endif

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
