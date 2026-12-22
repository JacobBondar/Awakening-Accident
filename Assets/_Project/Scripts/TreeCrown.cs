using UnityEngine;

// על prefab של עץ: מאיפה מתחילה הצמרת (נמדד בעורך, Stage11SystemsBuilder). לצמרת אין Collider, אבל היא מסתירה את הצל
public class TreeCrown : MonoBehaviour
{
    public Bounds local; // ביחס ל-transform

    public Bounds World
    {
        get
        {
            Vector3 s = transform.lossyScale;
            // סיבוב סביב Y בלבד: לוקחים את הרוחב הממוצע, קצת פנימה
            float w = (local.size.x * Mathf.Abs(s.x) + local.size.z * Mathf.Abs(s.z)) * 0.5f * 0.85f;
            return new Bounds(transform.TransformPoint(local.center), new Vector3(w, local.size.y * Mathf.Abs(s.y), w));
        }
    }
}
