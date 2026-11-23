using UnityEngine;

// Pengelola suara persisten (di grup --- PERSISTENT --- Bootstrapper). Semua pemutaran lewat fasad Sfx.
// Volume per kelompok disimpan di PlayerPrefs (siap dipakai menu Settings). Semua pewaktuan memakai waktu nyata,
// jadi suara UI dan crossfade musik tetap jalan saat Time.timeScale = 0 (jeda, layar tukar peran).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] SoundBank bank;
    [SerializeField, Range(4, 32)] int voiceCount = 16;
    [Tooltip("Lama crossfade antar musik (detik).")]
    [SerializeField] float musicFade = 1.5f;

    const string PrefPrefix = "audio.";
    const float DefaultVoiceVolume = 0.45f;

    class Voice
    {
        public AudioSource source;
        public SfxId id;
        public float startTime;
        public float busyUntil;   // suara yang ditunda belum isPlaying; tetap dianggap terpakai sampai selesai
    }

    class MusicTrack
    {
        public AudioSource source;
        public float level;     // 0..1, bergerak menuju target saat crossfade
        public float target;
        public float entryVolume;
        public float fadeSeconds = 1f;
    }

    Voice[] _voices;
    float[] _lastPlayed;
    int[] _lastClip;
    readonly float[] _busVolume = { 1f, 1f, 1f, 1f };
    float _master = 1f;
    float _pitchScale = 1f;

    MusicTrack[] _tracks;
    int _activeTrack;
    MusicId _music = MusicId.None;

    float _duckCurrent = 1f;
    float _duckAmount = 1f;
    float _duckTimer;

    public SoundBank Bank => bank;
    public MusicId CurrentMusic => _music;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        int maxId = 0;
        foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
            maxId = Mathf.Max(maxId, (int)id);
        _lastPlayed = new float[maxId + 1];
        _lastClip = new int[maxId + 1];
        for (int i = 0; i < _lastPlayed.Length; i++)
        {
            _lastPlayed[i] = -10f;
            _lastClip[i] = -1;
        }

        _voices = new Voice[voiceCount];
        for (int i = 0; i < voiceCount; i++)
            _voices[i] = new Voice { source = CreateSource("Voice " + i, false) };

        _tracks = new[]
        {
            new MusicTrack { source = CreateSource("Music A", true) },
            new MusicTrack { source = CreateSource("Music B", true) },
        };

        LoadVolumes();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        TableEvents.WarningStarted += OnWarningStarted;
        TableEvents.WarningEnded += OnWarningEnded;
        TableEvents.PunishmentStarted += OnPunishmentStarted;
        TableEvents.PunishmentEnded += OnPunishmentEnded;
    }

    void OnDisable()
    {
        TableEvents.WarningStarted -= OnWarningStarted;
        TableEvents.WarningEnded -= OnWarningEnded;
        TableEvents.PunishmentStarted -= OnPunishmentStarted;
        TableEvents.PunishmentEnded -= OnPunishmentEnded;
    }

    // ================================================================
    // Suara meja (didengar langsung dari TableEvents)
    // ================================================================

    const float WarningInterval = 0.6f;
    bool _warning;
    float _nextWarningPing;

    void OnWarningStarted()
    {
        _warning = true;
        _nextWarningPing = 0f;
    }

    void OnWarningEnded() => _warning = false;

    void OnPunishmentStarted(TablePunishment type, float duration)
    {
        _warning = false;
        Play(type == TablePunishment.Lock ? SfxId.TablePunishLock : SfxId.TablePunishReverse);
    }

    // Saat game dibekukan (ronde selesai, jeda) hukuman yang direset tidak berbunyi.
    void OnPunishmentEnded(TablePunishment type)
    {
        if (Time.timeScale > 0f) Play(SfxId.TablePunishEnd);
    }

    void UpdateWarningPing()
    {
        if (!_warning) return;
        if (Time.timeScale <= 0f) return; // jeda atau ronde selesai: tidak berbunyi
        if (Time.unscaledTime < _nextWarningPing) return;

        _nextWarningPing = Time.unscaledTime + WarningInterval;
        Play(SfxId.TableWarning);
    }

    AudioSource CreateSource(string name, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = true;
        return src;
    }

    // ================================================================
    // Efek
    // ================================================================

    public void Play(SfxId id, float volumeScale = 1f, float pitchScale = 1f, float delay = 0f)
    {
        if (id == SfxId.None || bank == null || !bank.TryGet(id, out SoundBank.Entry e)) return;
        if (e.clips == null || e.clips.Length == 0) return;

        float now = Time.unscaledTime;
        int key = (int)id;
        if (now - _lastPlayed[key] < e.cooldown) return;

        int sameVoices = 0;
        foreach (Voice v in _voices)
            if (IsBusy(v) && v.id == id) sameVoices++;
        if (sameVoices >= Mathf.Max(1, e.maxVoices)) return;

        AudioClip clip = PickClip(e, key);
        if (clip == null) return;

        _lastPlayed[key] = now;
        float pitch = Random.Range(e.pitchRange.x, e.pitchRange.y) * pitchScale * _pitchScale;
        Begin(AcquireVoice(), id, clip, e.volume * volumeScale * BusGain(e.bus), pitch, delay);
    }

    // Suara di luar bank (mis. suara kucing dari CatDefinition).
    public void PlayClip(AudioClip clip, SoundBus bus = SoundBus.Sfx, float volume = DefaultVoiceVolume, float pitch = 1f, float delay = 0f)
    {
        if (clip == null) return;
        Begin(AcquireVoice(), SfxId.None, clip, volume * BusGain(bus), pitch * _pitchScale, delay);
    }

    AudioClip PickClip(SoundBank.Entry e, int key)
    {
        int count = e.clips.Length;
        int index = Random.Range(0, count);
        if (count > 1 && index == _lastClip[key]) index = (index + 1) % count;
        _lastClip[key] = index;
        return e.clips[index];
    }

    Voice AcquireVoice()
    {
        Voice oldest = _voices[0];
        foreach (Voice v in _voices)
        {
            if (!IsBusy(v)) return v;
            if (v.startTime < oldest.startTime) oldest = v;
        }
        return oldest; // semua terpakai: suara tertua diganti
    }

    static bool IsBusy(Voice v) => v.source.isPlaying || Time.unscaledTime < v.busyUntil;

    static void Begin(Voice voice, SfxId id, AudioClip clip, float volume, float pitch, float delay)
    {
        voice.id = id;
        voice.startTime = Time.unscaledTime;
        voice.busyUntil = Time.unscaledTime + delay + clip.length / Mathf.Max(0.1f, pitch);
        AudioSource s = voice.source;
        s.Stop();
        s.clip = clip;
        s.volume = Mathf.Clamp01(volume);
        s.pitch = pitch;
        if (delay > 0f) s.PlayDelayed(delay);
        else s.Play();
    }

    // ================================================================
    // Loop (gulir bola, miring meja, fan): level dan pitch diperbarui tiap frame oleh pemiliknya.
    // Loop yang tidak diperbarui 0.15 detik memudar sendiri, kecuali hold = true (mis. ambience).
    // ================================================================

    class LoopTrack
    {
        public AudioSource source;
        public SoundBank.Entry entry;
        public float level;
        public float target;
        public float pitch = 1f;
        public float lastSet;
        public bool hold;
    }

    readonly System.Collections.Generic.Dictionary<SfxId, LoopTrack> _loops = new System.Collections.Generic.Dictionary<SfxId, LoopTrack>();
    const float LoopTimeout = 0.15f;
    const float LoopFade = 0.2f;

    public void SetLoop(SfxId id, float level, float pitch = 1f, bool hold = false)
    {
        if (bank == null || !bank.TryGet(id, out SoundBank.Entry e) || e.clips == null || e.clips.Length == 0) return;

        if (!_loops.TryGetValue(id, out LoopTrack t))
        {
            t = new LoopTrack { source = CreateSource("Loop " + id, true), entry = e };
            _loops[id] = t;
        }

        t.entry = e;
        t.target = Mathf.Clamp01(level);
        t.pitch = pitch;
        t.hold = hold;
        t.lastSet = Time.unscaledTime;

        if (t.target > 0f && !t.source.isPlaying)
        {
            t.source.clip = e.clips[0];
            t.source.loop = true;
            t.source.volume = 0f;
            t.source.pitch = pitch * _pitchScale;
            t.source.Play();
        }
    }

    // Untuk panel debug: daftar loop yang sedang bunyi (nama + level).
    public string DebugActiveLoops()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var kv in _loops)
            if (kv.Value.source.isPlaying)
                sb.Append(kv.Key).Append(' ').Append(kv.Value.level.ToString("F2")).Append("   ");
        return sb.Length == 0 ? "(tidak ada)" : sb.ToString();
    }

    public void StopLoop(SfxId id)
    {
        if (!_loops.TryGetValue(id, out LoopTrack t)) return;
        t.target = 0f;
        t.hold = false;
    }

    public void StopAllLoops()
    {
        foreach (LoopTrack t in _loops.Values)
        {
            t.target = 0f;
            t.hold = false;
        }
    }

    void UpdateLoops(float dt)
    {
        float now = Time.unscaledTime;
        foreach (LoopTrack t in _loops.Values)
        {
            if (!t.hold && now - t.lastSet > LoopTimeout) t.target = 0f;

            t.level = Mathf.MoveTowards(t.level, t.target, dt / LoopFade);
            t.source.volume = Mathf.Clamp01(t.level * t.entry.volume * BusGain(t.entry.bus));
            t.source.pitch = t.pitch * _pitchScale;

            if (t.level <= 0f && t.target <= 0f && t.source.isPlaying)
                t.source.Stop();
        }
    }

    // ================================================================
    // Ambience level: loop latar + bunyi acak sesekali (hanya saat waktu berjalan)
    // ================================================================

    // Ambience dibuat jauh di bawah efek supaya tidak terdengar sebagai dengung/gesekan terus-menerus saat diam.
    const float AmbienceLevel = 0.3f;

    LevelAmbience _ambience = LevelAmbience.None;
    float _nextAmbTick;
    float _nextAmbBubble;

    public void SetAmbience(LevelAmbience ambience)
    {
        if (ambience == _ambience) return;
        _ambience = ambience;

        if (ambience == LevelAmbience.Kitchen)
        {
            SetLoop(SfxId.AmbKitchenLoop, AmbienceLevel, 1f, true);
            _nextAmbTick = Time.unscaledTime + Random.Range(2f, 5f);
            _nextAmbBubble = Time.unscaledTime + Random.Range(1f, 3f);
        }
        else
        {
            StopLoop(SfxId.AmbKitchenLoop);
        }
    }

    void UpdateAmbience()
    {
        if (_ambience != LevelAmbience.Kitchen || Time.timeScale <= 0f) return;

        float now = Time.unscaledTime;
        if (now >= _nextAmbTick)
        {
            Play(SfxId.AmbTick, 0.7f);
            _nextAmbTick = now + Random.Range(3f, 7f);
        }
        if (now >= _nextAmbBubble)
        {
            Play(SfxId.AmbBubble, 0.8f);
            _nextAmbBubble = now + Random.Range(1.5f, 4f);
        }
    }

    // ================================================================
    // Musik
    // ================================================================

    public void PlayMusic(MusicId id, float fadeSeconds = -1f)
    {
        if (id == _music) return;
        _music = id;
        float fade = fadeSeconds >= 0f ? fadeSeconds : musicFade;

        MusicTrack old = _tracks[_activeTrack];
        old.target = 0f;
        old.fadeSeconds = Mathf.Max(0.01f, fade);

        if (id == MusicId.None || bank == null || !bank.TryGetMusic(id, out SoundBank.MusicEntry m) || m.clip == null)
            return;

        _activeTrack = 1 - _activeTrack;
        MusicTrack next = _tracks[_activeTrack];
        next.source.clip = m.clip;
        next.source.loop = true;
        next.entryVolume = m.volume;
        next.level = 0f;
        next.target = 1f;
        next.fadeSeconds = Mathf.Max(0.01f, fade);
        next.source.volume = 0f;
        next.source.Play();
    }

    // Merendahkan musik sementara (mis. di bawah jingle). amount 0..1 = pengali volume.
    public void DuckMusic(float amount, float seconds)
    {
        _duckAmount = Mathf.Clamp01(amount);
        _duckTimer = Mathf.Max(_duckTimer, seconds);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        UpdateWarningPing();
        UpdateAmbience();

        // Slow motion (mis. sorotan hukuman): semua suara ikut menurun nadanya, lalu kembali halus.
        float ts = Time.timeScale;
        float targetPitch = ts > 0.01f && ts < 0.99f ? Mathf.Lerp(0.7f, 1f, ts) : 1f;
        _pitchScale = Mathf.MoveTowards(_pitchScale, targetPitch, dt * 3f);
        UpdateLoops(dt);

        if (_duckTimer > 0f) _duckTimer -= dt;
        float duckTarget = _duckTimer > 0f ? _duckAmount : 1f;
        _duckCurrent = Mathf.MoveTowards(_duckCurrent, duckTarget, dt * 4f);

        foreach (MusicTrack t in _tracks)
        {
            t.level = Mathf.MoveTowards(t.level, t.target, dt / t.fadeSeconds);
            t.source.volume = Mathf.Clamp01(t.level * t.entryVolume * BusGain(SoundBus.Music) * _duckCurrent);
            t.source.pitch = _pitchScale;
            if (t.target <= 0f && t.level <= 0f && t.source.isPlaying)
                t.source.Stop();
        }
    }

    // ================================================================
    // Volume (disimpan di PlayerPrefs)
    // ================================================================

    public float MasterVolume
    {
        get => _master;
        set
        {
            _master = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefPrefix + "master", _master);
        }
    }

    public float GetBusVolume(SoundBus bus) => _busVolume[(int)bus];

    public void SetBusVolume(SoundBus bus, float value)
    {
        _busVolume[(int)bus] = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefPrefix + bus, _busVolume[(int)bus]);
    }

    float BusGain(SoundBus bus) => _busVolume[(int)bus] * _master;

    void LoadVolumes()
    {
        _master = PlayerPrefs.GetFloat(PrefPrefix + "master", 1f);
        foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
            _busVolume[(int)bus] = PlayerPrefs.GetFloat(PrefPrefix + bus, 1f);
    }
}

// Fasad statis: aman dipanggil dari mana saja (tidak melakukan apa-apa bila AudioManager belum ada).
public static class Sfx
{
    public static void Play(SfxId id, float volume = 1f, float pitch = 1f, float delay = 0f)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id, volume, pitch, delay);
    }

    public static void PlayVoice(AudioClip clip, float delay = 0f)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClip(clip, SoundBus.Sfx, delay: delay);
    }

    public static void Music(MusicId id, float fadeSeconds = -1f)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(id, fadeSeconds);
    }

    // Loop yang pemiliknya memperbarui tiap frame (gulir bola, miring meja, fan).
    public static void SetLoop(SfxId id, float level, float pitch = 1f)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetLoop(id, level, pitch);
    }

    public static void StopLoops()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.StopAllLoops();
    }

    public static void Ambience(LevelAmbience ambience)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetAmbience(ambience);
    }

    public static void DuckMusic(float amount, float seconds)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.DuckMusic(amount, seconds);
    }
}
