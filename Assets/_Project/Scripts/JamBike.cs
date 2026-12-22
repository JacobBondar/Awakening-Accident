using System.Collections.Generic;
using UnityEngine;

// אופנוע שעובר במעבר בין שני נתיבים, תמיד לקראת השחקן, ונעלם מאחורי המשאיות שליד ההתחלה.
// אזהרה לפני כל נסיעה: פנס, צופר, וחצים על הכביש שמהבהבים. החצים שלפניו נדלקים 25 מ' מראש. מגע = מוות.
public class JamBike : MonoBehaviour, IDanger
{
    public enum State { Waiting, Warning, Riding, Stopped }

    [SerializeField] Transform body;                // נוטה בפניות
    [SerializeField] Transform[] wheels;
    [SerializeField] BikeRig rig;
    [SerializeField] GameObject riderPrefab;
    [SerializeField] RuntimeAnimatorController locomotion;
    [SerializeField] float riderHeight = 1.75f;
    [SerializeField] Light headlight;
    [SerializeField] Material markIdle, markWarn;
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip horn;                // ריק = שקט. בתחילת האזהרה, ושוב כשהשחקן לפניו
    [SerializeField] AudioClip motorbikePass;       // ריק = שקט. לולאה בזמן הנסיעה

    public float speed = 9f, warnSeconds = 2.8f, ahead = 25f, pauseMin = 3f, pauseMax = 6f;

    const float WheelRadius = 0.31f;
    static readonly int RidingId = Animator.StringToHash("Riding");

    readonly List<Vector3> path = new();
    float[] arc;
    float laneFrom, at, timer, roll;
    Renderer[] marks, looks;
    float[] markArc;
    bool[] markOn;
    Collider hit;
    Transform player;
    System.Random rng;
    bool honked;

    public State Now { get; private set; } = State.Waiting;
    public int Runs { get; private set; }

    // points: כל הדרך בעולם. laneFrom: באיזה מרחק הוא נכנס למעבר עצמו
    public void Init(List<Vector3> points, float laneFrom, List<GameObject> roadMarks, Transform player, int seed)
    {
        path.AddRange(points);
        this.laneFrom = laneFrom;
        this.player = player;
        rng = new System.Random(seed);
        arc = new float[path.Count];
        for (int i = 1; i < path.Count; i++) arc[i] = arc[i - 1] + Vector3.Distance(path[i - 1], path[i]);

        marks = roadMarks.ConvertAll(m => m.GetComponentInChildren<Renderer>()).ToArray();
        markArc = new float[marks.Length];
        markOn = new bool[marks.Length];
        for (int i = 0; i < marks.Length; i++) markArc[i] = Nearest(marks[i].transform.position);

        CharacterFactory.Spawn(riderPrefab, body, riderHeight, locomotion, out Animator anim);
        anim.SetBool(RidingId, true);
        var ik = anim.gameObject.AddComponent<HeroIK>();
        ik.Init(riderHeight);
        ik.Ride(rig, riderHeight);

        looks = GetComponentsInChildren<Renderer>();
        hit = GetComponent<Collider>();
        ResetTo();
    }

    float Nearest(Vector3 p)
    {
        int best = 0;
        for (int i = 1; i < path.Count; i++) if ((path[i] - p).sqrMagnitude < (path[best] - p).sqrMagnitude) best = i;
        return arc[best];
    }

    // אחרי מוות: הפסקה, ואז אזהרה מלאה לפני הנסיעה הבאה
    public void ResetTo()
    {
        at = 0f;
        timer = 1.5f + (float)rng.NextDouble() * pauseMax;
        Show(false);
        Now = State.Waiting;
        Place();
        Marks();
    }

    public void Stop()
    {
        Show(false);
        Now = State.Stopped;
        Marks();
    }

    void Show(bool on)
    {
        foreach (var r in looks) r.enabled = on;
        headlight.enabled = on;
        hit.enabled = on;
        if (!on && source != null) source.Stop();
    }

    void Update()
    {
        if (player == null || Now == State.Stopped || Time.deltaTime <= 0f) return;
        timer -= Time.deltaTime;
        if (Now == State.Waiting && timer <= 0f)
        {
            Now = State.Warning;
            timer = warnSeconds;
            honked = false;
            Show(true);
            Place();
            Honk();
        }
        else if (Now == State.Warning && timer <= 0f)
        {
            Now = State.Riding;
            Runs++;
            if (source != null && motorbikePass != null) { source.clip = motorbikePass; source.loop = true; source.Play(); }
        }
        else if (Now == State.Riding)
        {
            at += speed * Time.deltaTime;
            if (at >= arc[^1])
            {
                at = 0f;
                timer = Mathf.Lerp(pauseMin, pauseMax, (float)rng.NextDouble());
                Now = State.Waiting;
                Show(false);
            }
            Place();
            Vector3 to = player.position - transform.position;
            if (!honked && at > laneFrom && to.magnitude < ahead && Vector3.Angle(transform.forward, to) < 12f) { honked = true; Honk(); }
        }
        Marks();
    }

    void Honk() { if (source != null && horn != null) source.PlayOneShot(horn); }

    Vector3 PointAt(float s)
    {
        s = Mathf.Clamp(s, 0f, arc[^1]);
        int i = 1;
        while (i < path.Count - 1 && arc[i] < s) i++;
        return Vector3.Lerp(path[i - 1], path[i], Mathf.InverseLerp(arc[i - 1], arc[i], s));
    }

    void Place()
    {
        Vector3 p = PointAt(at), dir = PointAt(at + 0.4f) - PointAt(at - 0.4f);
        if (dir.sqrMagnitude < 0.0001f) dir = path[1] - path[0];
        var rot = Quaternion.LookRotation(dir);
        Vector3 next = PointAt(at + 1.6f) - PointAt(at + 0.8f);
        float turn = next.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(dir, next, Vector3.up) : 0f;
        roll = Mathf.Lerp(roll, Mathf.Clamp(-turn * 0.9f, -28f, 28f), Time.deltaTime * 8f);
        transform.SetPositionAndRotation(p, rot);
        body.localRotation = Quaternion.Euler(0f, 0f, roll);
        foreach (var w in wheels) w.localRotation = Quaternion.Euler(at / WheelRadius * Mathf.Rad2Deg % 360f, 0f, 0f);
    }

    // חצים: כל הכניסה מהבהבת באזהרה, ובנסיעה דולקים 25 מ' לפניו
    void Marks()
    {
        bool blink = Mathf.Repeat(Time.time * 3f, 1f) < 0.6f;
        for (int i = 0; i < marks.Length; i++)
        {
            float d = markArc[i] - at;
            bool on = Now == State.Warning ? blink && markArc[i] < laneFrom + ahead + 5f : Now == State.Riding && d > -1f && d < ahead + (blink ? 5f : 0f);
            if (on == markOn[i] && marks[i].sharedMaterial != null) continue;
            markOn[i] = on;
            marks[i].sharedMaterial = on ? markWarn : markIdle;
        }
    }

    void OnTriggerEnter(Collider other) => Touch(other);
    void OnTriggerStay(Collider other) => Touch(other);

    void Touch(Collider other)
    {
        if (Now == State.Riding && other.CompareTag("Player") && NightManager.Instance != null) NightManager.Instance.Kill(DeathCause.Hit);
    }

    // ---------- לשחקן האוטומטי: הסכנה היא כל הקטע שלפניו ----------

    Vector3 danger;
    int dangerFrame = -1;

    public Vector3 DangerPoint
    {
        get
        {
            if (dangerFrame == Time.frameCount) return danger;  // נקרא אלפי פעמים בחישוב מסלול אחד
            dangerFrame = Time.frameCount;
            if (player == null || Now == State.Waiting || Now == State.Stopped) return danger = new Vector3(1000f, -1000f, 0f);
            float from = Now == State.Warning ? laneFrom - 3f : at - 1f, to = (Now == State.Warning ? laneFrom : at) + ahead;
            return danger = PointAt(Mathf.Clamp(Nearest(player.position), from, to));
        }
    }
    public float DangerRadius => 0.6f;
}
