using System;
using UnityEngine;

// משהו שזז לפי שעון הפתיחה (מכונית, כביש, מגבים). פונקציה של הזמן בלבד: כך Pause ודילוג פשוטים
public abstract class OpeningMotion : MonoBehaviour
{
    public abstract void Evaluate(float t);
}

// סצנה אחת בפתיחה, דרך העיניים שלו: ראש (מצלמה), עפעפיים, טשטוש ונדנוד, ורגעים (Cue של VignetteSet).
// הזמן מגיע מ-OpeningSequence. המספרים נכתבים ב-Stage12OpeningBuilder.
public class OpeningScene : MonoBehaviour
{
    // איפה הראש ולאן הוא מסתכל, ביחס ל-frame. בין שני מפתחות: תנועה רכה
    [Serializable]
    public struct ViewKey
    {
        public float at;
        public Vector3 pos;
        public float pitch, yaw, roll, fov;
    }

    [Serializable]
    public struct Key
    {
        public float at, value;
    }

    public float seconds = 10f;
    public Transform frame;                 // העוגן של הראש: שורש הסצנה, או תא הנהג. ריק = אני
    public GameObject[] parts;              // דולקים רק בסצנה הזאת. אותו חלק יכול לשרת כמה סצנות
    public OpeningMotion[] motions;
    public float motionStart;               // הזמן של ה-motions כשהסצנה מתחילה (הפגיעה ממשיכה את הנסיעה)

    [Header("Head")]
    public ViewKey[] view;

    [Header("Eyes")]
    public Key[] lids;                      // 0 = פקוחות, 1 = עצומות
    public Key[] blur;                      // 0 = חד, 1 = שיכור לגמרי
    public Key[] sway;                      // מעלות
    public Key[] exposure;                  // תוספת חשיפה (פנסים שממלאים את המסך)
    public Transform glareFrom;             // מכונית שמסנוורת: הסנוור גדל כשהיא מתקרבת. ריק = בלי
    public Key[] glare, glareFill;          // כמה, וכמה מזה על כל המסך

    [Header("Moments")]
    public VignetteSet.Cue[] cues;

    const float Breath = 0.18f;             // הראש אף פעם לא קפוא
    const float BreathSeconds = 4.6f;       // נשימה כבדה: הראש עולה ויורד מעט

    public void Evaluate(float t, float clock, Camera cam)
    {
        VignetteSet.RunCues(cues, t);
        foreach (var m in motions) m.Evaluate(motionStart + t);
        if (view.Length == 0) return;       // סצנה שחורה: המצלמה נשארת

        int n = 0;
        while (n + 1 < view.Length && t >= view[n + 1].at) n++;
        ViewKey a = view[n], b = view[Mathf.Min(n + 1, view.Length - 1)];
        float k = b.at > a.at ? Mathf.SmoothStep(0f, 1f, (t - a.at) / (b.at - a.at)) : 0f;

        // גלים איטיים (4 שנ' ומעלה) שלא חוזרים על עצמם
        float s = Mathf.Max(Breath, At(sway, t));
        var drunk = new Vector3(Mathf.Sin(clock * 1.13f) * 0.5f, Mathf.Sin(clock * 0.71f + 1f) * 0.5f, Mathf.Sin(clock * 0.93f + 2f)) * s;
        var head = Quaternion.Euler(Mathf.Lerp(a.pitch, b.pitch, k) + drunk.x, Mathf.Lerp(a.yaw, b.yaw, k) + drunk.y, Mathf.Lerp(a.roll, b.roll, k) + drunk.z);
        var pos = Vector3.Lerp(a.pos, b.pos, k) + new Vector3(drunk.z, drunk.x * 0.5f, 0f) * -0.006f;
        float breath = Mathf.Sin(clock * Mathf.PI * 2f / BreathSeconds);
        pos.y += breath * 0.0035f;
        head *= Quaternion.Euler(breath * 0.22f, 0f, 0f);
        var root = frame != null ? frame : transform;
        cam.transform.SetPositionAndRotation(root.TransformPoint(pos), root.rotation * head);
        cam.fieldOfView = Mathf.Lerp(a.fov, b.fov, k);
    }

    public static float At(Key[] keys, float t)
    {
        if (keys == null || keys.Length == 0) return 0f;
        int n = 0;
        while (n + 1 < keys.Length && t >= keys[n + 1].at) n++;
        if (n + 1 >= keys.Length) return keys[n].value;
        return Mathf.Lerp(keys[n].value, keys[n + 1].value, Mathf.SmoothStep(0f, 1f, (t - keys[n].at) / (keys[n + 1].at - keys[n].at)));
    }
}
