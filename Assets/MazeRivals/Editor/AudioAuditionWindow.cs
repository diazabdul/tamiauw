using UnityEditor;
using UnityEngine;

// Jendela untuk mendengarkan dan menyetel suara tanpa memainkan game. Dibuka/ditutup lewat menu
// Tools > Maze Rivals > Audio > Audition Window (bertanda centang saat terbuka), atau tutup seperti jendela biasa.
// Saat Play Mode aktif, suara dimainkan lewat AudioManager sungguhan (termasuk volume kelompok dan musik).
public class AudioAuditionWindow : EditorWindow
{
    const string MenuPath = "Tools/Maze Rivals/Audio/Audition Window";

    SoundBank _bank;
    Vector2 _scroll;
    string _filter = "";
    AudioSource _preview;

    [MenuItem(MenuPath, priority = 83)]
    static void Toggle()
    {
        if (HasOpenInstances<AudioAuditionWindow>())
            GetWindow<AudioAuditionWindow>().Close();
        else
            GetWindow<AudioAuditionWindow>("Audio Audition").minSize = new Vector2(380f, 300f);
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, HasOpenInstances<AudioAuditionWindow>());
        return true;
    }

    void OnEnable()
    {
        _bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioBankBuilder.BankPath);
    }

    void OnDisable()
    {
        StopPreview();
        if (_preview != null) DestroyImmediate(_preview.gameObject);
    }

    void OnGUI()
    {
        DrawToolbar();

        if (_bank == null)
        {
            EditorGUILayout.HelpBox("SoundBank belum ada. Klik 'Build Sound Bank'.", MessageType.Info);
            return;
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        EditorGUILayout.LabelField("Musik", EditorStyles.boldLabel);
        foreach (SoundBank.MusicEntry m in _bank.music)
            if (m != null && Matches(m.id.ToString())) DrawMusic(m);

        foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
        {
            if (bus == SoundBus.Music) continue;

            bool header = false;
            foreach (SoundBank.Entry e in _bank.entries)
            {
                if (e == null || e.bus != bus || !Matches(e.id.ToString())) continue;
                if (!header)
                {
                    EditorGUILayout.Space(6);
                    EditorGUILayout.LabelField(bus.ToString(), EditorStyles.boldLabel);
                    header = true;
                }
                DrawEntry(e);
            }
        }

        EditorGUILayout.EndScrollView();
    }

    void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Build Sound Bank", EditorStyles.toolbarButton))
        {
            _bank = AudioBankBuilder.Build();
        }
        if (GUILayout.Button("Stop", EditorStyles.toolbarButton, GUILayout.Width(50f)))
        {
            StopPreview();
            if (Application.isPlaying && AudioManager.Instance != null) AudioManager.Instance.PlayMusic(MusicId.None, 0.3f);
        }
        GUILayout.Space(6f);
        _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);
        EditorGUILayout.EndHorizontal();

        if (Application.isPlaying && AudioManager.Instance != null)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Volume (game):", GUILayout.Width(95f));
            AudioManager mgr = AudioManager.Instance;
            mgr.MasterVolume = LabeledSlider("Master", mgr.MasterVolume);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
                mgr.SetBusVolume(bus, LabeledSlider(bus.ToString(), mgr.GetBusVolume(bus)));
            EditorGUILayout.EndHorizontal();
        }
    }

    static float LabeledSlider(string label, float value)
    {
        EditorGUILayout.LabelField(label, GUILayout.Width(label.Length * 7f + 8f));
        return GUILayout.HorizontalSlider(value, 0f, 1f, GUILayout.MinWidth(40f));
    }

    bool Matches(string name) =>
        string.IsNullOrEmpty(_filter) || name.IndexOf(_filter, System.StringComparison.OrdinalIgnoreCase) >= 0;

    void DrawEntry(SoundBank.Entry e)
    {
        EditorGUILayout.BeginHorizontal();

        int variants = e.clips != null ? e.clips.Length : 0;
        EditorGUILayout.LabelField(e.id + (variants > 1 ? "  (" + variants + ")" : ""), GUILayout.Width(150f));

        using (new EditorGUI.DisabledScope(variants == 0))
        {
            if (GUILayout.Button("Play", GUILayout.Width(46f)))
                PlayEntry(e);
        }
        if (variants == 0) GUILayout.Label("tanpa clip", EditorStyles.miniLabel, GUILayout.Width(60f));

        EditorGUI.BeginChangeCheck();
        float volume = EditorGUILayout.Slider(e.volume, 0f, 1.5f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(_bank, "Ubah volume suara");
            e.volume = volume;
            EditorUtility.SetDirty(_bank);
        }

        EditorGUILayout.EndHorizontal();
    }

    void DrawMusic(SoundBank.MusicEntry m)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(m.id.ToString(), GUILayout.Width(150f));

        using (new EditorGUI.DisabledScope(m.clip == null))
        {
            if (GUILayout.Button("Play", GUILayout.Width(46f)))
            {
                if (Application.isPlaying && AudioManager.Instance != null)
                    AudioManager.Instance.PlayMusic(m.id, 0.5f);
                else
                    PlayPreview(m.clip, m.volume, 1f, true);
            }
        }

        EditorGUI.BeginChangeCheck();
        float volume = EditorGUILayout.Slider(m.volume, 0f, 1.5f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(_bank, "Ubah volume musik");
            m.volume = volume;
            EditorUtility.SetDirty(_bank);
            if (_preview != null && _preview.isPlaying) _preview.volume = Mathf.Clamp01(volume);
        }
        EditorGUILayout.EndHorizontal();
    }

    void PlayEntry(SoundBank.Entry e)
    {
        if (Application.isPlaying && AudioManager.Instance != null)
        {
            AudioManager.Instance.Play(e.id);
            return;
        }

        AudioClip clip = e.clips[Random.Range(0, e.clips.Length)];
        PlayPreview(clip, e.volume, Random.Range(e.pitchRange.x, e.pitchRange.y), false);
    }

    // Mode Edit: AudioSource tersembunyi (tanpa AudioMixer; volume dan pitch sesuai entri bank).
    void PlayPreview(AudioClip clip, float volume, float pitch, bool loop)
    {
        if (clip == null) return;
        if (_preview == null)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags("AudioAuditionPreview", HideFlags.HideAndDontSave, typeof(AudioSource));
            _preview = go.GetComponent<AudioSource>();
            _preview.playOnAwake = false;
            _preview.spatialBlend = 0f;
        }

        _preview.Stop();
        _preview.clip = clip;
        _preview.volume = Mathf.Clamp01(volume);
        _preview.pitch = pitch;
        _preview.loop = loop;
        _preview.Play();
    }

    void StopPreview()
    {
        if (_preview != null) _preview.Stop();
    }
}
