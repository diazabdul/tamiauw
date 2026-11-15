using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Kucing pemain Meja yang berdiri di samping papan. Satu model dipakai untuk keempat kucing:
// perbedaan hanya material. Posisi mengikuti peran (Pemain A di sisi panel kiri, B di kanan),
// naik-turun mengikuti tepi papan, dan animasinya dicampur dari kemiringan papan lewat Playables
// (tanpa Animator Controller, jadi tidak perlu aset .controller).
public class TableCatPresenter : MonoBehaviour
{
    [Serializable]
    public struct CatMaterial
    {
        public string id;       // sama dengan CatDefinition.id: jahe, kopi, susu, awan
        public Material material;
    }

    public enum Pose { Idle, Tekan, Angkat, Guncang, Senang, Panik }

    [Header("Referensi (diisi oleh Tools > Maze Rivals > Tambah Kucing Meja)")]
    public Transform tablePivot;
    public Animator animator;
    public Renderer[] renderers;
    public GameObject eyesNormal;
    public GameObject eyesHappy;
    public GameObject eyesPanic;
    public AnimationClip[] clips;
    public CatMaterial[] catMaterials;
    public Material outlineMaterial;

    [Header("Penempatan (relatif terhadap MejaPivot)")]
    [Tooltip("Posisi kucing Pemain A (sisi panel kiri layar = +X). Y relatif terhadap pivot meja.")]
    public Vector3 slotA = new Vector3(13.9f, -0.2f, 3.5f);
    [Tooltip("Posisi kucing Pemain B (sisi panel kanan layar = -X).")]
    public Vector3 slotB = new Vector3(-13.9f, -0.2f, 3.5f);
    [Tooltip("Seberapa jauh kucing menghadap kamera (derajat) dari menghadap tengah papan.")]
    public float yawTowardCamera = 30f;
    [Tooltip("Jarak tepi papan dari pusat, dipakai untuk membaca naik-turunnya tepi.")]
    public float boardEdgeX = 12.9f;

    [Header("Gerak")]
    [Tooltip("Berapa persen naik-turun tepi papan yang diikuti badan kucing.")]
    [Range(0f, 0.5f)] public float followY = 0.12f;
    [Tooltip("Derajat condong ke depan per 1 unit tepi papan turun.")]
    public float leanPerUnit = 4f;
    [Tooltip("Naik-turun tepi (unit) yang dianggap penuh untuk pose Tekan/Angkat.")]
    public float fullEdgeDelta = 1.8f;
    public float blendSpeed = 9f;

    static readonly string[] PoseNames = { "Idle", "Tekan", "Angkat", "Guncang", "Senang", "Panik" };
    const int PoseCount = 6;

    PlayableGraph _graph;
    AnimationMixerPlayable _mixer;
    AnimationClipPlayable[] _playables;
    AnimationClip[] _byPose;
    float[] _weights = new float[PoseCount];
    float _clock;

    bool _sideA = true;
    Pose _override = Pose.Idle;
    float _overrideTimer;
    float _baseYaw;
    Vector3 _slot;
    float _edgeSign = 1f;
    bool _graphReady;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        BuildGraph();
    }

    void Start()
    {
        if (tablePivot == null)
        {
            GameObject go = GameObject.Find("MejaPivot");
            if (go != null) tablePivot = go.transform;
        }
        ApplySide(true);
        ApplyCat(null);
        SetEyes(Pose.Idle);
    }

    void OnEnable()
    {
        CatStageEvents.RoundStarted += OnRoundStarted;
        CatStageEvents.RoundEnded += OnRoundEnded;
        CatStageEvents.BallFell += OnBallFell;
        TableEvents.WarningStarted += OnWarning;
        TableEvents.PunishmentStarted += OnPunishmentStarted;
        TableEvents.PunishmentEnded += OnPunishmentEnded;
    }

    void OnDisable()
    {
        CatStageEvents.RoundStarted -= OnRoundStarted;
        CatStageEvents.RoundEnded -= OnRoundEnded;
        CatStageEvents.BallFell -= OnBallFell;
        TableEvents.WarningStarted -= OnWarning;
        TableEvents.PunishmentStarted -= OnPunishmentStarted;
        TableEvents.PunishmentEnded -= OnPunishmentEnded;
    }

    void OnDestroy()
    {
        if (_graph.IsValid()) _graph.Destroy();
    }

    // ---------------- event ronde ----------------

    void OnRoundStarted(bool playerAIsTable)
    {
        GameSceneLoader loader = GameSceneLoader.Instance;
        CatDefinition cat = null;
        if (loader != null && loader.Match != null)
            cat = loader.Match.Get(playerAIsTable).cat;

        ApplySide(playerAIsTable);
        ApplyCat(cat);
        SetOverride(Pose.Idle, 0f);
        gameObject.SetActive(true);
    }

    void OnRoundEnded(bool tableWon) => SetOverride(tableWon ? Pose.Senang : Pose.Panik, float.PositiveInfinity);
    void OnBallFell() => SetOverride(Pose.Senang, 1.2f);
    void OnWarning() => SetOverride(Pose.Guncang, 0.8f);
    void OnPunishmentStarted(TablePunishment type, float duration) => SetOverride(Pose.Panik, duration);
    void OnPunishmentEnded(TablePunishment type) => SetOverride(Pose.Idle, 0f);

    void SetOverride(Pose pose, float seconds)
    {
        _override = pose;
        _overrideTimer = seconds;
        SetEyes(pose);
    }

    // ---------------- penempatan dan materi ----------------

    void ApplySide(bool playerA)
    {
        _sideA = playerA;
        _slot = playerA ? slotA : slotB;
        _edgeSign = _slot.x >= 0f ? 1f : -1f;
        // Model menghadap +Z. Menghadap tengah papan = menghadap -X (dari sisi +X) atau +X, lalu diputar ke kamera.
        _baseYaw = (_edgeSign > 0f ? -90f : 90f) + (_edgeSign > 0f ? yawTowardCamera : -yawTowardCamera);
    }

    void ApplyCat(CatDefinition cat)
    {
        string id = cat != null ? cat.id : (_sideA ? "jahe" : "kopi");
        Material mat = null;
        if (catMaterials != null)
        {
            foreach (CatMaterial cm in catMaterials)
                if (cm.id == id) { mat = cm.material; break; }
            if (mat == null && catMaterials.Length > 0) mat = catMaterials[0].material;
        }
        if (mat == null || renderers == null) return;

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = (i == 0 || outlineMaterial == null) ? mat : outlineMaterial;
            r.sharedMaterials = mats;
        }
    }

    void SetEyes(Pose pose)
    {
        bool happy = pose == Pose.Senang;
        bool panic = pose == Pose.Panik;
        if (eyesNormal != null) eyesNormal.SetActive(!happy && !panic);
        if (eyesHappy != null) eyesHappy.SetActive(happy);
        if (eyesPanic != null) eyesPanic.SetActive(panic);
    }

    // ---------------- animasi ----------------

    void BuildGraph()
    {
        if (animator == null || clips == null || clips.Length == 0) return;

        _byPose = new AnimationClip[PoseCount];
        for (int p = 0; p < PoseCount; p++)
            foreach (AnimationClip c in clips)
                if (c != null && c.name.EndsWith(PoseNames[p], StringComparison.OrdinalIgnoreCase)) { _byPose[p] = c; break; }

        _graph = PlayableGraph.Create("TableCat");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var output = AnimationPlayableOutput.Create(_graph, "TableCatAnim", animator);
        _mixer = AnimationMixerPlayable.Create(_graph, PoseCount);
        _playables = new AnimationClipPlayable[PoseCount];
        for (int p = 0; p < PoseCount; p++)
        {
            AnimationClip c = _byPose[p] != null ? _byPose[p] : _byPose[0];
            if (c == null) continue;
            _playables[p] = AnimationClipPlayable.Create(_graph, c);
            _playables[p].SetSpeed(0.0);
            _graph.Connect(_playables[p], 0, _mixer, p);
            _mixer.SetInputWeight(p, p == 0 ? 1f : 0f);
        }
        output.SetSourcePlayable(_mixer);
        _graph.Play();
        _weights[(int)Pose.Idle] = 1f;
        _graphReady = true;
    }

    // Selisih tinggi tepi papan di sisi kucing terhadap posisi diam (unit dunia).
    float EdgeDelta()
    {
        if (tablePivot == null) return 0f;
        Vector3 local = new Vector3(_edgeSign * boardEdgeX, 0f, _slot.z);
        return tablePivot.TransformPoint(local).y - tablePivot.position.y;
    }

    void LateUpdate()
    {
        if (tablePivot == null) return;

        float dt = Time.deltaTime;
        float d = EdgeDelta();

        // posisi dan condong
        transform.position = tablePivot.position + _slot + Vector3.up * (d * followY);
        float lean = Mathf.Clamp(-d * leanPerUnit, -10f, 10f);
        transform.rotation = Quaternion.Euler(lean, _baseYaw, 0f);

        if (!_graphReady) return;

        // timer override
        if (_override != Pose.Idle && !float.IsPositiveInfinity(_overrideTimer))
        {
            _overrideTimer -= dt;
            if (_overrideTimer <= 0f) SetOverride(Pose.Idle, 0f);
        }

        // bobot target
        float[] target = new float[PoseCount];
        if (_override != Pose.Idle)
        {
            target[(int)_override] = 1f;
        }
        else
        {
            float tekan = Mathf.Clamp01(-d / fullEdgeDelta);
            float angkat = Mathf.Clamp01(d / fullEdgeDelta);
            target[(int)Pose.Tekan] = tekan;
            target[(int)Pose.Angkat] = angkat;
            target[(int)Pose.Idle] = Mathf.Max(0f, 1f - tekan - angkat);
        }

        float k = Mathf.Clamp01(dt * blendSpeed);
        float sum = 0f;
        for (int p = 0; p < PoseCount; p++)
        {
            _weights[p] = Mathf.Lerp(_weights[p], target[p], k);
            sum += _weights[p];
        }
        if (sum < 0.0001f) { _weights[0] = 1f; sum = 1f; }

        _clock += dt;
        for (int p = 0; p < PoseCount; p++)
        {
            if (!_playables[p].IsValid()) continue;
            _mixer.SetInputWeight(p, _weights[p] / sum);
            AnimationClip c = _playables[p].GetAnimationClip();
            float len = Mathf.Max(0.01f, c.length);
            _playables[p].SetTime(_clock % len);
        }
    }
}
