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

    public void Play(SfxId id, float volumeScale = 1f, float pitchScale = 1f)
    {
        if (id == SfxId.None || bank == null || !bank.TryGet(id, out SoundBank.Entry e)) return;
        if (e.clips == null || e.clips.Length == 0) return;

        float now = Time.unscaledTime;
        int key = (int)id;
        if (now - _lastPlayed[key] < e.cooldown) return;

        int sameVoices = 0;
        foreach (Voice v in _voices)
            if (v.source.isPlaying && v.id == id) sameVoices++;
        if (sameVoices >= Mathf.Max(1, e.maxVoices)) return;

        AudioClip clip = PickClip(e, key);
        if (clip == null) return;

        _lastPlayed[key] = now;
        float pitch = Random.Range(e.pitchRange.x, e.pitchRange.y) * pitchScale * _pitchScale;
        Begin(AcquireVoice(), id, clip, e.volume * volumeScale * BusGain(e.bus), pitch);
    }

    // Suara di luar bank (mis. suara kucing dari CatDefinition).
    public void PlayClip(AudioClip clip, SoundBus bus = SoundBus.Sfx, float volume = DefaultVoiceVolume, float pitch = 1f)
    {
        if (clip == null) return;
        Begin(AcquireVoice(), SfxId.None, clip, volume * BusGain(bus), pitch * _pitchScale);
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
            if (!v.source.isPlaying) return v;
            if (v.startTime < oldest.startTime) oldest = v;
        }
        return oldest; // semua terpakai: suara tertua diganti
    }

    static void Begin(Voice voice, SfxId id, AudioClip clip, float volume, float pitch)
    {
        voice.id = id;
        voice.startTime = Time.unscaledTime;
        AudioSource s = voice.source;
        s.Stop();
        s.clip = clip;
        s.volume = Mathf.Clamp01(volume);
        s.pitch = pitch;
        s.Play();
    }

    // Pengali pitch global untuk suara baru (mis. slow motion hukuman). 1 = normal.
    public void SetPitchScale(float scale) => _pitchScale = Mathf.Clamp(scale, 0.25f, 2f);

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

        if (_duckTimer > 0f) _duckTimer -= dt;
        float duckTarget = _duckTimer > 0f ? _duckAmount : 1f;
        _duckCurrent = Mathf.MoveTowards(_duckCurrent, duckTarget, dt * 4f);

        foreach (MusicTrack t in _tracks)
        {
            t.level = Mathf.MoveTowards(t.level, t.target, dt / t.fadeSeconds);
            t.source.volume = Mathf.Clamp01(t.level * t.entryVolume * BusGain(SoundBus.Music) * _duckCurrent);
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
    public static void Play(SfxId id, float volume = 1f, float pitch = 1f)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id, volume, pitch);
    }

    public static void PlayVoice(AudioClip clip)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClip(clip, SoundBus.Sfx);
    }

    public static void Music(MusicId id, float fadeSeconds = -1f)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(id, fadeSeconds);
    }

    public static void DuckMusic(float amount, float seconds)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.DuckMusic(amount, seconds);
    }
}
