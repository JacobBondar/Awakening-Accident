using System.Collections.Generic;
using UnityEngine;

// הצל: הדמות של הלילה בשחור. עומד על המסלול shadowDistance מטרים לפני השחקן, מסתכל עליו,
// הולך (לא קופץ) כדי לשמור על המרחק, ונעלם כשמתקרבים אליו או כשהיעד קרוב מדי.
public class ShadowFigure : MonoBehaviour
{
    public float maxSpeed = 2f;        // מ'/שנ'
    public float vanishRadius = 3f;    // מטרים מהשחקן
    public float fadeSeconds = 0.5f;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    List<Vector3> route;
    float[] cumulative;
    Transform player;
    float distance;
    Animator anim;
    Material mat;
    float alpha;
    bool shown, vanishing;

    public bool Vanished => vanishing;

    public void Init(List<Vector3> route, Transform player, float distance, Animator anim, Material mat)
    {
        this.route = route;
        this.player = player;
        this.distance = distance;
        this.anim = anim;
        this.mat = mat;

        // שלב ידני בלי מסלול (ליל 7): אין לאן ללכת. הצל שם נשלט ע"י AccidentSequence
        if (route == null || route.Count < 2 || player == null)
        {
            this.route = null;
            SetAlpha(0f);
            gameObject.SetActive(false);
            return;
        }

        cumulative = new float[route.Count];
        for (int i = 1; i < route.Count; i++)
            cumulative[i] = cumulative[i - 1] + Vector3.Distance(route[i - 1], route[i]);

        SetAlpha(0f);
        // מתחיל כבר במקום, כדי שלא ירוץ 30 מטר בפתיחה
        float target = ClosestArc(player.position) + distance;
        if (target >= Total) { vanishing = true; gameObject.SetActive(false); return; }
        transform.position = PointAt(target);
        Face();
    }

    void OnDestroy()
    {
        if (mat) Destroy(mat); // החומר נוצר בזמן ריצה לכל צל
    }

    // נקרא אחרי שהעיניים נפתחו
    public void Show() => shown = true;

    // נקרא אחרי Respawn: הצל חוזר למרחק שלו לפני השחקן, ונכנס ב-Fade
    public void Reappear()
    {
        if (route == null || player == null) return;
        float target = ClosestArc(player.position) + distance;
        if (target >= Total) return; // היעד קרוב מדי: נשאר נעלם
        vanishing = false;
        shown = true;
        alpha = 0f;
        SetAlpha(0f);
        transform.position = PointAt(target);
        Face();
        if (anim) anim.SetFloat(SpeedId, 0f);
        gameObject.SetActive(true);
    }

    float Total => cumulative[cumulative.Length - 1];

    void Update()
    {
        if (route == null || player == null) return;

        float s = ClosestArc(player.position);
        float target = s + distance;
        Vector3 flatPlayer = player.position; flatPlayer.y = transform.position.y;
        if (target >= Total || Vector3.Distance(flatPlayer, transform.position) < vanishRadius)
            vanishing = true;

        float moved = 0f;
        if (!vanishing)
        {
            Vector3 goal = PointAt(target);
            Vector3 next = Vector3.MoveTowards(transform.position, goal, maxSpeed * Time.deltaTime);
            moved = Vector3.Distance(next, transform.position) / Mathf.Max(0.0001f, Time.deltaTime);
            transform.position = next;
        }
        Face();
        if (anim) anim.SetFloat(SpeedId, moved);

        if (vanishing) alpha = Mathf.MoveTowards(alpha, 0f, Time.deltaTime / fadeSeconds);
        else if (shown) alpha = Mathf.MoveTowards(alpha, 1f, Time.deltaTime / fadeSeconds);
        SetAlpha(alpha);
        if (vanishing && alpha <= 0f) gameObject.SetActive(false);
    }

    void Face()
    {
        Vector3 d = player.position - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
    }

    void SetAlpha(float a)
    {
        if (mat) mat.SetColor(BaseColorId, new Color(0f, 0f, 0f, a));
    }

    // המרחק לאורך המסלול של הנקודה הקרובה ביותר לשחקן
    float ClosestArc(Vector3 p)
    {
        float best = float.MaxValue, arc = 0f;
        for (int i = 0; i < route.Count - 1; i++)
        {
            Vector3 a = route[i], b = route[i + 1];
            Vector3 ab = b - a; ab.y = 0f;
            Vector3 ap = p - a; ap.y = 0f;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float d = (ap - ab * t).sqrMagnitude;
            if (d < best) { best = d; arc = cumulative[i] + t * (cumulative[i + 1] - cumulative[i]); }
        }
        return arc;
    }

    Vector3 PointAt(float arc)
    {
        arc = Mathf.Clamp(arc, 0f, Total);
        for (int i = 0; i < route.Count - 1; i++)
            if (arc <= cumulative[i + 1])
            {
                float len = cumulative[i + 1] - cumulative[i];
                return Vector3.Lerp(route[i], route[i + 1], len > 0f ? (arc - cumulative[i]) / len : 0f);
            }
        return route[route.Count - 1];
    }
}
