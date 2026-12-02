using UnityEngine;

// Jejak benang di belakang bola, mengikuti warna pemain. Melebar dan menghangat sebentar setelah boost.
// Dipasang otomatis oleh BallController. Visual saja.
public class BallTrail : MonoBehaviour
{
    BallController _ball;
    TrailRenderer _trail;
    Renderer _renderer;
    MaterialPropertyBlock _mpb;
    Vector3 _lastPos;
    BallState _lastState = BallState.Unbound;
    float _colorTimer;
    Color _color = Color.white;
    float _radius = 0.5f;

    void Awake()
    {
        _ball = GetComponent<BallController>();
        _renderer = GetComponent<Renderer>();
        _mpb = new MaterialPropertyBlock();
        var sc = GetComponent<SphereCollider>();
        if (sc != null) _radius = sc.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);

        var go = new GameObject("JejakBola");
        go.transform.SetParent(transform, false);
        _trail = go.AddComponent<TrailRenderer>();
        _trail.time = 0.5f;
        _trail.minVertexDistance = 0.08f;
        _trail.alignment = LineAlignment.View;
        _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _trail.receiveShadows = false;
        _trail.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        _trail.emitting = false;
        ApplyLook(false);
        _lastPos = transform.position;
    }

    void OnDestroy()
    {
        if (_trail != null) Destroy(_trail.gameObject);
    }

    void ApplyLook(bool boosting)
    {
        float w = _radius * (boosting ? 1.7f : 1.0f);
        var curve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(1f, 0f));
        _trail.widthCurve = curve;
        Color head = boosting ? Color.Lerp(_color, new Color(1f, 0.95f, 0.75f), 0.55f) : _color;
        head.a = boosting ? 0.85f : 0.6f;
        Color tail = _color; tail.a = 0f;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(head, 0f), new GradientColorKey(tail, 1f) },
                  new[] { new GradientAlphaKey(head.a, 0f), new GradientAlphaKey(0f, 1f) });
        _trail.colorGradient = g;
    }

    bool _wasBoosting;

    void LateUpdate()
    {
        if (_ball == null || _trail == null) return;

        _colorTimer -= Time.deltaTime;
        if (_colorTimer <= 0f && _renderer != null)
        {
            _colorTimer = 0.3f;
            _renderer.GetPropertyBlock(_mpb);
            Color c = _mpb.isEmpty ? _renderer.sharedMaterial.color : _mpb.GetColor("_Color");
            // Jangan ikut gelap saat efek terbakar
            if (c.maxColorComponent > 0.25f) { _color = c; }
        }

        BallState st = _ball.State;
        if (st == BallState.OnTable && _lastState != BallState.OnTable) _trail.Clear();
        _lastState = st;

        float speed = (transform.position - _lastPos).magnitude / Mathf.Max(0.0001f, Time.deltaTime);
        _lastPos = transform.position;

        bool boosting = Time.time - _ball.LastBoostTime < 0.7f;
        if (boosting != _wasBoosting || _colorTimer > 0.29f) { ApplyLook(boosting); _wasBoosting = boosting; }

        _trail.emitting = st == BallState.OnTable && (speed > 0.8f || boosting);
    }
}
