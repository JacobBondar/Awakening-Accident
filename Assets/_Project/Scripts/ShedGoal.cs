using System.Collections;
using UnityEngine;

// המחסן בסוף הדרך: דלת גלילה שיורדת, מקום לעצור בפנים, ומצלמה שמסתכלת מבפנים אל הדלת
public class ShedGoal : MonoBehaviour
{
    [SerializeField] Transform door;            // Pivot למעלה, מתחת למשקוף: הדלת נמתחת כלפי מטה
    [SerializeField] float openScale = 0.07f;   // הגליל שנשאר למעלה כשהיא פתוחה
    public Transform stopPoint;                 // כאן הוא נעצר
    public Transform cameraPoint, cameraLook;

    public bool Closed { get; private set; }

    void Awake() => Set(0f);

    void Set(float k)
    {
        Closed = k >= 1f;
        door.localScale = new Vector3(1f, Mathf.Lerp(openScale, 1f, k), 1f);
    }

    // נופלת בתאוצה
    public IEnumerator CloseDoor(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            Set(k * k);
            yield return null;
        }
        Set(1f);
    }

    // דופקים עליה מבחוץ: היא קופצת פנימה
    public IEnumerator Rattle(float seconds)
    {
        Vector3 home = door.localPosition;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float hit = Mathf.Exp(-9f * Mathf.Repeat(t, 0.32f));
            door.localPosition = home + Vector3.forward * 0.05f * hit;
            yield return null;
        }
        door.localPosition = home;
    }
}
