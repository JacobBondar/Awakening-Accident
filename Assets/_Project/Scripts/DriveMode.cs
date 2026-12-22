using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ליל 7: שלוש סצנות מהצד (משרד, בר, מכונית), ואז נוהגים. חומקים מתנועה בזמן שהעיניים נעצמות והמכונית סוטה.
// התנגשות = מוות רגיל, וחוזרים לתחילת הנהיגה. בסוף רמזור אדום ותאונה שאי אפשר למנוע (RedLight), ואז EndingSequence.
public class DriveMode : NightMode
{
    [SerializeField] LaneParams lanes = new LaneParams();
    [SerializeField] LaneMover mover;
    [SerializeField] FollowCam follow;
    [SerializeField] DriveRoad roadPrefab;
    [SerializeField] VignetteSet[] vignettes;
    [SerializeField] GameObject rainPrefab;
    [SerializeField] RuntimeAnimatorController locomotion;

    [Header("Drive")]
    [SerializeField] float speed = 22f;
    [SerializeField] float finale = 70f;                // מטרים לפני העצירה: מכאן השחקן כבר לא שולט
    [SerializeField] float halfWidth = 0.85f, halfLength = 2f;  // לבדיקת פגיעה, קצת פחות ממה שרואים
    [SerializeField] float carLength = 4.3f;
    [SerializeField] float drift = 0.6f, sleepDrift = 1.2f;     // מ'/שנ' לצד. חזק יותר כשהעיניים עצומות

    [Header("The shadow at the roadside: distance, x")]
    [SerializeField] Vector2[] shadowSpots = { new Vector2(255f, 7.2f), new Vector2(530f, 6.4f), new Vector2(780f, 5.6f) };

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioSource source;
    [SerializeField] AudioSource engine;                // לולאה
    [SerializeField] AudioClip carEngine, blackoutBreath, trafficHorn, carHit;

    enum Part { Vignettes, Drive, Finale }

    Part part;
    bool input, rolling;                                // rolling: נוסעים בלי קלט (המסך נפתח, או הסוף)
    DriveRoad road;
    DriveCar car;
    VignetteSet[] sets;
    Transform rain, roadShadow;
    Camera cam;
    Volume lens;
    DepthOfField dof;
    CameraClearFlags savedClear;
    Color savedBackground;
    float savedReflections, yaw, roll, spin = 1f;
    bool looked, asleep;
    int shadowSpot, quietFrame;

    public TrafficRun Run { get; private set; }
    public DriveRoad Road => road;
    public LaneParams Lanes => lanes;
    public LaneMover Mover => mover;
    public float DriveSpeed => speed;
    public Vector2 HalfSize => new Vector2(halfWidth, halfLength);
    public float Lids { get; private set; }
    public string Now => part == Part.Vignettes ? $"vignette {System.Array.FindIndex(sets, s => s != null && s.gameObject.activeSelf)}" : part.ToString();
    public int CrashRow { get; private set; } = -1;

    // ---------- NightMode ----------

    public override bool OwnsCamera => true;
    public override float Speed => mover.Speed;
    public override bool LookOn { get; set; }
    public override bool MoveOn
    {
        get => input;
        set { input = value; if (value) rolling = false; }
    }

    public override LevelInfo BuildLevel(Transform parent)
    {
        for (int k = 0; k < 10; k++)
        {
            int seed = Nm.Seed + k;
            var data = LaneGenerator.Generate(seed, lanes, out int attempts);
            if (data == null) { Debug.LogError($"{Night.name}: no valid traffic for seed {seed}, trying the next one"); continue; }
            Run = new TrafficRun(data, lanes, speed);
            road = Instantiate(roadPrefab);
            road.name = "Level_Drive";
            var level = road.Build(Run, mover.motion, seed, finale, parent);
            Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, {data.rows.Count} rows, {road.FinishZ:0} m to the red light");
            return level;
        }
        return null;
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        Nm.Controller.enabled = false;                  // LaneMover מזיז את המכונית
        foreach (var r in Nm.Controller.Animator.GetComponentsInChildren<Renderer>()) r.enabled = false; // החלונות אטומים: הנהג לא נראה
        car = Nm.Player.GetComponentInChildren<DriveCar>();
        mover.steering = LaneMover.Steering.Free;
        mover.Init(Nm.Player.GetComponent<CharacterController>(), level.spawnPoint.position);
        mover.TargetSpeed = speed;

        cam = Nm.PlayerCamera.GetComponent<Camera>();
        savedClear = cam.clearFlags;
        savedBackground = cam.backgroundColor;
        savedReflections = RenderSettings.reflectionIntensity;
        looked = true;
        cam.clearFlags = CameraClearFlags.SolidColor;   // הערפל לא חל על השמיים
        cam.backgroundColor = Night.fogColor;
        RenderSettings.reflectionIntensity = 0.08f;     // שלא ישתקפו שמי יום בכביש הרטוב

        lens = gameObject.AddComponent<Volume>();
        lens.isGlobal = true;
        lens.priority = 10f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        dof = profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focalLength.Override(70f);
        dof.aperture.Override(4f);
        lens.sharedProfile = profile;

        // הסצנות רחוק מהכביש. הראשונה כבר מוכנה כשהעיניים נפתחות
        follow.enabled = false;
        sets = new VignetteSet[vignettes.Length];
        for (int i = 0; i < sets.Length; i++)
        {
            sets[i] = Instantiate(vignettes[i], level.transform);
            sets[i].transform.position = new Vector3(-600f - 150f * i, 0f, 0f);
            sets[i].gameObject.SetActive(false);
        }
        if (sets.Length > 0) ShowSet(0);
    }

    // ---------- סצנות הפתיחה ----------

    void ShowSet(int i)
    {
        sets[i].Show(Nm);
        Focus(sets[i].Play(0f, cam));
        if (sets[i].sound != null) source.PlayOneShot(sets[i].sound);
    }

    void Focus(float meters)
    {
        dof.active = meters > 0f;
        if (meters > 0f) dof.focusDistance.Override(meters);
    }

    public override IEnumerator Opening()
    {
        for (int i = 0; i < sets.Length; i++)
        {
            var set = sets[i];
            if (i > 0)
            {
                ShowSet(i);
                yield return null;                      // פריים אחד במסך שחור: הגוף מגיע למושב
                StartCoroutine(Nm.Transition.Fade(Color.black, 1f, 0f, 0.5f));
            }
            else if (HudUI.Instance != null) HudUI.Instance.Objective("Space - skip", 4f);

            bool said = false;
            for (float t = 0f; t < set.seconds && !(t > 0.6f && SkipPressed()); t += Time.deltaTime)
            {
                Focus(set.Play(t, cam));
                if (!said && t >= set.lineAt)
                {
                    said = true;
                    if (HudUI.Instance != null) HudUI.Instance.Subtitle(set.line, set.lineSeconds);
                }
                yield return null;
            }
            yield return Nm.Transition.Fade(Color.black, 0f, 1f, 0.35f);
            if (HudUI.Instance != null) HudUI.Instance.Clear();
            source.Stop();
            set.gameObject.SetActive(false);
        }
        foreach (var s in sets) Destroy(s.gameObject);

        // כבר על הכביש, במהירות מלאה
        BeginDrive();
        yield return Nm.Transition.Fade(Color.black, 1f, 0f, 0.8f);
    }

    // לא קוראים מקש בזמן Pause, וגם לא בפריים של Resume (אותו Space או Enter שלחץ על הכפתור)
    bool SkipPressed()
    {
        if (PauseMenu.IsPaused || Time.timeScale <= 0f) { quietFrame = Time.frameCount + 1; return false; }
        var kb = Keyboard.current;
        return kb != null && Time.frameCount > quietFrame
            && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
    }

    // ---------- נהיגה ----------

    void BeginDrive()
    {
        part = Part.Drive;
        Focus(0f);
        if (rain == null)
        {
            rain = Instantiate(rainPrefab, Level.transform).transform;
            roadShadow = Nm.CreateShadowCopy(Level.transform).transform;
            follow.baseFov = Night.fieldOfView;
            follow.Init(cam, Nm.Player);
            follow.enabled = true;
            if (carEngine != null) { engine.clip = carEngine; engine.loop = true; engine.Play(); }
        }
        mover.ResetTo(mover.motion.lanes / 2);
        rolling = true;
        CrashRow = -1;
        yaw = roll = 0f;
        asleep = false;
        car.Brake(false);
        car.Headlights(1f);
        car.Tilt(0f, 0f, 0f);
        shadowSpot = 0;
        road.Restore();
        follow.speed01 = 1f;
        follow.sideSpeed = 0f;
        follow.Snap();
        Nm.Intro.SetEyes(Lids = 0f);
    }

    public override void OnRespawn() => BeginDrive();

    public override IEnumerator DeathPose(DeathCause cause)
    {
        rolling = false;
        Nm.Intro.SetEyes(Lids = 0f);
        car.Brake(true);
        follow.Shake(0.45f);
        Play(carHit);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = 1f - Mathf.Exp(-5f * t);
            car.Tilt(5f * Mathf.Sin(k * Mathf.PI), spin * 32f * k, spin * 4f * Mathf.Sin(k * Mathf.PI));
            car.Headlights(Mathf.Repeat(t * 9f, 1f) < 0.5f ? 0.15f : 1f); // מהבהבים
            yield return null;
        }
    }

    // הרמזור. רץ אחרי CompleteNight: הקלט כבוי, busy דלוק, ולכן אי אפשר למות באמצע או לברוח
    public override IEnumerator BeforeEnd()
    {
        part = Part.Finale;
        rolling = true;
        if (roadShadow != null) roadShadow.gameObject.SetActive(false);
        Invoke(nameof(HideTraffic), 1.2f);              // בזמן שהעיניים עצומות: מי שנשאר מאחור לא ייכנס בנו
        yield return road.Crossing.Play(new RedLight.Ride
        {
            nm = Nm, mover = mover, follow = follow, cam = cam, car = car, carLength = carLength,
            focus = Focus, heroPrefab = Night.characterPrefab, locomotion = locomotion,
        });
        engine.Stop();
    }

    void HideTraffic() => road.HideTraffic();

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || part == Part.Vignettes || road == null) return;

        var m = mover.motion;
        if (part == Part.Drive && !Nm.Busy)
        {
            Lids = Run.Lids(mover.Z);
            Nm.Intro.SetEyes(Lids);
            if (Lids > 0.5f && !asleep) Play(blackoutBreath);
            asleep = Lids > 0.5f;
        }
        // סוטה לאט, ומתחלף בלי קצב קבוע. בעצימה הכיוון נשאר אחד
        mover.drift = Mathf.Lerp(drift, sleepDrift, Lids) * DriftSide(mover.Z);
        mover.InputOn = input || rolling;
        mover.Tick(dt);
        road.Tick(mover.Z, dt);

        if (part == Part.Drive && !Nm.Busy)
        {
            if (Run.Hits(m.X, mover.LastZ, mover.Z, halfWidth, halfLength, m, road.carSize, out int row, out int lane))
            {
                spin = m.X >= m.LaneX(lane) ? 1f : -1f; // הצד שאליו נסתובב
                if (Nm.Kill(DeathCause.Crash)) { CrashRow = row; road.Crash(row, lane, m, m.X, mover.Z); Play(trafficHorn); }
            }
            else if (mover.Z >= road.FinishZ) Nm.CompleteNight();
        }

        follow.speed01 = Mathf.InverseLerp(0f, speed, mover.Speed);
        follow.sideSpeed = m.VelX;
        if (CrashRow < 0) Lean(dt, m.VelX);
        RoadShadow();
    }

    public static float DriftSide(float z) => Mathf.Clamp(1.6f * Mathf.Sin(z * 0.021f + 0.6f) + 0.7f * Mathf.Sin(z * 0.053f), -1f, 1f);

    void Lean(float dt, float side)
    {
        float k = 1f - Mathf.Exp(-9f * dt);
        float brake = part == Part.Finale && mover.Speed < speed * 0.97f && mover.Speed > 1f ? 1f : 0f;
        roll = Mathf.Lerp(roll, side * 0.55f, k);       // המרכב נוטה החוצה מהפנייה
        yaw = Mathf.Lerp(yaw, side * 1.6f, k);
        car.Tilt(brake * 2f + Mathf.Sin(Time.time * 31f) * 0.12f, yaw, roll);
    }

    // עומד בצד הדרך מתחת לפנס. עברנו אותו: הוא כבר מחכה בהמשך, קרוב יותר לכביש
    void RoadShadow()
    {
        if (roadShadow == null || part != Part.Drive) return;
        while (shadowSpot < shadowSpots.Length && mover.Z > shadowSpots[shadowSpot].x + 8f) shadowSpot++;
        bool on = shadowSpot < shadowSpots.Length;
        if (roadShadow.gameObject.activeSelf != on) roadShadow.gameObject.SetActive(on);
        if (!on) return;
        Vector3 pos = mover.Origin + new Vector3(shadowSpots[shadowSpot].y, 0f, shadowSpots[shadowSpot].x);
        Vector3 to = Nm.Player.position - pos;
        to.y = 0f;
        roadShadow.SetPositionAndRotation(pos, Quaternion.LookRotation(to)); // תמיד מסתכל עלינו
    }

    void LateUpdate()
    {
        // הטיפות נופלות 1.2 שנ', ולכן הענן לפני המצלמה לפי המהירות
        if (rain != null) rain.position = new Vector3(cam.transform.position.x, rain.position.y, cam.transform.position.z + 14f + mover.Speed * 0.6f);
    }

    void Play(AudioClip clip) { if (clip != null) source.PlayOneShot(clip); }

    // מיד כש-NightManager מכבה את ה-Mode, לפני שהסוף לוקח את המצלמה
    void OnDisable()
    {
        if (Nm != null && Nm.Controller != null) Nm.Controller.enabled = true;
        if (Nm != null && Nm.Intro != null && part != Part.Vignettes) Nm.Intro.SetEyes(0f);
        if (!looked) return;
        looked = false;
        RenderSettings.reflectionIntensity = savedReflections;
        if (cam == null) return;
        cam.clearFlags = savedClear;
        cam.backgroundColor = savedBackground;
    }

    void OnDestroy()
    {
        if (lens != null && lens.sharedProfile != null) Destroy(lens.sharedProfile); // נוצר בזמן ריצה
    }
}
