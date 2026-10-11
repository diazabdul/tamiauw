using UnityEngine;

// Proxy getar meja. Guncang transform objek ini dengan feedback Feel (mis. Transform > Rotation Shake / Wiggle);
// localRotation-nya ditambahkan ke rotasi meja sebagai getaran visual. Fisika bola tidak terpengaruh.
public class TableShakeSource : MonoBehaviour
{
    public static TableShakeSource Current { get; private set; }

    public Quaternion Offset => transform.localRotation;

    void OnEnable() => Current = this;

    void OnDisable()
    {
        if (Current == this) Current = null;
    }
}
