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

    static readonly int RidingId = Animator.StringToHash("Riding");

    int current;
    Transform spawnPoint;
    LevelInfo currentLevel;
    ShadowFigure shadow;
    bool busy;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }
    void Start() => StartCoroutine(LoadNight(Mathf.Clamp(GameSession.StartNight, 0, nights.Length - 1)));

    // בשביל תפריט ה-Pause (שלב 2)
    public int CurrentNight => current;
    public bool IsInputOn => fpc != null && fpc.enabled;
    public bool Busy => busy;

    public void Respawn()
    {
        if (busy) return;
        PlacePlayer();
        if (shadow != null) shadow.Reappear(); // הצל חוזר למרחק שלו לפני השחקן, עם Fade
    }

    public void CompleteNight()
    {
        if (!busy) StartCoroutine(NextNight());
    }

    IEnumerator NextNight()
    {
        busy = true;
        fpc.enabled = false;
        cam.inputEnabled = false;
        // בליל 7 המסך כבר שחור אחרי הקו השטוח: לא מהבהבים לבן מעליו
        if (!transition.Covered) yield return transition.FlashIn();

        if (current + 1 >= nights.Length)
        {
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

    // עוצר או מחזיר את הקלט של השחקן (תנועה ומצלמה)
    public void SetPlayerInput(bool on)
    {
        fpc.enabled = on;
        cam.inputEnabled = on;
    }

    // בשביל PauseMenu: שומרים את מצב התנועה והמצלמה בנפרד ומחזירים בדיוק אותו
    public bool IsLookOn => cam != null && cam.inputEnabled;
    public void SetPlayerInput(bool move, bool look)
    {
        fpc.enabled = move;
        cam.inputEnabled = look;
    }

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
        fpc.enabled = false;
        cam.inputEnabled = false;

        intro.CloseEyes();   // עיניים סגורות מתחת להבזק
        transition.Clear();  // מורידים את הלבן ונשאר שחור

        ApplyLook(night);
        if (music != null) music.PlayNight(night); // crossfade של 2 שנ'. קליפ ריק = שקט
        ApplyCharacter(night);
        ApplyMovement(night);
        ApplyCamera(night);
        BuildLevel(night);
        PlacePlayer();       // כולל cam.SnapBehind
        SpawnShadow(night);  // בלתי נראה עד שהעיניים נפתחות

        // פתיחה בגוף שלישי: המצלמה צמודה לראש, ונסוגה כשהעיניים נפתחות
        cam.zoom = 0.08f;
        cam.inputEnabled = false;
        bool introDone = false, zoomDone = false;
        StartCoroutine(Run(intro.Play(night.yearLabel), () => introDone = true));
        yield return new WaitForSeconds(intro.TextSeconds);
        StartCoroutine(Run(cam.WakeZoom(1.8f), () => zoomDone = true));
        yield return new WaitUntil(() => introDone && zoomDone);

        cam.inputEnabled = true;
        fpc.enabled = true;
        if (shadow != null) shadow.Show();
        busy = false;
    }

    static IEnumerator Run(IEnumerator routine, System.Action done)
    {
        yield return routine;
        done();
    }

    void ApplyLook(NightProfile night)
    {
        globalVolume.sharedProfile = night.volumeProfile;
        RenderSettings.fog = true;
        RenderSettings.fogColor = night.fogColor;
        RenderSettings.fogDensity = night.fogDensity;
        sun.color = night.lightColor;
        sun.intensity = night.lightIntensity;
    }

    // מוחק את הדמות הקודמת, מייצר את הדמות של הלילה בגובה characterHeight, ומחבר אנימציות (ואופניים אם יש)
    void ApplyCharacter(NightProfile night)
    {
        for (int i = visual.childCount - 1; i >= 0; i--)
        {
            var old = visual.GetChild(i).gameObject;
            old.SetActive(false);
            old.transform.SetParent(null);
            Destroy(old);
        }
        fpc.Animator = null;
        Riding = false;
        if (night.characterPrefab == null) return;

        var character = Instantiate(night.characterPrefab, visual);
        character.name = night.characterPrefab.name;
        character.transform.localPosition = Vector3.zero;
        character.transform.localRotation = Quaternion.identity;
        character.transform.localScale = Vector3.one;

        float height = RendererHeight(character);
        if (height > 0.001f)
            character.transform.localScale = Vector3.one * (night.characterHeight / height);

        if (night.shirtMaterial != null)
            foreach (var r in character.GetComponentsInChildren<Renderer>())
                if (r.name.Contains("Shirt")) r.sharedMaterial = night.shirtMaterial;

        foreach (var c in character.GetComponentsInChildren<Collider>()) Destroy(c);

        if (!character.TryGetComponent(out Animator anim))
            anim = character.GetComponentInChildren<Animator>();
        if (anim == null) anim = character.AddComponent<Animator>();
        anim.runtimeAnimatorController = locomotion;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        bool riding = night.vehiclePrefab != null;
        Riding = riding;
        if (riding)
        {
            var bike = Instantiate(night.vehiclePrefab, visual);
            bike.name = night.vehiclePrefab.name;
            bike.transform.localPosition = Vector3.zero;
            bike.transform.localRotation = Quaternion.identity;
            if (bike.TryGetComponent(out BikeRig rig)) anim.gameObject.AddComponent<HeroIK>().Ride(rig, night.characterHeight);
        }
        if (locomotion != null) anim.SetBool(RidingId, riding);
        fpc.Animator = anim;
    }

    static float RendererHeight(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return 0f;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.size.y;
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
        player.height = h;
        player.radius = Mathf.Min(0.4f, h * 0.25f);
        // ה-CharacterController נעצר skinWidth מעל הקרקע. מרימים את הקפסולה באותו מרחק, כדי שהשורש (והרגליים) ייגעו בקרקע
        player.skinWidth = SkinWidth;
        player.minMoveDistance = 0f;
        player.center = new Vector3(0, h / 2f + SkinWidth, 0);
        fpc.CameraTarget.localPosition = new Vector3(0, h * 0.9f, 0);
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

    void BuildLevel(NightProfile night)
    {
        foreach (Transform child in levelRoot) Destroy(child.gameObject);

        LevelInfo level;
        if (night.tileKit != null)
        {
            var data = LevelGenerator.Generate(night.seed, night.generator, out int attempts);
            if (data == null) { Debug.LogError($"No valid level for seed {night.seed}"); return; }
            Debug.Log($"{night.name}: seed {night.seed}, {attempts} attempts, path {data.path.Count - 1}");
            level = LevelBuilder.Build(data, night.tileKit, night.seed, levelRoot);
        }
        else if (night.levelPrefab != null)
        {
            if (!Instantiate(night.levelPrefab, levelRoot).TryGetComponent(out level))
            { Debug.LogError($"{night.name}: levelPrefab has no LevelInfo"); return; }
        }
        else { Debug.LogError($"{night.name}: no tileKit and no levelPrefab"); return; }
        spawnPoint = level.spawnPoint;
        currentLevel = level;
    }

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
        var go = Instantiate(night.characterPrefab, parent);
        go.name = "Shadow_" + night.characterPrefab.name;
        go.transform.localScale = Vector3.one;
        float height = RendererHeight(go);
        if (height > 0.001f) go.transform.localScale = Vector3.one * (night.characterHeight / height);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);

        mat = new Material(shadowMaterial); // עותק לכל צל, כדי לעשות לו Fade
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        if (!go.TryGetComponent(out anim)) anim = go.GetComponentInChildren<Animator>();
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = locomotion;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return go;
    }

    void PlacePlayer()
    {
        player.enabled = false; // CharacterController דורס שינויי מיקום כשהוא פעיל
        player.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
        player.enabled = true;
        cam.SnapBehind(player.transform);
    }
}
