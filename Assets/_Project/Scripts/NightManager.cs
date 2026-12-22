using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

public class NightManager : MonoBehaviour
{
    public static NightManager Instance { get; private set; }

    [SerializeField] NightProfile[] nights;

    [Header("Scene references")]
    [SerializeField] Volume globalVolume;
    [SerializeField] Light sun;
    [SerializeField] Transform levelRoot;
    [SerializeField] CharacterController player;
    [SerializeField, FormerlySerializedAs("playerController")] ThirdPersonController fpc;
    [SerializeField] ThirdPersonCamera cam;
    [SerializeField] Transform visual;                     // הילד Visual של השחקן: כאן נטענת הדמות של הלילה
    [SerializeField] RuntimeAnimatorController locomotion; // PlayerLocomotion
    [SerializeField] Material shadowMaterial;              // Shadow_Self: URP Unlit, שחור, Transparent
    [SerializeField] IntroSequence intro;
    [SerializeField] TransitionEffect transition;
    [SerializeField] EndingSequence ending;                // שלב 8: אחרי הלילה האחרון
    [SerializeField] MusicPlayer music;                    // שלב 9: מוזיקה ואווירה לכל לילה

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioSource sfxSource;
    [SerializeField] AudioClip deathSound;                 // נפגע, נתפס, התנגש
    [SerializeField] AudioClip fallSound;                  // נפל לבור

    public static readonly int DeathState = Animator.StringToHash("Death"); // קליפ FallingDown ב-PlayerLocomotion
    public static readonly int AgonyState = Animator.StringToHash("Agony"); // ידיים על הראש
    static readonly int LocomotionState = Animator.StringToHash("Locomotion");
    static readonly int RidingId = Animator.StringToHash("Riding");

    int current;
    Transform spawnPoint;
    LevelInfo currentLevel;
    ShadowFigure shadow;
    NightMode mode;
    bool busy;
    float safeUntil;                        // שנייה אחרי חזרה ממוות: אי אפשר למות שוב מיד
    AmbientMode sceneAmbientMode;
    Color sceneAmbient;

    // בדיקות: seed אחר בלי לגעת בנכס של הלילה
    public static int? TestSeed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => TestSeed = null;

    void Awake()
    {
        Instance = this;
        sceneAmbientMode = RenderSettings.ambientMode;
        sceneAmbient = RenderSettings.ambientLight;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        StartCoroutine(LoadNight(Mathf.Clamp(GameSession.StartNight, 0, nights.Length - 1)));
    }

    public int CurrentNight => current;
    public NightProfile Profile => nights[current];
    public int Seed => TestSeed ?? nights[current].seed;
    public NightMode Mode => mode;
    public LevelInfo Level => currentLevel;
    public ThirdPersonController Controller => fpc;
    public float PlayerSpeed => mode != null ? mode.Speed : 0f;
    public bool Busy => busy;

    // בשביל PauseMenu: שומרים את מצב התנועה והמצלמה בנפרד ומחזירים בדיוק אותו
    public bool IsInputOn => mode != null && mode.MoveOn;
    public bool IsLookOn => mode != null && mode.LookOn;

    // עוצר או מחזיר את הקלט של השחקן (תנועה ומצלמה)
    public void SetPlayerInput(bool on) => SetPlayerInput(on, on);

    public void SetPlayerInput(bool move, bool look)
    {
        if (mode == null) return;
        mode.MoveOn = move;
        mode.LookOn = look;
        if (!move) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // המוות היחיד במשחק: סכנה, בור, רודפים, תאונה. false = כבר מת, המשחק עסוק, או שאי אפשר למות עכשיו
    public bool Kill(DeathCause cause = DeathCause.Hit)
    {
        if (busy || mode == null || spawnPoint == null) return false;
        if (mode.NoDeath)
        {
            if (cause == DeathCause.Hole) PlacePlayer(); // נפל מהשלב: רק חוזר להתחלה
            return false;
        }
        if (cause != DeathCause.Hole && Time.time < safeUntil) return false;
        busy = true;
        StartCoroutine(Die(cause));
        return true;
    }

    const float FallLimit = 12f; // מטרים מתחת לנקודת ההתחלה. רשת ביטחון לכל שלב, גם בלי FallZone

    void Update()
    {
        if (!busy && spawnPoint != null && player.transform.position.y < spawnPoint.position.y - FallLimit) Kill(DeathCause.Hole);
    }

    // קלט כבוי, נופל, מחשיך, מופיע בהתחלה, מתבהר, קלט דלוק. בערך 2.3 שנ', בזמן מוקטן (Pause עוצר באמצע)
    IEnumerator Die(DeathCause cause)
    {
        SetPlayerInput(false);
        var clip = cause == DeathCause.Hole ? fallSound : deathSound;
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
        Debug.Log($"NightManager: died ({cause})");

        yield return mode.DeathPose(cause);
        yield return transition.Fade(Color.black, 0f, 1f, 0.5f);

        PlacePlayer();
        mode.OnRespawn();
        if (shadow != null) shadow.Reappear();
        yield return new WaitForSeconds(0.2f);
        yield return transition.Fade(Color.black, 1f, 0f, 0.6f);

        transition.Clear();
        SetPlayerInput(true);
        safeUntil = Time.time + 1f;
        busy = false;
    }

    // מפיל הצידה את כל מה שמתחת ל-Visual (דמות ואופניים), סביב הרגליים. PlacePlayer מחזיר
    public IEnumerator TipOver(float degrees, float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            visual.localRotation = Quaternion.Euler(0f, 0f, degrees * k * k);
            yield return null;
        }
        visual.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }

    // מחזיר את הדמות לעמידה אחרי מוות או סוף לילה
    void ResetPose()
    {
        visual.localRotation = Quaternion.identity;
        var anim = fpc.Animator;
        if (anim != null && anim.TryGetComponent(out HeroIK ik)) ik.ReleaseHead();
        if (anim != null && anim.HasState(0, LocomotionState)) anim.Play(LocomotionState, 0, 0f);
    }

    // false = עסוק (פתיחה, מוות, סוף) או שהלילה עוד לא מוכן להסתיים
    public bool CompleteNight()
    {
        if (busy || mode == null || !mode.CanComplete) return false;
        busy = true;
        StartCoroutine(NextNight());
        return true;
    }

    IEnumerator NextNight()
    {
        SetPlayerInput(false);
        yield return mode.BeforeEnd();
        // בליל 7 המסך כבר שחור אחרי הקו השטוח: לא מהבהבים לבן מעליו
        if (!transition.Covered)
        {
            StartCoroutine(mode.EndPose());
            yield return transition.FlashIn();
        }

        if (current + 1 >= nights.Length)
        {
            RemoveMode(); // שלא יילחם עם הסוף על המצלמה
            PlayEnding();
            yield break;
        }
        yield return LoadNight(current + 1);
    }

    // הסוף (שלב 8): ההתעוררות בבית החולים, הכותרת והקרדיטים. busy נשאר true עד שהסצנה נטענת מחדש
    void PlayEnding()
    {
        if (ending == null) { Debug.LogError("NightManager: no EndingSequence (run Build Phase 8)"); return; }
        StartCoroutine(ending.Play());
    }

    // ---------- בשביל AccidentSequence (ליל 7, בנוי ביד) ----------

    public Transform Player => player.transform;
    public ThirdPersonCamera PlayerCamera => cam;
    public TransitionEffect Transition => transition;

    // ---------- בשביל EndingSequence (שלב 8) ו-Footsteps (שלב 9) ----------

    public Transform LevelRoot => levelRoot;
    public Volume GlobalVolume => globalVolume;
    public Light Sun => sun;
    public IntroSequence Intro => intro;
    public bool Riding { get; private set; } // הלילה הנוכחי על אופניים: אין צעדים

    // עותק שחור של הדמות של הלילה, עומד במקום (בלי ShadowFigure). בליל 7 הרצף שולט בו
    public GameObject CreateShadowCopy(Transform parent)
    {
        return ShadowCopy(nights[current], parent, out _, out _);
    }

    IEnumerator LoadNight(int index)
    {
        busy = true;
        current = index;
        NightProfile night = nights[index];
        SaveSystem.Save(index, night.yearLabel);
        Debug.Log($"[Save] Saved night {index} ({night.yearLabel})");

        intro.CloseEyes();   // עיניים סגורות מתחת להבזק
        transition.Clear();  // מורידים את הלבן ונשאר שחור

        RemoveMode();
        ClearLevel();
        CreateMode(night);
        SetPlayerInput(false);

        ApplyLook(night);
        if (music != null) music.PlayNight(night); // crossfade של 2 שנ'. קליפ ריק = שקט
        ApplyCharacter(night);
        ApplyMovement(night);
        ApplyCamera(night);
        currentLevel = mode.BuildLevel(levelRoot);
        if (currentLevel == null) yield break;
        spawnPoint = currentLevel.spawnPoint;
        PlacePlayer();       // כולל cam.SnapBehind
        mode.OnLevelReady(currentLevel);
        SpawnShadow(night);  // בלתי נראה עד שהעיניים נפתחות

        // פתיחה בגוף שלישי: המצלמה צמודה לראש, ונסוגה כשהעיניים נפתחות
        bool introDone = false, zoomDone = mode.OwnsCamera;
        cam.zoom = zoomDone ? 1f : 0.08f;
        StartCoroutine(Run(intro.Play(night.yearLabel), () => introDone = true));
        yield return new WaitForSeconds(intro.TextSeconds);
        if (!zoomDone) StartCoroutine(Run(cam.WakeZoom(1.8f), () => zoomDone = true));
        yield return new WaitUntil(() => introDone && zoomDone);
        yield return mode.Opening();

        SetPlayerInput(true);
        if (shadow != null) shadow.Show();
        busy = false;
        mode.OnStarted();
    }

    static IEnumerator Run(IEnumerator routine, System.Action done)
    {
        yield return routine;
        done();
    }

    void CreateMode(NightProfile night)
    {
        mode = night.modePrefab != null
            ? Instantiate(night.modePrefab, transform)
            : new GameObject(nameof(WalkMode)).AddComponent<WalkMode>();
        mode.transform.SetParent(transform, false);
        mode.Bind(this, night);
        cam.enabled = !mode.OwnsCamera;
    }

    void RemoveMode()
    {
        if (mode == null) return;
        SetPlayerInput(false);
        mode.gameObject.SetActive(false);
        Destroy(mode.gameObject);
        mode = null;
    }

    // כיבוי לפני Destroy: המחיקה קורית רק בסוף הפריים, והקוליידרים הישנים צריכים להיעלם מיד
    void ClearLevel()
    {
        foreach (Transform child in levelRoot)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        currentLevel = null;
        shadow = null;
    }

    void ApplyLook(NightProfile night)
    {
        globalVolume.sharedProfile = night.volumeProfile;
        RenderSettings.fog = true;
        RenderSettings.fogColor = night.fogColor;
        RenderSettings.fogDensity = night.fogDensity;
        sun.color = night.lightColor;
        sun.intensity = night.lightIntensity;
        bool flat = night.ambient.a > 0f;
        RenderSettings.ambientMode = flat ? AmbientMode.Flat : sceneAmbientMode;
        RenderSettings.ambientLight = flat ? night.ambient : sceneAmbient;
    }

    // הדמות של הלילה, ואופניים אם יש
    void ApplyCharacter(NightProfile night)
    {
        ClearVisual();
        Riding = false;
        if (night.characterPrefab == null) return;
        var anim = SetCharacter(night.characterPrefab, night.characterHeight, night.shirtMaterial);

        Riding = night.vehiclePrefab != null;
        if (Riding)
        {
            var bike = Instantiate(night.vehiclePrefab, visual);
            bike.name = night.vehiclePrefab.name;
            bike.transform.localPosition = Vector3.zero;
            bike.transform.localRotation = Quaternion.identity;
            if (bike.TryGetComponent(out BikeRig rig)) anim.GetComponent<HeroIK>().Ride(rig, night.characterHeight);
        }
        anim.SetBool(RidingId, Riding);
    }

    // מחליף את הגוף של השחקן (גם באמצע לילה: החליפה בחתונה). shirt = חומר לחולצה, ריק = של ה-prefab
    public Animator SetCharacter(GameObject prefab, float height, Material shirt = null)
    {
        ClearVisual();
        var character = CharacterFactory.Spawn(prefab, visual, height, locomotion, out Animator anim);
        if (shirt != null)
            foreach (var r in character.GetComponentsInChildren<Renderer>())
                if (r.name.Contains("Shirt")) r.sharedMaterial = shirt;
        anim.gameObject.AddComponent<HeroIK>().Init(height);
        fpc.Animator = anim;
        return anim;
    }

    void ClearVisual()
    {
        for (int i = visual.childCount - 1; i >= 0; i--)
        {
            var old = visual.GetChild(i).gameObject;
            old.SetActive(false);
            old.transform.SetParent(null);
            Destroy(old);
        }
        fpc.Animator = null;
    }

    const float SkinWidth = 0.02f;

    void ApplyMovement(NightProfile night)
    {
        fpc.MoveSpeed = night.moveSpeed;
        fpc.SprintSpeed = night.sprintSpeed;
        fpc.SpeedChangeRate = night.speedChangeRate;
        fpc.RotationSpeed = night.rotationSpeed;
        fpc.JumpHeight = night.jumpHeight;

        float h = night.characterHeight;
        SetBody(h, Mathf.Min(0.4f, h * 0.25f), h * 0.9f);
    }

    // מידות הקפסולה וגובה המצלמה מעל הקרקע (תינוק זוחל, אופניים, מכונית)
    public void SetBody(float height, float radius, float cameraHeight)
    {
        player.height = height;
        player.radius = radius;
        // ה-CharacterController נעצר skinWidth מעל הקרקע. מרימים את הקפסולה באותו מרחק, כדי שהשורש (והרגליים) ייגעו בקרקע
        player.skinWidth = SkinWidth;
        player.minMoveDistance = 0f;
        player.center = new Vector3(0, height / 2f + SkinWidth, 0);
        fpc.CameraTarget.localPosition = new Vector3(0, cameraHeight, 0);
    }

    void ApplyCamera(NightProfile night)
    {
        cam.distance = night.cameraDistance;
        cam.shoulderOffset = night.shoulderOffset;
        if (cam.TryGetComponent(out Camera c)) c.fieldOfView = night.fieldOfView;
        // מקום סגור (יש תקרה): המצלמה לא עולה גבוה, כדי שלא תיכנס לתקרה
        bool indoors = night.tileKit != null && night.tileKit.ceilingMaterial != null;
        cam.maxPitch = indoors ? IndoorMaxPitch : OutdoorMaxPitch;
    }

    const float OutdoorMaxPitch = 60f, IndoorMaxPitch = 35f;

    // הצל: עותק שחור של הדמות של הלילה, ילד של שורש השלב (נמחק יחד איתו)
    void SpawnShadow(NightProfile night)
    {
        shadow = null;
        if (night.shadowDistance <= 0f || night.characterPrefab == null || currentLevel == null) return;
        if (currentLevel.route == null || currentLevel.route.Count < 2) return; // שלב ידני (בלי מסלול): אין צל אוטומטי

        var go = ShadowCopy(night, currentLevel.transform, out Animator anim, out Material mat);
        shadow = go.AddComponent<ShadowFigure>();
        shadow.Init(currentLevel.route, player.transform, night.shadowDistance, anim, mat);
    }

    GameObject ShadowCopy(NightProfile night, Transform parent, out Animator anim, out Material mat)
    {
        var go = CharacterFactory.Spawn(night.characterPrefab, parent, night.characterHeight, locomotion, out anim);
        go.name = "Shadow_" + night.characterPrefab.name;

        mat = new Material(shadowMaterial); // עותק לכל צל, כדי לעשות לו Fade
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        return go;
    }

    void PlacePlayer()
    {
        player.enabled = false; // CharacterController דורס שינויי מיקום כשהוא פעיל
        player.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
        player.enabled = true;
        Physics.SyncTransforms();
        fpc.ResetMotion();
        ResetPose();
        cam.SnapBehind(player.transform);
    }
}
