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
    public GameObject eyesBlink;
    public AnimationClip[] clips;
    public CatMaterial[] catMaterials;
    public Material outlineMaterial;
    [Tooltip("Opsional: sasaran tatapan selain BallController (dipakai scene showcase).")]
    public Transform lookTargetOverride;
    [Tooltip("Kucing pemain BOLA: duduk di sisi seberang kucing meja, tidak ikut gerak papan, menonton bola, memakai syal warna bola.")]
    public bool isBallCat;
    public CatScarf scarf;
    public RoleMarker marker;

    [Header("Penempatan (relatif terhadap MejaPivot)")]
    [Tooltip("Posisi kucing Pemain A (sisi panel kiri layar = +X). Y relatif terhadap pivot meja.")]
    public Vector3 slotA = new Vector3(14f, -0.2f, 6f);
    [Tooltip("Posisi kucing Pemain B (sisi panel kanan layar = -X).")]
    public Vector3 slotB = new Vector3(-14f, -0.2f, 6f);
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

    [Header("Hidup")]
    [Tooltip("Kepala mengikuti bola.")]
    public bool lookAtBall = true;
    public float maxLookYaw = 55f;
    public float maxLookPitch = 25f;
    public float lookSpeed = 7f;
    [Tooltip("Badan ikut berputar sebagian dari arah tatapan (0..1).")]
    [Range(0f, 0.5f)] public float bodyTurn = 0.2f;
    [Tooltip("Sudut miring maksimum meja (derajat) untuk menebak gerak tepi papan dari input.")]
    public float assumedMaxTilt = 12f;
    [Tooltip("Jarak bola ke lubang (unit) yang membuat kucing tegang.")]
    public float holeAlertDistance = 2.4f;
    [Tooltip("Jarak bola ke finish (unit) yang membuat kucing cemas.")]
    public float finishAlertDistance = 3.5f;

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

    // bagian "hidup"
    Transform _head, _body, _tail2, _earL, _earR;
    Vector3 _bodyScale = Vector3.one;
    BallController _ball;
    InputProvider _input;
    TableHole[] _holes;
    FinishZone _finish;
    Transform BallTransform => lookTargetOverride != null ? lookTargetOverride : (_ball != null ? _ball.transform : null);
    float _lookYaw, _lookPitch;
    float _nextBlink = 2f, _blinkLeft;
    float _nextEar = 3f, _earT = -1f, _earSign = 1f;
    float _nextTail = 4f, _tailT = -1f, _tailSign = 1f;
    float _scanTimer;
    bool _nearHole, _nearFinish;
    int _eyeMode;   // 0 normal, 1 senang, 2 lebar

    // Tempat duduk kucing yang sudah Anda atur di scene: Pemain A (kiri) dan Pemain B (kanan).
    // Saat ronde ganti peran, kucing dipindah ke tempat pemainnya, jadi Pemain A selalu di kiri dan B di kanan.
    // Ronde pertama: Pemain A = Meja, jadi tempat A = posisi awal kucing meja, tempat B = posisi awal kucing bola.
    static bool _spotAReady, _spotBReady;
    static Vector3 _spotAPos, _spotBPos;
    static Quaternion _spotARot, _spotBRot;

    void Awake()
    {
        if (isBallCat) { _spotBPos = transform.position; _spotBRot = transform.rotation; _spotBReady = true; }
        else { _spotAPos = transform.position; _spotARot = transform.rotation; _spotAReady = true; }
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null && transform.childCount > 0)
        {
            Debug.LogWarning("TableCatPresenter: Animator tidak ada, dibuat otomatis di " + transform.GetChild(0).name);
            animator = transform.GetChild(0).gameObject.AddComponent<Animator>();
        }
        if (animator != null) animator.applyRootMotion = false;
        BuildGraph();
        CacheBones();
    }

    void CacheBones()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Kepala": _head = t; break;
                case "Badan": _body = t; break;
                case "Ekor_2": _tail2 = t; break;
                case "Telinga_Kiri": _earL = t; break;
                case "Telinga_Kanan": _earR = t; break;
            }
        }
        if (_body != null) _bodyScale = _body.localScale;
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
            cat = loader.Match.Get(isBallCat ? !playerAIsTable : playerAIsTable).cat;

        ApplySide(playerAIsTable);
        MoveToPlayerSpot(playerAIsTable);
        ApplyCat(cat);
        if (cat != null)
        {
            if (isBallCat && scarf != null) scarf.SetColor(cat.accentColor);
            if (marker != null) marker.SetColor(cat.accentColor);   // cincin lantai = warna pemain, untuk kucing bola maupun meja
        }
        if (marker != null) marker.ShowRole();
        SetOverride(Pose.Idle, 0f);
        gameObject.SetActive(true);
    }

    void OnRoundEnded(bool tableWon)
    {
        bool happy = isBallCat ? !tableWon : tableWon;
        SetOverride(happy ? Pose.Senang : Pose.Panik, float.PositiveInfinity);
    }
    // bola jatuh ke lubang: kucing meja senang, kucing bola panik
    void OnBallFell() => SetOverride(isBallCat ? Pose.Panik : Pose.Senang, 1.2f);
    void OnWarning() { if (!isBallCat) SetOverride(Pose.Guncang, 0.8f); }
    // meja kena hukuman: kucing meja panik, kucing bola senang
    void OnPunishmentStarted(TablePunishment type, float duration) => SetOverride(isBallCat ? Pose.Senang : Pose.Panik, duration);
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
        // kucing bola selalu di sisi seberang kucing meja
        bool useA = isBallCat ? !playerA : playerA;
        _sideA = useA;
        _slot = useA ? slotA : slotB;
        _edgeSign = _slot.x >= 0f ? 1f : -1f;
        // Model menghadap +Z. Menghadap tengah papan = menghadap -X (dari sisi +X) atau +X, lalu diputar ke kamera.
        _baseYaw = (_edgeSign > 0f ? -90f : 90f) + (_edgeSign > 0f ? yawTowardCamera : -yawTowardCamera);
    }

    // Pindahkan kucing ke tempat pemainnya (A kiri, B kanan), apa pun perannya ronde ini.
    void MoveToPlayerSpot(bool playerAIsTable)
    {
        if (!_spotAReady || !_spotBReady) return;
        bool showsA = isBallCat ? !playerAIsTable : playerAIsTable;
        transform.position = showsA ? _spotAPos : _spotBPos;
        transform.rotation = showsA ? _spotARot : _spotBRot;
    }

    // Dipakai scene showcase: ganti material kucing berdasarkan id (jahe, kopi, susu, awan).
    public void ShowCat(string id) => ApplyCatId(id);

    // Dipakai scene showcase: pose paksa (detik; PositiveInfinity = tetap) dan pindah sisi.
    public void PreviewPose(Pose pose, float seconds) => SetOverride(pose, seconds);
    public void PreviewSide(bool playerA) => ApplySide(playerA);

    void ApplyCat(CatDefinition cat) => ApplyCatId(cat != null ? cat.id : (_sideA ? "jahe" : "kopi"));

    void ApplyCatId(string id)
    {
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
        _eyeMode = pose == Pose.Senang ? 1 : (pose == Pose.Panik ? 2 : 0);
        RefreshEyes();
    }

    void RefreshEyes()
    {
        int mode = _eyeMode;
        if (mode == 0 && (_nearHole || _nearFinish)) mode = 2;
        bool blink = mode == 0 && _blinkLeft > 0f && eyesBlink != null;
        if (eyesNormal != null) eyesNormal.SetActive(mode == 0 && !blink);
        if (eyesBlink != null) eyesBlink.SetActive(blink);
        if (eyesHappy != null) eyesHappy.SetActive(mode == 1);
        if (eyesPanic != null) eyesPanic.SetActive(mode == 2);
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

    // Tebakan naik-turun tepi papan dari input pemain (mendahului gerak papan yang tertunda).
    float EdgeDeltaFromInput(float fallback)
    {
        if (_input == null) _input = FindObjectOfType<InputProvider>();
        if (_input == null) return fallback;
        ITableInput table = _input.TableInput;
        if (table == null) return fallback;
        Vector2 tilt = table.Tilt;
        float dIn = _edgeSign * boardEdgeX * Mathf.Sin(tilt.x * assumedMaxTilt * Mathf.Deg2Rad)
                  + _slot.z * Mathf.Sin(tilt.y * assumedMaxTilt * Mathf.Deg2Rad);
        return Mathf.Abs(dIn) > Mathf.Abs(fallback) ? dIn : fallback;
    }

    // Dievaluasi sebelum animasi dihitung Unity pada frame ini.
    void Update()
    {
        if (!_graphReady || tablePivot == null) return;

        float dt = Time.deltaTime;
        float d = isBallCat ? 0f : EdgeDeltaFromInput(EdgeDelta());

        if (_override != Pose.Idle && !float.IsPositiveInfinity(_overrideTimer))
        {
            _overrideTimer -= dt;
            if (_overrideTimer <= 0f) SetOverride(Pose.Idle, 0f);
        }

        float[] target = new float[PoseCount];
        if (_override != Pose.Idle)
        {
            target[(int)_override] = 1f;
        }
        else
        {
            float tekan = Mathf.Clamp01(-d / fullEdgeDelta);
            float angkat = Mathf.Clamp01(d / fullEdgeDelta);
            float cemas = _nearFinish ? 0.7f : 0f;
            target[(int)Pose.Tekan] = tekan * (1f - cemas);
            target[(int)Pose.Angkat] = angkat * (1f - cemas);
            // dekat finish: kucing meja cemas, kucing bola bersemangat
            target[(int)(isBallCat ? Pose.Senang : Pose.Panik)] = cemas;
            target[(int)Pose.Idle] = Mathf.Max(0f, 1f - tekan - angkat - cemas);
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

        ScanBall(dt);
        TickBlink(dt);
    }

    // Setelah animasi: posisi di tepi papan, lalu gerak prosedural di atas pose animasi.
    void LateUpdate()
    {
        if (tablePivot == null) return;

        float dt = Time.deltaTime;
        float d = isBallCat ? 0f : EdgeDelta();

        //transform.position = tablePivot.position + _slot + Vector3.up * (d * followY);
        float lean = Mathf.Clamp(-d * leanPerUnit, -10f, 10f);
        //transform.rotation = Quaternion.Euler(lean, _baseYaw + _lookYaw * bodyTurn, 0f);

        ApplyLook(dt);
        ApplyBreath();
        ApplyTwitches(dt);
    }

    // ---------------- hidup: tatapan, napas, kedip, telinga, ekor ----------------

    void ScanBall(float dt)
    {
        _scanTimer -= dt;
        if (_scanTimer > 0f) return;
        _scanTimer = 0.1f;

        if (_ball == null) _ball = FindObjectOfType<BallController>();
        if (_holes == null || _holes.Length == 0) _holes = FindObjectsOfType<TableHole>();
        if (_finish == null) _finish = FindObjectOfType<FinishZone>();

        bool nearHole = false, nearFinish = false;
        if (BallTransform != null && _override == Pose.Idle)
        {
            Vector3 b = BallTransform.position;
            foreach (TableHole h in _holes)
            {
                if (h == null) continue;
                Vector3 hp = h.transform.position;
                if (Mathf.Sqrt((hp.x - b.x) * (hp.x - b.x) + (hp.z - b.z) * (hp.z - b.z)) < holeAlertDistance + h.radius) { nearHole = true; break; }
            }
            if (_finish != null)
            {
                Vector3 fp = _finish.transform.position;
                nearFinish = Mathf.Sqrt((fp.x - b.x) * (fp.x - b.x) + (fp.z - b.z) * (fp.z - b.z)) < finishAlertDistance;
            }
        }
        if (nearHole != _nearHole || nearFinish != _nearFinish)
        {
            _nearHole = nearHole;
            _nearFinish = nearFinish;
            RefreshEyes();
        }
    }

    void TickBlink(float dt)
    {
        if (_blinkLeft > 0f)
        {
            _blinkLeft -= dt;
            if (_blinkLeft <= 0f) RefreshEyes();
        }
        _nextBlink -= dt;
        if (_nextBlink <= 0f)
        {
            _nextBlink = UnityEngine.Random.Range(2.5f, 5.5f);
            _blinkLeft = 0.12f;
            RefreshEyes();
        }
    }

    void ApplyLook(float dt)
    {
        if (_head == null) return;

        float targetYaw = 0f, targetPitch = 0f;
        if (lookAtBall && BallTransform != null)
        {
            Vector3 local = transform.InverseTransformDirection(BallTransform.position - _head.position);
            float flat = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -maxLookYaw, maxLookYaw);
            targetPitch = Mathf.Clamp(-Mathf.Atan2(local.y, flat) * Mathf.Rad2Deg, -maxLookPitch, maxLookPitch);
        }
        float k = 1f - Mathf.Exp(-lookSpeed * dt);
        _lookYaw = Mathf.Lerp(_lookYaw, targetYaw, k);
        _lookPitch = Mathf.Lerp(_lookPitch, targetPitch, k);

        Vector3 facing = transform.rotation * Quaternion.Euler(_lookPitch, _lookYaw, 0f) * Vector3.forward;
        Quaternion delta = Quaternion.FromToRotation(transform.forward, facing);
        _head.rotation = delta * _head.rotation;
    }

    void ApplyBreath()
    {
        if (_body == null) return;
        float s = Mathf.Sin(Time.time * 2.2f);
        _body.localScale = new Vector3(_bodyScale.x * (1f + 0.012f * s), _bodyScale.y * (1f + 0.02f * s), _bodyScale.z * (1f + 0.012f * s));
    }

    void ApplyTwitches(float dt)
    {
        // telinga berkedut acak
        _nextEar -= dt;
        if (_nextEar <= 0f)
        {
            _nextEar = UnityEngine.Random.Range(3f, 7f);
            _earT = 0f;
            _earSign = UnityEngine.Random.value < 0.5f ? 1f : -1f;
        }
        if (_earT >= 0f)
        {
            _earT += dt;
            float env = Mathf.Sin(Mathf.Clamp01(_earT / 0.25f) * Mathf.PI);
            Transform ear = _earSign > 0f ? _earL : _earR;
            if (ear != null) ear.localRotation = ear.localRotation * Quaternion.Euler(env * 18f, 0f, 0f);
            if (_earT > 0.25f) _earT = -1f;
        }

        // ujung ekor menyabet acak
        _nextTail -= dt;
        if (_nextTail <= 0f)
        {
            _nextTail = UnityEngine.Random.Range(4f, 8f);
            _tailT = 0f;
            _tailSign = UnityEngine.Random.value < 0.5f ? 1f : -1f;
        }
        if (_tailT >= 0f)
        {
            _tailT += dt;
            float env = Mathf.Sin(Mathf.Clamp01(_tailT / 0.6f) * Mathf.PI * 2f);
            if (_tail2 != null) _tail2.localRotation = _tail2.localRotation * Quaternion.Euler(0f, 0f, env * 30f * _tailSign);
            if (_tailT > 0.6f) _tailT = -1f;
        }
    }
}
