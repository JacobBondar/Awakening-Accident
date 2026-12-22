using System.Collections.Generic;
using UnityEngine;

// הצל של לילה 5: תמיד רחוק מאחור. עומד בין המכוניות ומסתכל. מסתכלים עליו רגע או מתקרבים אליו: הוא נעלם,
// וחוזר לעמוד מאחור כשהשחקן התקדם. אין לו Collider. על אותו אובייקט של ShadowSkin.
[RequireComponent(typeof(ShadowSkin))]
public class JamShadow : MonoBehaviour
{
    public float distance = 20f, minDistance = 14f, maxDistance = 30f, lookSeconds = 1.8f;

    readonly List<Vector3> spots = new();   // מקומות שאפשר לעמוד בהם, לא במעבר של אופנועים
    ShadowSkin skin;
    Animator anim;
    Transform player;
    Camera cam;
    int mask;
    float looked, wait = 1f;
    bool standing, held;

    public bool Visible => skin != null && skin.Alpha > 0.5f;
    public int Stands { get; private set; }

    public void Init(IEnumerable<Vector3> spots, Transform player, Camera cam)
    {
        this.spots.AddRange(spots);
        this.player = player;
        this.cam = cam;
        skin = GetComponent<ShadowSkin>();
        skin.Alpha = 0f;
        if (!TryGetComponent(out anim)) anim = GetComponentInChildren<Animator>();
        anim.speed = 0.35f;
        mask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << player.gameObject.layer));
    }

    public void ResetTo()
    {
        standing = false;
        wait = 2f;
        skin.Alpha = 0f;
    }

    // הסוף: עומד על הכביש ומסתכל איך הניידת נוסעת
    public void HoldAt(Vector3 pos, Vector3 lookAt)
    {
        held = true;
        transform.position = pos;
        Face(lookAt);
        skin.Alpha = 1f;
    }

    void Update()
    {
        if (player == null || Time.deltaTime <= 0f || held) return;
        if (standing)
        {
            Face(player.position);
            Vector3 to = Head(transform.position) - cam.transform.position;
            float d = Vector3.Distance(transform.position, player.position);
            bool seen = Vector3.Angle(cam.transform.forward, to) < 14f && Sees(transform.position);
            looked = seen ? looked + Time.deltaTime : 0f;
            if (looked > lookSeconds || d < minDistance || d > maxDistance) { standing = false; wait = looked > lookSeconds ? 3f : 0.5f; }
        }
        else if ((wait -= Time.deltaTime) <= 0f && skin.Alpha <= 0f)
        {
            wait = 0.4f;
            if (Choose()) { standing = true; looked = 0f; Stands++; }
        }
        skin.Alpha = Mathf.MoveTowards(skin.Alpha, standing ? 1f : 0f, Time.deltaTime * (standing ? 1.2f : 3f));
    }

    static Vector3 Head(Vector3 p) => p + Vector3.up * 1.6f;

    bool Sees(Vector3 spot) => !Physics.Linecast(Head(player.position), Head(spot), mask, QueryTriggerInteraction.Ignore);

    // הכי קרוב ל-distance מאחורי השחקן (z קטן יותר), עם קו ראייה אליו
    bool Choose()
    {
        float best = 12f;
        Vector3 at = Vector3.zero;
        foreach (var s in spots)
        {
            float back = player.position.z - s.z;
            if (back < minDistance + 2f || back > maxDistance - 3f) continue;
            float score = Mathf.Abs(back - distance) + Mathf.Abs(Mathf.Abs(s.x - player.position.x) - 2.6f) * 1.2f; // לא בדיוק מאחוריו: הגוף של השחקן היה מסתיר אותו
            if (score >= best || !Sees(s)) continue;
            best = score;
            at = s;
        }
        if (best >= 12f) return false;
        transform.position = at;
        Face(player.position);
        return true;
    }

    void Face(Vector3 p)
    {
        Vector3 to = p - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
    }

    void OnAnimatorIK(int layer)
    {
        if (cam == null || anim == null) return;
        anim.SetLookAtWeight(1f, 0.1f, 0.9f, 0f, 0.6f);
        anim.SetLookAtPosition(held ? cam.transform.position : Head(player.position));
    }
}
