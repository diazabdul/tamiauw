using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tutorial cutscene (Level 0): bola dan meja dijalankan "autopilot" lewat input skrip dengan fisika asli, sementara
// keterangan dan lingkaran sorot muncul di tiap momen (meja miring, bola menggelinding, lubang, boost, kompor, finish).
// Pemain hanya menonton. Esc/Back melewati tutorial.
public class TutorialDirector : MonoBehaviour
{
    class ScriptInput : ITableInput, IBallInput
    {
        public Vector2 Tilt { get; set; }
        public Vector2 Move { get; set; }
        float _skillUntil;
        public void PressSkill() { _skillUntil = Time.unscaledTime + 0.15f; }
        public bool SkillPressedThisFrame => Time.unscaledTime < _skillUntil;
    }

    BallController _ball;
    TableController _table;
    TableSurface _surface;
    Action _onDone;
    Coroutine _routine;
    readonly ScriptInput _tableIn = new ScriptInput();
    readonly ScriptInput _ballIn = new ScriptInput();
    bool _skip, _finished, _running;
    float _tiltAmp;

    Canvas _canvas;
    RectTransform _canvasRt;
    RectTransform _caption, _ring;
    Image _captionBg;
    TMP_Text _capTitle, _capBody;
    Func<Vector3> _ringTarget;
    float _ringSize = 220f;

    public void Run(BallController ball, TableController table, TableSurface surface, Action onDone)
    {
        Cancel();
        _ball = ball; _table = table; _surface = surface; _onDone = onDone;
        _skip = false; _finished = false; _running = true;
        _routine = StartCoroutine(Sequence());
    }

    public void Cancel()
    {
        _running = false;
        if (_routine != null) { StopCoroutine(_routine); _routine = null; }
        if (_table != null) _table.Inject(null);
        if (_ball != null) _ball.Inject(null);
        if (_canvas != null) _canvas.gameObject.SetActive(false);
    }

    void OnDisable() { Cancel(); }

    void Update()
    {
        if (!_running) return;

        // Tilt meja animatif
        float t = Time.time;
        _tableIn.Tilt = new Vector2(Mathf.Sin(t * 2.1f), Mathf.Cos(t * 1.5f) * 0.6f) * _tiltAmp;

        var provider = InputProvider.Instance;
        if (!_skip && (Input.GetKeyDown(KeyCode.Escape) || (provider != null && provider.MenuAny.BackPressed))) { _skip = true; Debug.Log("[Tutorial] dilewati (Esc/Back)"); }

        // Lingkaran sorot mengikuti targetnya
        if (_ring != null)
        {
            bool show = _ringTarget != null && Camera.main != null;
            _ring.gameObject.SetActive(show);
            if (show)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(_ringTarget());
                float sc = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
                _ring.anchoredPosition = new Vector2(sp.x - Screen.width * 0.5f, sp.y - Screen.height * 0.5f) / sc;
                float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
                _ring.sizeDelta = Vector2.one * _ringSize * pulse;
            }
        }
    }

    // ------------------------------------------------------------------
    IEnumerator Sequence()
    {
        EnsureUi();
        _canvas.gameObject.SetActive(true);
        _caption.gameObject.SetActive(false);
        _ring.gameObject.SetActive(false);

        Vector2 start = _surface.WorldToPlane(_ball.transform.position);
        Vector2 goal = start;
        var finish = FindObjectOfType<FinishZone>();
        if (finish != null)
        {
            var box = finish.GetComponent<BoxCollider>();
            Vector3 gw = box != null ? finish.transform.TransformPoint(box.center) : finish.transform.position;
            goal = _surface.WorldToPlane(gw);
            finish.onBallFinish.AddListener(OnFinish);
        }

        List<Vector2> route = null;
        try { route = IntroRoute.Compute(_surface, start, goal, _ball.Radius); }
        catch (Exception e) { Debug.LogWarning("Rute tutorial gagal dihitung: " + e.Message); }
        if (route == null || route.Count < 2) route = new List<Vector2> { start, goal };

        Vector3 tableCenter = _surface.PlaneToWorld(Vector2.zero, 0.2f);
        var stoves = new List<StoveTrap>(StoveTrap.All);
        var holes = new List<Vector3>();
        foreach (var fz in FindObjectsOfType<FallZone>()) if (fz.name.StartsWith("Lubang")) holes.Add(fz.transform.position);   // Zona_Jatuh (jaring bawah meja) bukan lubang
        var pads = new List<Vector3>();
        foreach (var z in FindObjectsOfType<TablePlaneZone>()) if (z.type == ZoneType.BoostPad) pads.Add(z.transform.position);

        _table.Inject(_tableIn);
        _ball.Inject(_ballIn);

        int part = GameSceneLoader.TutorialPart;
        var oil = new List<TablePlaneZone>();
        var glue = new List<TablePlaneZone>();
        foreach (var z in FindObjectsOfType<TablePlaneZone>())
        {
            if (z.type == ZoneType.Slippery) oil.Add(z);
            else if (z.type == ZoneType.Sticky) glue.Add(z);
        }
        if (part == 2)
        {
            if (finish != null) finish.onBallFinish.RemoveListener(OnFinish);
            yield return Hazards(start, stoves, oil, glue);
            Done();
            yield break;
        }
        // Bagian 1: minyak dan lem disembunyikan supaya jalur bola bersih
        foreach (var z in oil) z.gameObject.SetActive(false);
        foreach (var z in glue) z.gameObject.SetActive(false);

        // 0. Judul
        ShowCaption("TUTORIAL", "Two cats, one table. Watch how a round works.", UiKit.Gold, 0f);
        BallSpawnFx.Play(_ball.gameObject, true);
        yield return Wait(2.2f);

        // 1. Kucing Meja
        _tiltAmp = 0.35f;
        ShowCaption("TABLE CAT", "Tilts the board to make the ball slide away from the finish.", UiKit.Pink, 0f);
        SetRing(() => tableCenter, 520f);
        yield return Wait(3.4f);

        // 2. Kucing Bola
        ShowCaption("BALL CAT", "Rolls the ball to the flag. Stay out of the holes!", UiKit.Orange, 0f);
        SetRing(() => _ball.transform.position + Vector3.up * 0.3f, 200f);
        yield return Wait(2.2f);
        _tiltAmp = 0.18f;
        _ball.ResetTo(start);
        HideRing();

        // Tur fitur: bola diam, sorotan berpindah ke tiap benda
        _ballIn.Move = Vector2.zero;
        _tiltAmp = 0.12f;
        if (pads.Count > 0 && !_skip)
        {
            Vector3 pp = pads[0];
            ShowCaption("BOOST PAD", "Roll over it and tap the skill key (R Shift) for a speed burst!", UiKit.Gold, 0f);
            SetRing(() => pp + Vector3.up * 0.2f, 300f);
            yield return Wait(3.2f);
        }
        if (holes.Count > 0 && !_skip)
        {
            Vector3 hp = NearestOf(_surface, start, holes);
            ShowCaption("HOLES", "Fall in and you lose a life. Three lives per round.", UiKit.Pink, 0f);
            SetRing(() => hp + Vector3.up * 0.2f, 260f);
            yield return Wait(3.2f);
        }
        HideRing();

        // Autopilot ke bendera
        ShowCaption("THE RUN", "Now the ball cat races to the flag. Watch the boost!", UiKit.Orange, 0f);
        _tiltAmp = 0.18f;
        _ballIn.PressSkill();
        float elapsed = 0f;
        Vector2 lastSafe = start;
        float safeTimer = 0f;
        while (!_finished && !_skip && elapsed < 70f)
        {
            elapsed += Time.deltaTime;
            Vector2 p = _surface.WorldToPlane(_ball.transform.position);

            if (_ball.State == BallState.Falling || _ball.State == BallState.Resting)
            {
                _ballIn.Move = Vector2.zero;
                yield return Wait(1.4f);
                if (_skip) break;
                _ball.ResetTo(lastSafe);
                continue;
            }

            safeTimer += Time.deltaTime;
            int near = Nearest(route, p);
            if (safeTimer > 1.5f) { safeTimer = 0f; lastSafe = route[Mathf.Max(0, near - 1)]; }

            Vector2 target = route[Mathf.Min(near + 2, route.Count - 1)];
            Vector2 dir = target - p;
            _ballIn.Move = dir.sqrMagnitude < 0.0001f ? Vector2.zero : -dir.normalized;   // Move = kebalikan arah dorong
            yield return null;
        }

        Debug.Log("[Tutorial] autopilot selesai: finished=" + _finished + " skip=" + _skip + " elapsed=" + elapsed.ToString("F1"));
        _ballIn.Move = Vector2.zero;
        if (finish != null) finish.onBallFinish.RemoveListener(OnFinish);
        if (!_skip)
        {
            ShowCaption("THE FLAG", "The first ball to reach the flag wins the round!", UiKit.Green, 0f);
            yield return Wait(2.8f);
            ShowCaption("SWAP!", "Roles swap every round. Best of 4.", UiKit.Gold, 0f);
            yield return Wait(2.6f);
            ShowCaption("MORE?", "Stoves, oil and glue: watch Obstacle in the Tutorial menu.", UiKit.Pink, 0f);
            yield return Wait(3.0f);
        }
        Done();
    }

    // Bagian 2: kompor, minyak, lem. Bola dipindahkan ke dekat tiap benda lalu didorong melewatinya.
    IEnumerator Hazards(Vector2 start, List<StoveTrap> stoves, List<TablePlaneZone> oil, List<TablePlaneZone> glue)
    {
        _ballIn.Move = Vector2.zero;
        _tiltAmp = 0.12f;
        ShowCaption("OBSTACLE", "Three more things that change the game.", UiKit.Gold, 0f);
        yield return Wait(2.4f);

        if (stoves.Count > 0 && !_skip)
        {
            StoveTrap st = stoves[0];
            _ball.ResetTo(_surface.WorldToPlane(st.transform.position));
            ShowCaption("STOVE TRAP", "Table cat taps the skill key (Q) to light the stoves!", UiKit.Pink, 0f);
            SetRing(() => st.transform.position + Vector3.up * 0.3f, 300f);
            yield return Wait(2.4f);
            _tableIn.PressSkill();
            ShowCaption("HOT STOVE", "A burning stove sends the ball flying. Don't sit on it!", UiKit.Orange, 0f);
            yield return Wait(1.6f);
            float guard = 0f;
            while (!_skip && guard < 6f && AnyStoveHot(stoves)) { guard += Time.deltaTime; yield return null; }
            yield return Wait(1.2f);
        }
        if (oil.Count > 0 && !_skip)
            yield return Demo(oil[0], "OIL SLICK", "The ball slides and is hard to steer. Plan your turns early!", UiKit.Orange);
        if (glue.Count > 0 && !_skip)
            yield return Demo(glue[0], "GLUE", "Sticky glue slows the ball down. Use the boost to escape!", UiKit.Pink);
        HideRing();
        if (!_skip)
        {
            ShowCaption("READY?", "That's everything. Good luck, cats!", UiKit.Green, 0f);
            yield return Wait(2.6f);
        }
    }

    IEnumerator Demo(TablePlaneZone zone, string title, string body, Color accent)
    {
        Vector2 zp = _surface.WorldToPlane(zone.transform.position);
        _ball.ResetTo(zp + new Vector2(3.8f, 0f));
        ShowCaption(title, body, accent, 0f);
        SetRing(() => zone.transform.position + Vector3.up * 0.2f, 300f);
        yield return Wait(1.0f);
        _ballIn.Move = new Vector2(1f, 0f);        // dorong ke arah -x (Move = kebalikan dorongan)
        yield return Wait(3.4f);
        _ballIn.Move = Vector2.zero;
        yield return Wait(0.8f);
    }

    void OnFinish() { _finished = true; Debug.Log("[Tutorial] bola mencapai finish"); }

    void Done()
    {
        var cb = _onDone;
        _onDone = null;
        Cancel();
        cb?.Invoke();
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !_skip) { t += Time.deltaTime; yield return null; }
        if (_skip) yield return null;
    }

    IEnumerator HideLater(float s)
    {
        yield return new WaitForSeconds(s);
        if (!_running) yield break;
        HideRing();
    }

    static int Nearest(List<Vector2> route, Vector2 p)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < route.Count; i++)
        {
            float d = (route[i] - p).sqrMagnitude;
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    static bool Near(TableSurface s, Vector2 p, List<Vector3> pts, float r)
    {
        foreach (var w in pts) if ((s.WorldToPlane(w) - p).magnitude < r) return true;
        return false;
    }

    static Vector3 NearestOf(TableSurface s, Vector2 p, List<Vector3> pts)
    {
        Vector3 best = pts[0]; float bd = float.MaxValue;
        foreach (var w in pts) { float d = (s.WorldToPlane(w) - p).sqrMagnitude; if (d < bd) { bd = d; best = w; } }
        return best;
    }

    static bool NearStove(TableSurface s, Vector2 p, List<StoveTrap> stoves, float r)
    {
        foreach (var st in stoves) if (st != null && (s.WorldToPlane(st.transform.position) - p).magnitude < r) return true;
        return false;
    }

    static bool AnyStoveHot(List<StoveTrap> stoves)
    {
        foreach (var st in stoves) if (st != null && st.CurrentPhase != StoveTrap.Phase.Idle) return true;
        return false;
    }

    // ------------------------------------------------------------------
    // UI
    // ------------------------------------------------------------------
    void ShowCaption(string title, string body, Color accent, float _)
    {
        _caption.gameObject.SetActive(true);
        _captionBg.color = accent;
        _capTitle.text = title;
        _capBody.text = body;
        Sfx.Play(SfxId.UiMove);
    }

    void SetRing(Func<Vector3> target, float size) { _ringTarget = target; _ringSize = size; }
    void HideRing() { _ringTarget = null; if (_ring != null) _ring.gameObject.SetActive(false); }

    void EnsureUi()
    {
        if (_canvas != null) return;
        _canvas = UiKit.NewCanvas("TutorialCanvas", 880, transform);
        _canvasRt = (RectTransform)_canvas.transform;

        var ring = UiKit.Sprite_(_canvas.transform, "Ring", UiKit.RingSprite, UiKit.Gold, new Vector2(220f, 220f), Vector2.zero, false);
        _ring = ring.rectTransform;

        var sk = UiKit.Skin;
        var cap = UiKit.Sprite_(_canvas.transform, "Caption", sk != null ? sk.banner : null, UiKit.Gold, new Vector2(1400f, 200f), new Vector2(0f, -400f));
        _captionBg = cap;
        _caption = cap.rectTransform;
        UiKit.Pin(_caption, new Vector2(0.5f, 0f));   // keterangan menempel di bawah layar
        _capTitle = UiKit.Text(cap.transform, "Title", "", 54, UiKit.Ink, new Vector2(1250f, 70f), new Vector2(0f, 38f), TextAlignmentOptions.Center, false, true);
        _capBody = UiKit.Text(cap.transform, "Body", "", 34, UiKit.Ink, new Vector2(1250f, 70f), new Vector2(0f, -30f), TextAlignmentOptions.Center, false);

        var skipHint = UiKit.Text(_canvas.transform, "SkipHint", "SKIP", 30, UiKit.Cream, new Vector2(140f, 50f), new Vector2(790f, 480f), TextAlignmentOptions.Right, false, true);
        var escKey = UiKit.KeyCap(_canvas.transform, "Esc", new Vector2(900f, 480f), 24f);
        UiKit.Pin(skipHint.rectTransform, new Vector2(1f, 1f));   // pojok kanan atas, tidak terpotong di rasio 16:10
        UiKit.Pin(escKey.rectTransform, new Vector2(1f, 1f));

        // Controller Arduino: tombol MERAH (BACK) menggantikan keycap Esc; otomatis mengikuti perangkat Player 1.
        var backBadge = ControllerBadge.Create(_canvas.transform, ControllerBadge.Kind.Back);
        var brt = (RectTransform)backBadge.transform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = new Vector2(96f, 56f);
        brt.anchoredPosition = new Vector2(906f, 480f);
        UiKit.Pin(brt, new Vector2(1f, 1f));
        var hint = _canvas.gameObject.AddComponent<DeviceHint>();
        hint.Setup(escKey.gameObject, backBadge.gameObject, true);
    }
}
