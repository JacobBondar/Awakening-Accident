using UnityEngine;

// נדנוד קבוע סביב ציר X המקומי (נדנדה ריקה ברוח)
public class Sway : MonoBehaviour
{
    public float degrees = 10f, period = 2.8f;

    void Update() => transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f * Mathf.PI / period) * degrees, 0f, 0f);
}
