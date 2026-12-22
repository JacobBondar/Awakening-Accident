using UnityEngine;

// הצל: תמיד המבוגר בחליפה, כדמות כהה. מציץ ממסתור (LevelInfo.cover) לפני השחקן,
// מתחבא כשמסתכלים עליו רגע, כשמתקרבים או כשעוברים אותו, ואז מציץ ממקום אחר, רחוק יותר.
// אין לו Collider: לא הורג ולא חוסם. NightManager מייצר אותו; HoldAt מציב אותו במקום קבוע (הבר, הסלון החשוך).
public class ShadowFigure : MonoBehaviour
{
    public enum State { Waiting, Peeking, Watching, Hiding, Held }

    public float lookSeconds = 1f;      // כמה זמן מותר להסתכל עליו
    public float lookAngle = 12f;       // מעלות ממרכז המסך שנחשבות הסתכלות
    public float hideDistance = 4f;     // קרוב מזה: מתחבא
    public float peekSeconds = 0.7f, hideSeconds = 0.25f, maxWatch = 8f;

    const float Lean = 11f, Height = 1.8f;

    LevelInfo level;
    Transform player;
    Camera cam;
    Animator anim;
    ShadowSkin skin;
    System.Random rng;
    float distance;
    int mask;

    bool shown;
    float timer, looked, unseen, slide;         // slide: 0 = מוסתר, 1 = מציץ
    int spot = -1, lastSpot = -1;
    float lastArc = -1f;
    Vector3 hidden, peek, leanAxis;     // leanAxis: ציר ההטיה של הגוף אל הצד שממנו מציץ
    float lift;                         // מעל גדר: כמה הגוף יורד כשהוא מוסתר

    public State Now { get; private set; } = State.Waiting;
    public int Peeks { get; private set; }

    public void Init(LevelInfo level, Transform player, Camera cam, float distance, int seed)
    {
        this.level = level;
        this.player = player;
        this.cam = cam;
        this.distance = distance;
        rng = new System.Random(seed);
        hideDistance = Mathf.Min(hideDistance, 0.6f * distance);
        if (level.crowded) hideDistance = Mathf.Min(hideDistance, 2.8f);
        mask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << player.gameObject.layer));
        TryGetComponent(out skin);
        if (!TryGetComponent(out anim)) anim = GetComponentInChildren<Animator>();
        anim.speed = 0.35f; // כמעט לא זז
        skin.Alpha = 0f;
        timer = NextWait();
    }

    // נקרא אחרי שהעיניים נפתחו
    public void Show() => shown = true;

    // אחרי מוות: מתחיל מחדש, לפני השחקן
    public void ResetTo()
    {
        if (Now == State.Held) return;
        Now = State.Waiting;
        spot = lastSpot = -1;
        lastArc = -1f;
        timer = NextWait();
        skin.Alpha = 0f;
    }

    // עומד במקום קבוע, גלוי, עד Release
    public void HoldAt(Vector3 pos, Quaternion rot)
    {
        Now = State.Held;
        transform.SetPositionAndRotation(pos, rot);
    }

    // נעלם וחוזר להציץ ממסתורים
    public void Release()
    {
        if (Now != State.Held) return;
        hidden = peek = transform.position;
        leanAxis = Vector3.zero;
        lift = 0f;
        slide = 1f;
        spot = -1;
        Now = State.Hiding;
    }

    float NextWait() => 0.6f + (float)rng.NextDouble() * 1.4f;

    void Update()
    {
        if (player == null || !shown || Time.deltaTime <= 0f) return;
        switch (Now)
        {
            case State.Waiting:
                timer -= Time.deltaTime;
                if (timer > 0f) return;
                if (!Choose()) { timer = 0.2f; return; }
                Now = State.Peeking;
                looked = unseen = 0f;
                slide = 0f;
                Peeks++;
                break;

            case State.Peeking:
                slide = Mathf.MoveTowards(slide, 1f, Time.deltaTime / peekSeconds);
                if (slide >= 1f) { Now = State.Watching; timer = maxWatch; }
                if (TooClose) Now = State.Hiding;
                break;

            case State.Watching:
                timer -= Time.deltaTime;
                looked = LookedAt() ? looked + Time.deltaTime : Mathf.Max(0f, looked - Time.deltaTime);
                // השחקן עבר פינה וכבר אין קו ראייה, או התרחק: לא מחכים לו שם
                unseen = Clear(cam.transform.position, HeadPoint) ? 0f : unseen + Time.deltaTime;
                if (looked >= lookSeconds || unseen > 1.5f || TooClose || Passed || timer <= 0f) Now = State.Hiding;
                break;

            case State.Hiding:
                slide = Mathf.MoveTowards(slide, 0f, Time.deltaTime / hideSeconds);
                if (slide > 0f) break;
                lastSpot = spot;
                if (spot >= 0) lastArc = level.cover[spot].arc;
                Now = State.Waiting;
                timer = NextWait();
                break;

            case State.Held:
                skin.Alpha = Mathf.MoveTowards(skin.Alpha, 1f, Time.deltaTime * 2f);
                return;
        }
        Pose();
    }

    void Pose()
    {
        float k = Mathf.SmoothStep(0f, 1f, slide);
        Vector3 pos = Vector3.Lerp(hidden, peek, k);
        Vector3 to = player.position - pos;
        to.y = 0f;
        Quaternion face = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to) : transform.rotation;
        transform.SetPositionAndRotation(pos + Vector3.down * lift * (1f - k), Quaternion.AngleAxis(Lean * k, leanAxis) * face);
        skin.Alpha = Now == State.Waiting ? 0f : Mathf.Clamp01(slide * 2.5f); // מתגלה מאחורי המסתור, לא באוויר
    }

    // הראש תמיד אל המצלמה: הוא מסתכל על השחקן
    void OnAnimatorIK(int layer)
    {
        if (cam == null || anim == null) return;
        anim.SetLookAtWeight(1f, 0.1f, 0.9f, 0f, 0.6f);
        anim.SetLookAtPosition(cam.transform.position);
    }

    // ---------- בחירת מסתור ----------

    // במקום צפוף (מסדרון) אין מסתור רחוק שרואים: מסתפקים בקרוב יותר
    bool Choose()
    {
        float speed = NightManager.Instance != null ? NightManager.Instance.PlayerSpeed : 0f;
        return Choose(hideDistance + 1.5f + speed * 0.6f) || Choose(hideDistance + 1f);
    }

    // הכי קרוב למרחק הרצוי, רצוי קדימה מהקודם ובשדה הראייה. חייבים קו ראייה פנוי אל ההצצה, ומסתור אמיתי לפניה
    bool Choose(float near)
    {
        Vector3 eye = cam.transform.position;
        float playerArc = level.ArcAt(player.position), best = float.MaxValue;
        spot = -1;
        for (int i = 0; i < level.cover.Count; i++)
        {
            var c = level.cover[i];
            if (i == lastSpot) continue;
            if (level.RouteLength > 0f && c.arc < playerArc + 0.5f) continue;
            float d = Flat(c.point - player.position).magnitude;
            if (d < near || d > distance * 1.6f + 4f) continue;

            float score = Mathf.Abs(d - distance);
            if (level.RouteLength > 0f && c.arc <= lastArc) score += distance;                // רחוק יותר מהפעם הקודמת
            float angle = Vector3.Angle(Flat(cam.transform.forward), Flat(c.point - eye));
            if (angle > cam.fieldOfView * 0.75f) score += distance * 0.7f;                     // עדיף איפה שאפשר לראות אותו
            if (score >= best) continue;
            if (!Place(c, eye, out Vector3 h, out Vector3 p, out Vector3 axis, out float down)) continue;
            best = score;
            spot = i;
            hidden = h; peek = p; leanAxis = axis; lift = down;
        }
        return spot >= 0;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    bool Clear(Vector3 eye, Vector3 p)
    {
        if (Physics.Linecast(eye, p, mask, QueryTriggerInteraction.Ignore)) return false;
        var ray = new Ray(eye, p - eye);
        float length = (p - eye).magnitude;
        foreach (var c in level.crowns)
            if (c.IntersectRay(ray, out float d) && d < length) return false;
        return true;
    }

    bool Place(CoverSpot c, Vector3 eye, out Vector3 h, out Vector3 p, out Vector3 axis, out float down)
    {
        h = p = axis = Vector3.zero;
        down = 0f;
        Vector3 away = Flat(c.point - eye).normalized;
        Vector3 head = Vector3.up * Height * 0.88f, chest = Vector3.up * Height * 0.6f;
        if (c.kind == CoverSpot.Kind.Over)
        {
            // עומד מעבר לגדר, ורק הראש והכתפיים מעליה
            if (Vector3.Dot(c.a, eye - c.point) <= 0f) return false;
            h = p = c.point - c.a * 0.35f;
            p.y += c.size - Height * 0.76f;
            h.y = p.y;
            down = Height * 0.3f;
            return Clear(eye, p + head);
        }

        int first = rng.Next(2);
        for (int k = 0; k < 2; k++)
        {
            Vector3 dir; // לאן יוצאים מהמסתור
            if (c.kind == CoverSpot.Kind.Trunk)
            {
                Vector3 side = Vector3.Cross(Vector3.up, away) * ((k + first) % 2 == 0 ? 1f : -1f);
                h = c.point + away * (c.size + 0.25f);
                p = h + side * (c.size + 0.12f);
                dir = side;
            }
            else
            {
                Vector3 beside = k == 0 ? c.a : c.b;  // עומד ליד הפאה הזאת
                dir = k == 0 ? c.b : c.a;             // ומציץ מעבר לפינה, אל הפאה שהשחקן רואה
                h = c.point + beside * 0.3f - dir * 0.45f;
                p = h + dir * 0.5f;
                if (Vector3.Dot(dir, eye - c.point) <= 0f) continue;
            }
            if (!Clear(eye, p + head) || Clear(eye, h + chest)) continue;
            axis = Vector3.Cross(Vector3.up, dir);
            return true;
        }
        return false;
    }

    // ---------- השחקן ----------

    bool TooClose => Flat(player.position - transform.position).magnitude < hideDistance;
    bool Passed => spot >= 0 && level.RouteLength > 0f && level.ArcAt(player.position) > level.cover[spot].arc + 1.5f;

    Vector3 HeadPoint => transform.position + Vector3.up * Height * 0.88f;

    bool LookedAt()
    {
        Vector3 p = HeadPoint, eye = cam.transform.position;
        return Vector3.Angle(cam.transform.forward, p - eye) < lookAngle && Clear(eye, p);
    }
}
