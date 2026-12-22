using System.Collections.Generic;
using UnityEngine;

// עכביש שמשוטט בין נקודות עניין ומחכה בהן. רואה בקו ראייה פנוי בלבד: הולך למקום האחרון שבו ראה את התינוק,
// מחפש רגע ומוותר. אחרי שוויתר הוא "עיוור" לכמה שניות, ולכן אף פעם אין רדיפה רצופה. מגע = מוות.
public class SpiderBrain : MonoBehaviour, IDanger
{
    public enum State { Idle, Travel, Alert, GoToLastSeen, Search }

    [Header("Senses")]
    [SerializeField] float sight = 7f;              // מטרים
    [SerializeField] float angle = 130f;            // שדה ראייה מלא
    [SerializeField] float eyeHeight = 0.45f;
    [Header("Moves")]
    [SerializeField] float travelSpeed = 0.8f, chaseSpeed = 1.1f, turnSpeed = 150f;
    [SerializeField] Vector2 waitSeconds = new Vector2(1.5f, 4f);
    [SerializeField] float alertSeconds = 0.7f;     // קופא רגע כשהוא מבחין: הזדמנות לברוח
    [SerializeField] float maxChase = 5f, searchSeconds = 2.5f, cooldown = 4f;
    [SerializeField] float touch = 0.85f;           // מרחק שבו נוגעים
    [Header("Look")]
    [SerializeField] Animator anim;
    [SerializeField] float walkClipSpeed = 0.55f;   // מ'/שנ' שקליפ ההליכה מציג במהירות 1
    [Header("Audio (empty = silent)")]
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip steps;               // לולאה בזמן הליכה
    [SerializeField] AudioClip spotted, attack;

    WalkGrid grid;
    HashSet<Vector2Int> forbidden;                  // ליד ההתחלה והיעד
    List<Vector3> pois;
    Transform player;
    System.Random rng;
    int mask, poi;
    float timer, chase, blind;
    Vector3 lastSeen, startPos;
    readonly List<Vector3> path = new();
    string playing;

    public State Now { get; private set; }
    public int Spotted { get; private set; }
    public int GaveUp { get; private set; }
    public Vector3 DangerPoint => transform.position;
    public float DangerRadius => touch;

    public void Init(WalkGrid grid, List<Vector3> pois, HashSet<Vector2Int> forbidden, Transform player, int seed)
    {
        this.grid = grid; this.pois = pois; this.forbidden = forbidden; this.player = player;
        rng = new System.Random(seed);
        mask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << player.gameObject.layer));
        startPos = pois[0];
        ResetTo();
    }

    // אחרי מוות: חוזר לנקודה הראשונה ומחכה
    public void ResetTo()
    {
        poi = 0;
        transform.SetPositionAndRotation(startPos, Quaternion.Euler(0f, rng.Next(360), 0f));
        path.Clear();
        chase = blind = 0f;
        Wait();
    }

    void Wait()
    {
        Now = State.Idle;
        timer = Mathf.Lerp(waitSeconds.x, waitSeconds.y, (float)rng.NextDouble());
    }

    void Update()
    {
        if (grid == null || Time.deltaTime <= 0f) return;
        var nm = NightManager.Instance;
        if (nm == null) return;
        if (nm.Busy) { Play("Idle", 1f); Steps(false); return; }

        blind -= Time.deltaTime;
        bool sees = blind <= 0f && Sees();
        if (sees) lastSeen = player.position;

        float speed = 0f;
        switch (Now)
        {
            case State.Idle:
                timer -= Time.deltaTime;
                if (sees) { Alert(); break; }
                if (timer <= 0f) NextPoi();
                break;

            case State.Travel:
                if (sees) { Alert(); break; }
                if (Follow(travelSpeed)) Wait(); else speed = travelSpeed;
                break;

            case State.Alert:
                Turn(lastSeen - transform.position);
                timer -= Time.deltaTime;
                if (timer <= 0f) { Now = State.GoToLastSeen; chase = 0f; PathTo(lastSeen); }
                break;

            case State.GoToLastSeen:
                chase += Time.deltaTime;
                if (sees && path.Count > 0 && Flat(path[^1] - lastSeen).magnitude > 0.5f) PathTo(lastSeen);
                bool there = Follow(chaseSpeed);
                speed = there ? 0f : chaseSpeed;
                if (there || chase > maxChase) { Now = State.Search; timer = searchSeconds; if (chase > maxChase) blind = searchSeconds + cooldown; }
                break;

            case State.Search:
                // מסתכל לצדדים, ואם הוא רואה שוב לפני שוויתר הוא ממשיך (עד maxChase בסך הכול)
                transform.Rotate(0f, Mathf.Sin((searchSeconds - timer) * 3f) * 80f * Time.deltaTime, 0f);
                timer -= Time.deltaTime;
                if (sees && chase < maxChase && timer < searchSeconds - 0.6f) { Now = State.GoToLastSeen; PathTo(lastSeen); break; }
                if (timer <= 0f) { blind = cooldown; GaveUp++; NextPoi(); }
                break;
        }

        if (Flat(player.position - transform.position).magnitude < touch && nm.Kill(DeathCause.Hit))
        {
            Turn(player.position - transform.position, 9999f);
            Play("Attack", 1f);
            if (source != null && attack != null) source.PlayOneShot(attack);
            return;
        }
        if (Now == State.Alert) Play("Attack", 0.8f);
        else if (speed > 0f) Play("Walk", speed / walkClipSpeed);
        else Play("Idle", 1f);
        Steps(speed > 0f);
    }

    void Alert()
    {
        Now = State.Alert;
        timer = alertSeconds;
        Spotted++;
        if (source != null && spotted != null) source.PlayOneShot(spotted);
    }

    bool Sees()
    {
        Vector3 to = player.position + Vector3.up * 0.3f - (transform.position + Vector3.up * eyeHeight);
        if (to.magnitude > sight) return false;
        if (to.magnitude > 1.5f && Vector3.Angle(transform.forward, Flat(to)) > angle * 0.5f) return false; // קרוב מאוד: מרגיש גם מאחור
        return !Physics.Raycast(transform.position + Vector3.up * eyeHeight, to.normalized, to.magnitude, mask, QueryTriggerInteraction.Ignore);
    }

    void NextPoi()
    {
        for (int i = 0; i < 6; i++)
        {
            int k = rng.Next(pois.Count);
            if (k == poi || !PathTo(pois[k])) continue;
            poi = k;
            Now = State.Travel;
            return;
        }
        Wait();
    }

    bool PathTo(Vector3 target)
    {
        var a = grid.Nearest(transform.position);
        var b = grid.Nearest(target);
        path.Clear();
        if (forbidden.Contains(b)) return false;    // לא נכנס לאזור ההתחלה או היעד: נעצר ומחפש
        var cells = GridPath.Bfs(grid.walk, a, b, forbidden.Contains(a) ? null : forbidden);
        if (cells == null) return false;
        path.AddRange(GridPath.Smooth(grid, cells, 0.6f));
        // הקטע האחרון עד הנקודה עצמה, אם היא במשבצת פנויה
        if (grid.Cell(target) == b)
        {
            if (path.Count > 0) path.RemoveAt(path.Count - 1);
            path.Add(Flat(target));
        }
        return true;
    }

    // true = הגיע
    bool Follow(float speed)
    {
        while (path.Count > 0 && Flat(path[0] - transform.position).magnitude < 0.15f) path.RemoveAt(0);
        if (path.Count == 0) return true;
        Vector3 to = Flat(path[0] - transform.position);
        Turn(to);
        float k = Mathf.Clamp01(1f - Vector3.Angle(transform.forward, to) / 70f); // קודם מסתובב
        transform.position += to.normalized * Mathf.Min(speed * k * Time.deltaTime, to.magnitude);
        return false;
    }

    void Turn(Vector3 to, float rate = 0f)
    {
        to = Flat(to);
        if (to.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), (rate > 0f ? rate : turnSpeed) * Time.deltaTime);
    }

    void Play(string state, float rate)
    {
        if (anim == null) return;
        anim.speed = rate;
        if (playing == state) return;
        playing = state;
        anim.CrossFadeInFixedTime(state, 0.15f);
    }

    void Steps(bool on)
    {
        if (source == null || steps == null) return;
        if (on == source.isPlaying && source.clip == steps) return;
        source.clip = steps; source.loop = true;
        if (on) source.Play(); else source.Stop();
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
