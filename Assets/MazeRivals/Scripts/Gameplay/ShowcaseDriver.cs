using UnityEngine;

// Pengendali scene Showcase_Kucing: memiringkan papan dummy, menggerakkan bola dummy,
// dan memaksa pose kucing lewat keyboard. Hanya untuk pratinjau, tidak dipakai di game.
public class ShowcaseDriver : MonoBehaviour
{
    public Transform pivot;
    public Transform ball;
    public TableCatPresenter cat;
    public TableCatPresenter ballCat;

    static readonly string[] CatIds = { "jahe", "kopi", "susu", "awan" };
    int _catIdx;
    bool _sideA = true;
    bool _ballMove = true;
    float _targetRoll;
    float _roll;
    float _t;
    string _status = "";

    void Start()
    {
        _status = "Jahe, sisi A";
    }

    void Update()
    {
        if (pivot == null) return;
        _t += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.Alpha1)) Force(TableCatPresenter.Pose.Idle, 0f, "Idle");
        if (Input.GetKeyDown(KeyCode.Alpha2)) Force(TableCatPresenter.Pose.Tekan, 3f, "Tekan");
        if (Input.GetKeyDown(KeyCode.Alpha3)) Force(TableCatPresenter.Pose.Angkat, 3f, "Angkat");
        if (Input.GetKeyDown(KeyCode.Alpha4)) Force(TableCatPresenter.Pose.Guncang, 0.8f, "Guncang");
        if (Input.GetKeyDown(KeyCode.Alpha5)) Force(TableCatPresenter.Pose.Senang, 3f, "Senang");
        if (Input.GetKeyDown(KeyCode.Alpha6)) Force(TableCatPresenter.Pose.Panik, 3f, "Panik");

        if (Input.GetKeyDown(KeyCode.Alpha7)) Fx(CatFx.Kind.Petasan);
        if (Input.GetKeyDown(KeyCode.Alpha8)) Fx(CatFx.Kind.Oops);
        if (Input.GetKeyDown(KeyCode.Alpha9)) Fx(CatFx.Kind.Senang);

        if (Input.GetKeyDown(KeyCode.Q)) _targetRoll = -9f;
        if (Input.GetKeyDown(KeyCode.E)) _targetRoll = 9f;
        if (Input.GetKeyDown(KeyCode.W)) _targetRoll = 0f;
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (cat != null && cat.marker != null) cat.marker.ShowRole();
            if (ballCat != null && ballCat.marker != null) ballCat.marker.ShowRole();
        }
        if (Input.GetKeyDown(KeyCode.B)) _ballMove = !_ballMove;
        if (Input.GetKeyDown(KeyCode.T)) Time.timeScale = Time.timeScale < 0.5f ? 1f : 0.1f;
        if (Input.GetKeyDown(KeyCode.C))
        {
            _catIdx = (_catIdx + 1) % CatIds.Length;
            if (cat != null) cat.ShowCat(CatIds[_catIdx]);
            if (ballCat != null) ballCat.ShowCat(CatIds[(_catIdx + 1) % CatIds.Length]);
        }
        if (Input.GetKeyDown(KeyCode.S))
        {
            _sideA = !_sideA;
            if (cat != null)
            {
                cat.PreviewSide(_sideA);
                cat.PreviewPose(TableCatPresenter.Pose.Idle, 0f);
            }
            if (ballCat != null)
            {
                ballCat.PreviewSide(_sideA);
                ballCat.PreviewPose(TableCatPresenter.Pose.Idle, 0f);
            }
        }

        // papan miring halus. Roll positif mengangkat sisi +X (sisi Pemain A).
        _roll = Mathf.Lerp(_roll, _targetRoll, 1f - Mathf.Exp(-4f * Time.deltaTime));
        pivot.rotation = Quaternion.Euler(0f, 0f, _roll);

        if (ball != null && _ballMove)
        {
            Vector3 p = new Vector3(Mathf.Sin(_t * 0.7f) * 9f, 0.5f, Mathf.Sin(_t * 0.5f + 1f) * 5.5f);
            ball.localPosition = p;
        }

        _status = CatIds[_catIdx] + ", sisi " + (_sideA ? "A (kanan layar)" : "B (kiri layar)");
    }

    // Tombol 1-6 memaksa pose kucing meja; kucing bola ikut bereaksi kebalikannya (senang <-> panik).
    void Force(TableCatPresenter.Pose pose, float seconds, string name)
    {
        if (cat != null) cat.PreviewPose(pose, seconds);
        if (ballCat != null)
        {
            var bp = pose == TableCatPresenter.Pose.Senang ? TableCatPresenter.Pose.Panik
                   : pose == TableCatPresenter.Pose.Panik ? TableCatPresenter.Pose.Senang
                   : TableCatPresenter.Pose.Idle;
            ballCat.PreviewPose(bp, bp == TableCatPresenter.Pose.Idle ? 0f : seconds);
            CatFx bfx = ballCat.GetComponent<CatFx>();
            if (bfx != null && bp == TableCatPresenter.Pose.Senang) bfx.Play(CatFx.Kind.Menang);
            if (bfx != null && bp == TableCatPresenter.Pose.Panik) bfx.Play(CatFx.Kind.Oops);
        }
        switch (pose)
        {
            case TableCatPresenter.Pose.Guncang: Fx(CatFx.Kind.Waspada); break;
            case TableCatPresenter.Pose.Senang: Fx(CatFx.Kind.Menang); break;
            case TableCatPresenter.Pose.Panik: Fx(CatFx.Kind.Panik); break;
        }
    }

    void Fx(CatFx.Kind kind)
    {
        CatFx fx = cat != null ? cat.GetComponent<CatFx>() : null;
        if (fx != null) fx.Play(kind);
    }

    void OnDisable() { Time.timeScale = 1f; }

    void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 330, 170), "Showcase Kucing");
        GUI.Label(new Rect(20, 34, 310, 120),
            "1-6  Idle/Tekan/Angkat/Guncang/Senang/Panik\n" +
            "7 Petasan   8 Oops   9 Senang kecil\n" +
            "Q / E / W  miring papan turun / naik / rata\n" +
            "C  ganti kucing    S  ganti sisi    B  bola    T  gerak lambat   R  ikon peran\n\n" +
            "Sekarang: " + _status);
    }
}
