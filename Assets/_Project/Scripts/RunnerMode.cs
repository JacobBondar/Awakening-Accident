using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ליל 2, 1983: בורח על האופניים מנערים גדולים. מהירות קבועה, שלושה נתיבים, A/D ו-Space.
// פגיעה במכשול לא הורגת: היא מאטה אותו והם מתקרבים. נתפס = מוות. בסוף מחסן, והדלת נסגרת לפניהם.
public class RunnerMode : NightMode, ILaneRun
{
    [SerializeField] LaneParams lanes = new LaneParams();
    [SerializeField] LaneKit kit;
    [SerializeField] LaneMover mover;
    [SerializeField] FollowCam follow;
    [SerializeField] BullyPack pack;
    [SerializeField] ChaseGap chase = new ChaseGap();

    [Header("Speed")]
    [SerializeField] float startSpeed = 9f;             // עולה עד lanes.speed, המהירות שבה המסלול הוכח
    [SerializeField] float hitSlow = 0.55f, hitSeconds = 0.8f;

    [Header("Rider")]
    [SerializeField] float halfWidth = 0.22f, halfLength = 0.45f;   // הגוף לבדיקת פגיעה, קטן ממה שרואים
    [SerializeField] float leanPerSpeed = 3.4f, maxLean = 24f;      // מעלות לכל מ'/שנ' לרוחב

    [Header("Camera")]
    [SerializeField] float threatPullBack = 2.4f;       // המצלמה נסוגה כשהם קרובים, ואז רואים אותם
    [SerializeField] float hitSurge = 2.2f;             // מטרים. אחרי פגיעה הם מזנקים קדימה לרגע (רק מה שרואים, לא המרחק האמיתי)

    [Header("Text")]
    [SerializeField] string controls = "A / D - change lane     Space - jump";
    [SerializeField] string goalText = "Get to the shed!";
    [SerializeField] string openingShout = "Hey! Get back here!";
    [SerializeField] string[] closeShouts = { "We almost got him!", "Grab him!" };
    [SerializeField] string doorShout = "Open the door!";

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip bulliesShout, obstacleHit, bikeBell, laneChangeSound, doorSlam;

    LaneTrack track;
    Transform visual;                       // מתחת לשחקן: הדמות והאופניים
    Volume danger;                          // שוליים אדומים כשהם קרובים
    bool goalShown;
    int hitRow = -1, shouts;
    float wobble, pitch, surge;

    public LaneData Data => track != null ? track.Data : null;
    public LaneMover Mover => mover;
    public float RowZ(int row) => Data.z[row];
    public LaneParams Lanes => lanes;
    public ChaseGap Chase => chase;
    public BullyPack Pack => pack;
    public LaneTrack Track => track;
    public int Hits { get; private set; }   // מתחילת הניסיון הנוכחי

    // ---------- NightMode ----------

    public override bool OwnsCamera => true;
    public override float Speed => mover.Speed;
    public override bool MoveOn { get => mover.InputOn; set => mover.InputOn = value; }
    public override bool LookOn { get; set; }           // אין מבט בעכבר, רק זוכרים בשביל Pause

    public override LevelInfo BuildLevel(Transform parent)
    {
        for (int k = 0; k < 10; k++)
        {
            int seed = Nm.Seed + k;
            var data = LaneGenerator.Generate(seed, lanes, out int attempts);
            if (data == null) { Debug.LogError($"{Night.name}: no valid track for seed {seed}, trying the next one"); continue; }
            Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, {data.rows.Count} rows");
            var level = LaneLevelBuilder.Build(data, kit, mover.motion, seed, parent);
            track = level.GetComponent<LaneTrack>();
            return level;
        }
        return null;
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        Nm.Controller.enabled = false;                  // LaneMover מזיז את השחקן
        visual = Nm.Controller.Animator.transform;
        while (visual.parent != Nm.Player) visual = visual.parent;
        mover.motion.jumpHeight = Night.jumpHeight;
        mover.Init(Nm.Player.GetComponent<CharacterController>(), level.spawnPoint.position);
        mover.Steered += OnSteered;
        mover.Bumped += OnBumped;

        pack.Init(mover.motion, Data, mover.Origin);
        chase.Reset();
        pack.ResetTo(20f, mover.motion.Lane);           // רחוקים בפתיחה, ומגיעים ב-Opening

        follow.baseFov = Night.fieldOfView;
        follow.Init(Nm.PlayerCamera.GetComponent<Camera>(), Nm.Player);
        // העיניים נפתחות על הפנים שלו, והם מאחור
        follow.Cut(mover.Origin + new Vector3(1.5f, 1.15f, 3.1f), mover.Origin + new Vector3(-0.35f, 1.1f, -1f));

        danger = gameObject.AddComponent<Volume>();
        danger.isGlobal = true;
        danger.priority = 10f;
        danger.weight = 0f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var v = profile.Add<Vignette>(true);
        v.color.Override(new Color(0.45f, 0.02f, 0.02f));
        v.intensity.Override(0.5f);
        v.smoothness.Override(0.55f);
        danger.sharedProfile = profile;
    }

    public override IEnumerator Opening()
    {
        Say(openingShout, 2f);
        Play(bulliesShout);
        float from = pack.Shown;
        for (float t = 0f; t < 1.9f; t += Time.deltaTime)
        {
            pack.Tick(Time.deltaTime, 0f, mover.motion.Lane, 9f, Mathf.Lerp(from, chase.start, t / 1.5f));
            yield return null;
        }
        Play(bikeBell);
        follow.Follow(0.9f);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            pack.Tick(Time.deltaTime, 0f, mover.motion.Lane, 0f, chase.Value);
            yield return null;
        }
    }

    public override void OnStarted()
    {
        if (HudUI.Instance != null) HudUI.Instance.Objective(controls);
        if (Nm.Shadow == null) return;
        Nm.Shadow.lookSeconds = 0.4f;                   // במהירות הזאת אין זמן להסתכל שנייה שלמה
        Nm.Shadow.hideDistance = 8f;
        Nm.Shadow.peekSeconds = 0.45f;
    }

    public override void OnRespawn()
    {
        track.RestoreAll();
        mover.ResetTo(mover.motion.lanes / 2);
        chase.Reset();
        pack.ResetTo(chase.start, mover.motion.Lane);
        hitRow = -1;
        Hits = shouts = 0;
        wobble = pitch = surge = 0f;
        goalShown = false;
        danger.weight = 0f;
        follow.pullBack = follow.speed01 = follow.sideSpeed = 0f;
        follow.Snap();
    }

    // נתפס: הם סוגרים עליו בזמן שהוא נופל עם האופניים
    public override IEnumerator DeathPose(DeathCause cause)
    {
        chase.Hit();
        follow.Shake(0.12f);
        yield return base.DeathPose(cause);
    }

    public override IEnumerator BeforeEnd()
    {
        if (HudUI.Instance != null) HudUI.Instance.Clear();
        danger.weight = 0f;
        var shed = track.Shed;
        Vector3 o = mover.Origin;
        float doorZ = shed.transform.position.z - o.z;
        mover.AutoDrive(shed.stopPoint.position.x - o.x, shed.stopPoint.position.z - o.z, 10f);
        // מבפנים: הוא נכנס, ומאחוריו הם מגיעים
        yield return Until(() => mover.Z > doorZ - 4.5f, 2f);
        follow.Cut(shed.cameraPoint.position, shed.cameraLook.position);
        pack.Finish(mover.Z, doorZ - 2f, 6.5f);         // החיתוך מסתיר את זה שהם זזו מעט אחורה
        yield return Until(() => mover.Z > doorZ + 1.2f, 2f);
        Play(bulliesShout);
        yield return shed.CloseDoor(0.45f);
        Debug.Log($"{Night.name}: door shut, nearest bully {doorZ - pack.FrontZ:0.0} m from it, player {mover.Z - doorZ:0.0} m inside");
        Play(doorSlam);
        follow.Shake(0.08f);
        Say(doorShout, 1.5f);
        StartCoroutine(shed.Rattle(2f));
        yield return Until(() => mover.Speed < 0.2f, 1f);
    }

    static IEnumerator Until(System.Func<bool> done, float max)
    {
        for (float t = 0f; t < max && !done(); t += Time.deltaTime) yield return null;
    }

    // ---------- כל פריים ----------

    void Update()
    {
        float dt = Time.deltaTime;
        if (track == null || dt <= 0f) return;

        float progress = Mathf.Clamp01(mover.Z / Data.length);
        mover.TargetSpeed = Mathf.Lerp(startSpeed, lanes.speed, progress);
        mover.Tick(dt);

        bool playing = !Nm.Busy && mover.InputOn;
        if (playing)
        {
            chase.Step(dt);
            CheckHits();
            // קודם רואים אותם מגיעים, ואז נתפס. Kill מסרב בשנייה שאחרי חזרה, ולכן מנסים כל פריים
            if (chase.Caught && pack.Shown < chase.caught + 0.7f) Nm.Kill(DeathCause.Caught);
            if (!goalShown && progress > 0.3f)
            {
                goalShown = true;
                if (HudUI.Instance != null) HudUI.Instance.Objective(goalText);
            }
        }
        // בפתיחה Opening מזיז אותם
        if (playing || mover.Z > 0f) pack.Tick(dt, mover.Z, mover.motion.Lane, mover.Speed, Mathf.Max(chase.Value - (chase.Caught ? 0f : surge), 0.95f, chase.Caught ? 0f : 1.6f));
        surge = Mathf.MoveTowards(surge, 0f, dt * 1.3f);

        float threat = playing ? chase.Threat : 0f;
        danger.weight = Mathf.MoveTowards(danger.weight, threat * (0.8f + 0.2f * Mathf.Sin(Time.time * 7f)), dt * 1.5f);
        follow.pullBack = playing ? Mathf.InverseLerp(6.5f, 2.5f, pack.Shown) * threatPullBack : 0f;
        follow.speed01 = Mathf.InverseLerp(0f, lanes.speed, mover.Speed);
        follow.sideSpeed = mover.motion.VelX;
        if (!Nm.Busy || mover.Auto) Lean(dt);
    }

    void CheckHits()
    {
        var m = mover.motion;
        // רק השורה הקרובה: השורות רחוקות זו מזו בהרבה מאורך האופניים
        int row = Data.NextRow(mover.LastZ - 1.5f);
        if (row >= track.obstacles.Count || row == hitRow) return;
        for (int l = 0; l < m.lanes; l++)
        {
            var o = track.obstacles[row][l];
            if (o == null || o.Gone) continue;
            if (!LaneObstacle.Overlaps(m.X, m.Y, mover.LastZ, mover.Z, halfWidth, halfLength, m.LaneX(l), Data.z[row], o.size)) continue;

            hitRow = row;                               // פגיעה אחת לכל שורה
            Hits++;
            o.Knock(mover.Speed, m.X <= m.LaneX(l) ? 1f : -1f);
            mover.SlowFor(hitSlow, hitSeconds);
            chase.Hit();
            follow.Shake(0.16f);
            wobble = 1f;
            surge = hitSurge;
            Play(obstacleHit);
            if (!chase.Caught && closeShouts.Length > 0)
            {
                Say(closeShouts[shouts++ % closeShouts.Length], 1.6f);
                Play(bulliesShout);
            }
            return;
        }
    }

    // הטיה לתוך הפנייה, כידון לצד, אף למעלה בקפיצה, והתנדנדות אחרי פגיעה
    void Lean(float dt)
    {
        var m = mover.motion;
        wobble = Mathf.MoveTowards(wobble, 0f, dt * 1.3f);
        pitch = Mathf.Lerp(pitch, m.Airborne ? Mathf.Clamp(-m.VelY * 3.2f, -16f, 12f) : 0f, 1f - Mathf.Exp(-14f * dt));
        float roll = -Mathf.Clamp(m.VelX * leanPerSpeed, -maxLean, maxLean) + Mathf.Sin(Time.time * 24f) * 13f * wobble;
        float yaw = Mathf.Clamp(m.VelX * 2.2f, -16f, 16f);
        visual.localRotation = Quaternion.Euler(pitch, yaw, roll);
    }

    void OnSteered(int dir) => Play(laneChangeSound);
    void OnBumped() => wobble = Mathf.Max(wobble, 0.3f);

    // ---------- עזרים ----------

    void Play(AudioClip clip) { if (source != null && clip != null) source.PlayOneShot(clip); }
    static void Say(string text, float seconds) { if (HudUI.Instance != null && !string.IsNullOrEmpty(text)) HudUI.Instance.Subtitle(text, seconds); }

    void OnDisable()
    {
        if (Nm != null && Nm.Controller != null) Nm.Controller.enabled = true;
    }

    void OnDestroy()
    {
        if (danger != null && danger.sharedProfile != null) Destroy(danger.sharedProfile); // נוצר בזמן ריצה
    }
}
