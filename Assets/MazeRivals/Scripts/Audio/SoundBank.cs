using System.Collections.Generic;
using UnityEngine;

// Peta ID suara -> clip dan pengaturan pemutaran. Diisi alat editor "Build Sound Bank" dari Assets/Audio
// (hanya clip yang diperbarui; volume dan pengaturan lain yang kamu ubah manual tidak ditimpa).
[CreateAssetMenu(fileName = "SoundBank", menuName = "Maze Rivals/Sound Bank")]
public class SoundBank : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public SfxId id;
        [Tooltip("Variasi. Satu dipilih acak tiap pemutaran (tidak sama dua kali berturut-turut).")]
        public AudioClip[] clips;
        [Range(0f, 1.5f)] public float volume = 1f;
        [Tooltip("Rentang pitch acak. (1, 1) = tanpa variasi. Jangan dipakai untuk suara bernada (jingle).")]
        public Vector2 pitchRange = Vector2.one;
        [Tooltip("Jeda minimal antar pemutaran (detik) supaya tabrakan beruntun tidak menumpuk.")]
        public float cooldown = 0.05f;
        [Tooltip("Jumlah maksimal suara sama yang boleh berbunyi bersamaan.")]
        public int maxVoices = 2;
        public SoundBus bus = SoundBus.Sfx;
    }

    [System.Serializable]
    public class MusicEntry
    {
        public MusicId id;
        public AudioClip clip;
        [Range(0f, 1.5f)] public float volume = 0.6f;
    }

    public List<Entry> entries = new List<Entry>();
    public List<MusicEntry> music = new List<MusicEntry>();

    Dictionary<SfxId, Entry> _lookup;
    Dictionary<MusicId, MusicEntry> _musicLookup;

    public bool TryGet(SfxId id, out Entry entry)
    {
        if (_lookup == null) Rebuild();
        return _lookup.TryGetValue(id, out entry);
    }

    public bool TryGetMusic(MusicId id, out MusicEntry entry)
    {
        if (_musicLookup == null) Rebuild();
        return _musicLookup.TryGetValue(id, out entry);
    }

    void OnEnable() => _lookup = null;
    void OnValidate() => _lookup = null;

    void Rebuild()
    {
        _lookup = new Dictionary<SfxId, Entry>();
        foreach (Entry e in entries)
            if (e != null) _lookup[e.id] = e;

        _musicLookup = new Dictionary<MusicId, MusicEntry>();
        foreach (MusicEntry m in music)
            if (m != null) _musicLookup[m.id] = m;
    }
}
