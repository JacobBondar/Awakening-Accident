using System.Collections.Generic;
using UnityEngine;

// הליצן: הולך בעקבות התינוק על השביל שהתינוק עצמו עשה, ולכן אף פעם לא נתקע.
// כשהתינוק עומד הוא מתקרב לאט עד שהוא עומד לידו בקצה המסך. כשהתינוק זז הוא נשאר מאחור. אין לו Collider, הוא לא הורג ולא חוסם.
// על האובייקט של ה-Animator (מסתכל על התינוק ב-IK).
[RequireComponent(typeof(Animator))]
public class ClownFollower : MonoBehaviour
{
    public float far = 9f, near = 0.5f;             // מטרים על השביל
    public float creepSpeed = 0.9f, nearCreepSpeed = 0.35f, backSpeed = 0.55f;
    public float stillDelay = 1.2f;                 // שניות עמידה לפני שהוא מתחיל להתקרב
    public float side = 1.35f;                      // סטייה הצידה כשהוא קרוב, כדי שלא יעמוד בין המצלמה לתינוק
    public AudioClip laugh;                         // ריק = שקט. מנוגן כשהוא מגיע קרוב
    public AudioSource source;
    public Renderer[] renderers;

    const float Step = 0.4f, MeetDistance = 3f;
    static readonly int SpeedId = Animator.StringToHash("Speed"), GroundedId = Animator.StringToHash("Grounded");

    readonly List<Vector3> trail = new();
    Transform player;
    Animator anim;
    float gap, still, hidden, sideNow, sideSign = 1f, speedNow;
    bool laughed;
    int mask;

    public float Gap => gap;                        // לבדיקות
    public bool Visible { get; private set; }

    public void Init(Transform player)
    {
        this.player = player;
        TryGetComponent(out anim);
        anim.SetBool(GroundedId, true);
        renderers = GetComponentsInChildren<Renderer>();
        mask = LayerMask.GetMask("LevelProps", "LevelWalls");
        ResetTo();
    }

    public void ResetTo()
    {
        trail.Clear();
        trail.Add(player.position);
        gap = far;
        still = hidden = sideNow = 0f;
        laughed = false;
        Show(false);
    }

    void Show(bool on)
    {
        Visible = on;
        foreach (var r in renderers) if (r) r.enabled = on;
    }

    void Update()
    {
        if (player == null || Time.deltaTime <= 0f) return;
        Vector3 me = player.position;
        if (Flat(me - trail[^1]).magnitude > Step) trail.Add(me);
        if (trail.Count > 200) trail.RemoveAt(0);

        var nm = NightManager.Instance;
        bool moving = nm != null && nm.PlayerSpeed > 0.15f;
        if (nm != null && nm.Busy) moving = true;       // לא מתקרב במוות ובפתיחה
        still = moving ? 0f : still + Time.deltaTime;
        if (moving) { gap = Mathf.Min(far, gap + backSpeed * Time.deltaTime); if (gap > 4f) laughed = false; }
        else if (still > stillDelay && (Visible || trail.Count * Step > 4f)) gap = Mathf.MoveTowards(gap, near, Mathf.Lerp(nearCreepSpeed, creepSpeed, Mathf.InverseLerp(near, 6f, gap)) * Time.deltaTime);

        // התינוק הסתובב והולך אליו: נעלם וחוזר מאוחר יותר, רחוק מאחור
        float direct = Flat(transform.position - me).magnitude;
        if (Visible && moving && direct < MeetDistance && Vector3.Dot(player.forward, Flat(transform.position - me)) > 0f) { hidden = 3f; gap = far; }
        hidden -= Time.deltaTime;

        if (!PointBehind(gap, out Vector3 pos, out Vector3 along) || hidden > 0f) { if (Visible) Show(false); return; }

        // קרוב: זז הצידה, לצד הפנוי. אין צד פנוי: לא מתקרב מעבר למצלמה
        float wantSide = Mathf.InverseLerp(4.5f, 2.6f, gap) * side;
        Vector3 right = Vector3.Cross(Vector3.up, along);
        if (gap < 4.5f)
        {
            // הצד נבחר לפי המקום הסופי, ליד התינוק. בדרך הוא עובר דרך שיחים כמו רוח
            PointBehind(near, out Vector3 last, out Vector3 dir);
            Vector3 r = Vector3.Cross(Vector3.up, dir);
            bool Free(float s) => !Physics.CheckCapsule(last + r * s * side + Vector3.up * 0.4f, last + r * s * side + Vector3.up * 1.6f, 0.25f, mask);
            if (!Free(sideSign))
            {
                if (Free(-sideSign) && sideNow < 0.3f) sideSign = -sideSign;
                else { wantSide = 0f; gap = Mathf.Max(gap, 3.2f); }
            }
        }
        sideNow = Mathf.MoveTowards(sideNow, wantSide, Time.deltaTime * 0.8f);
        pos += right * sideSign * sideNow;

        Vector3 before = transform.position;
        if (!Visible) { transform.position = pos; before = pos; Show(true); }
        transform.position = Vector3.MoveTowards(before, pos, 4f * Time.deltaTime);
        float v = Flat(transform.position - before).magnitude / Time.deltaTime;
        speedNow = Mathf.Lerp(speedNow, v, Time.deltaTime * 6f);
        anim.SetFloat(SpeedId, speedNow);

        Vector3 look = Flat(me - transform.position);
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 5f);

        if (!laughed && gap < near + 0.6f)
        {
            laughed = true;
            if (source != null && laugh != null) source.PlayOneShot(laugh);
        }
    }

    // הנקודה על השביל, distance מטרים אחורה מהתינוק. false = עוד לא הלך מספיק
    bool PointBehind(float distance, out Vector3 pos, out Vector3 along)
    {
        Vector3 from = player.position;
        for (int i = trail.Count - 1; i >= 0; i--)
        {
            float d = Flat(from - trail[i]).magnitude;
            if (d >= distance)
            {
                pos = Vector3.Lerp(from, trail[i], distance / d);
                along = Flat(from - trail[i]).normalized;
                return true;
            }
            distance -= d;
            from = trail[i];
        }
        pos = from; along = Vector3.forward;
        return false;
    }

    void OnAnimatorIK(int layer)
    {
        if (player == null) return;
        anim.SetLookAtWeight(1f, 0.25f, 0.9f, 0f, 0.5f);
        anim.SetLookAtPosition(player.position + Vector3.up * 0.3f);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
