using System;
using UnityEngine;

// סצנת פתיחה אחת: תפאורה, צילום או שניים, משפט אחד, ורשימת רגעים (Cue). הזמן מגיע מבחוץ (DriveMode), ולכן Pause ודילוג פשוטים.
public class VignetteSet : MonoBehaviour
{
    public enum Act { Move, Show, Hide }

    // Move: target עובר מ-from ל-to (מיקום וסיבוב). Show/Hide: מדליק או מכבה ברגע at. הסדר ברשימה = סדר הזמנים
    [Serializable]
    public class Cue
    {
        public Act act;
        public Transform target, from, to;
        public float at, seconds;
        public bool steady;             // מהירות קבועה (הליכה), במקום האטה בקצוות
    }

    public float seconds = 12f;
    public string line;
    public float lineAt = 5f, lineSeconds = 4f;
    public AudioClip sound;             // ריק = שקט

    // תנועת מצלמה אחת, מ-at ועד הצילום הבא (או סוף הסצנה)
    [Serializable]
    public class Shot
    {
        public Transform camFrom, camTo, lookFrom, lookTo, focus;   // focus = מי חד
        public float at, fov = 35f;
    }

    [Header("Camera")]
    [SerializeField] Shot[] shots;

    [Header("Moments")]
    [SerializeField] Cue[] cues;
    [SerializeField] Transform shadowAt;    // ריק = בלי הצל
    [SerializeField] float shadowIn, shadowOut = 99f;

    ShadowSkin shadow;

    public float Clock { get; private set; }

    public void Show(NightManager nm)
    {
        gameObject.SetActive(true);
        if (shadowAt == null) return;
        var go = nm.CreateShadowCopy(transform);
        go.transform.SetPositionAndRotation(shadowAt.position, shadowAt.rotation);
        shadow = go.GetComponent<ShadowSkin>();
        shadow.Alpha = 0f;
    }

    // מחזיר את מרחק הפוקוס
    public float Play(float time, Camera cam)
    {
        Clock = time;
        RunCues(cues, time);
        if (shadow != null) shadow.Alpha = Mathf.Min((time - shadowIn) / 0.8f, (shadowOut - time) / 0.25f);

        int n = 0;
        while (n + 1 < shots.Length && time >= shots[n + 1].at) n++;
        var s = shots[n];
        float end = n + 1 < shots.Length ? shots[n + 1].at : seconds, k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.at, end, time));
        Vector3 pos = Vector3.Lerp(s.camFrom.position, s.camTo.position, k);
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.Lerp(s.lookFrom.position, s.lookTo.position, k) - pos));
        cam.fieldOfView = s.fov;
        return Vector3.Distance(pos, s.focus.position);
    }

    // גם סרט הפתיחה (OpeningScene) משתמש ברגעים האלה
    public static void RunCues(Cue[] cues, float time)
    {
        for (int i = 0; i < cues.Length; i++)
        {
            var c = cues[i];
            if (time < c.at || Replaced(cues, i, time)) continue;
            if (c.act != Act.Move)
            {
                bool on = c.act == Act.Show;
                if (c.target.gameObject.activeSelf != on) c.target.gameObject.SetActive(on);
                continue;
            }
            float m = c.seconds <= 0f ? 1f : Mathf.Clamp01((time - c.at) / c.seconds);
            if (!c.steady) m = Mathf.SmoothStep(0f, 1f, m);
            c.target.SetPositionAndRotation(Vector3.Lerp(c.from.position, c.to.position, m), Quaternion.Slerp(c.from.rotation, c.to.rotation, m));
        }
    }

    // רגע מאוחר יותר של אותו target כבר התחיל
    static bool Replaced(Cue[] cues, int i, float time)
    {
        for (int j = i + 1; j < cues.Length && cues[j].at <= time; j++)
            if (cues[j].target == cues[i].target) return true;
        return false;
    }
}
