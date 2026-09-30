using UnityEngine;

public class TrapGate : MonoBehaviour
{
    Collider _collider;
    Renderer _renderer;
    float _timer;

    void Awake()
    {
        _collider = GetComponent<Collider>();
        _renderer = GetComponent<Renderer>();
    }

    public void Activate(float duration)
    {
        _timer = duration;
        _collider.enabled = false;
        _renderer.enabled = false;
    }

    public void ForceClose()
    {
        _timer = 0f;
        _collider.enabled = true;
        _renderer.enabled = true;
    }

    void Update()
    {
        if (_timer <= 0f) return;
        _timer -= Time.deltaTime;
        if (_timer <= 0f)
            ForceClose();
    }
}
