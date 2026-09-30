using UnityEngine;

public class IkutiBola : MonoBehaviour
{
    [SerializeField] Transform bola;

    Quaternion _fixedRotation;

    public void SetTarget(Transform target) => bola = target;

    void Start()
    {
        _fixedRotation = transform.rotation;
    }

    void LateUpdate()
    {
        if (bola == null) return;
        transform.position = bola.position;
        transform.rotation = _fixedRotation;
    }
}
