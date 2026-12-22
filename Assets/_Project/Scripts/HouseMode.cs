using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ליל 6, 2023: הבית. לילה שקט: אין אויבים ואין מוות. שלושה זיכרונות, כל אחד מביא חלק מהמריבה, ואז הספה.
// הבית עצמו קבוע (shell), והתוכן מ-HouseGenerator: איפה הזיכרונות ואיך הרהיטים עומדים.
public class HouseMode : CollectMode
{
    [Header("Built by Stage11Night6Builder")]
    [SerializeField] GameObject shell;                  // קירות, רצפות, מדרגות, חלונות, אורות
    [SerializeField] GameObject[] pieces;               // רהיטים לפי שם ב-HouseCatalog
    [SerializeField] GameObject[] memoryPrefabs;        // glove, photo, bottle: ‏Collectible + Trigger ברדיוס 0.6
    [SerializeField] GameObject sonPrefab;
    [SerializeField] RuntimeAnimatorController sonController; // SittingIdle בלולאה
    [SerializeField] float sonHeight = 1.62f;

    [Header("Feel")]
    [SerializeField] float bodyRadius = 0.32f;          // צר מהרגיל, בשביל מעברים בין רהיטים. HouseGenerator.Radius מניח אותו
    [SerializeField] float cameraMaxPitch = 30f;
    [SerializeField] Vector3 moonAngles = new Vector3(32f, 58f, 0f); // נכנס מהחלונות המערביים
    [SerializeField] float shotDistance = 2.75f;        // המצלמה בסוף, מהספה
    [SerializeField] float couchSeconds = 4f;           // שניות מהספה עד כאב הראש, גם אם לא הכול נאמר
    [SerializeField] float quietEvery = 16f;            // שניות של שקט עד שורה ברקע
    [SerializeField] float sitDrop = 0f;                // מטרים. כמה להוריד את הדמות כשהיא יושבת על הספה
    [SerializeField] float sonDrop = 0f;                // ואת הבן על המיטה

    [Header("Text")]
    public FightLines lines = new FightLines();

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioClip memoryPickup;
    [SerializeField] AudioClip floorCreak;              // פעם אחת, בראש המדרגות
    [SerializeField] AudioClip clockTick;               // לולאה

    readonly Queue<FightLine> queue = new Queue<FightLine>();
    HouseData data;
    HouseShadow lurker;
    AudioSource voice, clock;
    Light[] lamps;
    Quaternion sunRotation;
    float reflections;
    bool sunMoved, started, ended, finalQueued, atSonDoor, sonDoorSaid, sonRoomSaid;
    int quiet;
    float speaking, silence;

    public HouseData House => data;                     // בדיקות
    public bool SonSaid => sonDoorSaid;
    public bool Ended => ended;
    public string LastLine { get; private set; } = "";
    public bool Speaking => speaking > 0f || queue.Count > 0;

    public override bool NoDeath => true;

    // ---------- שלב ----------

    public override LevelInfo BuildLevel(Transform parent)
    {
        for (int k = 0; k < 10 && data == null; k++)
        {
            int seed = Nm.Seed + k;
            data = HouseGenerator.Generate(seed, out int attempts);
            if (data == null) Debug.LogError($"{Night.name}: no valid house for seed {seed}, trying the next one");
            else Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, memories in {data.memories[0].room}, {data.memories[1].room}, {data.memories[2].room}");
        }
        if (data == null) return null;

        var root = new GameObject("House");
        root.transform.SetParent(parent, false);
        var level = root.AddComponent<LevelInfo>();
        level.crowded = true;
        var house = Instantiate(shell, root.transform);
        house.name = "Shell";

        level.spawnPoint = Point(root.transform, "Spawn", HouseLayout.Spawn, 0f);
        Furnish(root.transform);
        PlaceMemories(root.transform);
        PlaceSon(root.transform);
        PlaceCouch(root.transform);
        DoorCover(level);
        lamps = root.GetComponentsInChildren<Light>();
        // לשחקן האוטומטי. המדרגות הן הקישור
        level.grids = new List<WalkGrid>(data.grids);
        level.links = new List<(Vector3 a, Vector3 b)> { (HouseLayout.StairLow, HouseLayout.StairHigh) };
        return level;
    }

    static Transform Point(Transform root, string name, Vector3 pos, float yaw)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    void Furnish(Transform root)
    {
        var byName = new Dictionary<string, GameObject>();
        foreach (var p in pieces) if (p != null) byName[p.name] = p;
        var made = new List<Transform>();
        foreach (var p in data.pieces)
        {
            made.Add(null);
            if (!byName.TryGetValue(p.name, out var prefab)) { Debug.LogWarning("Night 6: missing piece " + p.name); continue; }
            var go = Instantiate(prefab, root);
            go.name = p.name;
            go.transform.localPosition = p.pos;
            go.transform.localRotation = Quaternion.Euler(0f, p.yaw, 0f);
            // חפץ שעומד על רהיט הוא ילד שלו: כשהמצלמה מסתירה את הרהיט, גם הוא נעלם
            if (p.parent >= 0 && made[p.parent] != null) go.transform.SetParent(made[p.parent], true);
            if (!p.solid) foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            made[made.Count - 1] = go.transform;
        }
    }

    void PlaceMemories(Transform root)
    {
        foreach (var m in data.memories)
            foreach (var prefab in memoryPrefabs)
            {
                if (prefab == null || !prefab.TryGetComponent(out Collectible c) || c.id != m.id) continue;
                var go = Instantiate(prefab, root);
                go.name = "Memory_" + m.id;
                go.transform.localPosition = m.pos;
                go.transform.localRotation = Quaternion.Euler(0f, m.yaw, 0f);
            }
    }

    void PlaceSon(Transform root)
    {
        if (sonPrefab == null) return;
        var at = Point(root, "Son", data.son + Vector3.down * sonDrop, data.sonYaw);
        CharacterFactory.Spawn(sonPrefab, at, sonHeight, sonController, out Animator anim);
        anim.speed = 0.7f;
        // בלי Renderer מתחתיו: המצלמה לא מעלימה אותו
        var legs = new GameObject("SonLegs") { layer = LayerMask.NameToLayer("LevelProps") };
        legs.transform.SetParent(root, false);
        legs.transform.localPosition = new Vector3(data.sonLegs.center.x, HouseLayout.Storey + 0.5f, data.sonLegs.center.y);
        legs.AddComponent<BoxCollider>().size = new Vector3(data.sonLegs.width, 1f, data.sonLegs.height);
    }

    // היעד: כל אזור הספה, עד השולחן. המרכז לפני הספה, בתוך החדר
    void PlaceCouch(Transform root)
    {
        var goal = Point(root, "Goal_Couch", data.couch + Quaternion.Euler(0f, data.couchYaw, 0f) * Vector3.forward * 0.45f, data.couchYaw);
        var box = goal.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.1f, 1.8f, 1.7f);
        box.center = new Vector3(0f, 0.9f, 0f);
        goal.gameObject.AddComponent<GoalTrigger>();
    }

    // הצל מציץ מעבר למשקופים: שני צדי הקיר בכל דלת
    static void DoorCover(LevelInfo level)
    {
        foreach (var room in HouseLayout.Rooms)
            foreach (var o in room.openings)
            {
                if (o.window) continue;
                Vector3 n = HouseLayout.Inward(o.side);     // כל הדלתות בקירות מזרח ומערב
                float x = o.side == WallSide.West ? room.Inner.xMin : room.Inner.xMax, y = room.floor * HouseLayout.Storey;
                level.AddCorner(new Vector3(x, y, o.Min), n, Vector3.forward);
                level.AddCorner(new Vector3(x, y, o.Max), n, Vector3.back);
            }
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        float h = Night.characterHeight;
        Nm.SetBody(h, bodyRadius, h * 0.9f);
        Nm.PlayerCamera.maxPitch = cameraMaxPitch;      // NightManager מחזיר אותו בלילה הבא
        sunRotation = Nm.Sun.transform.rotation;
        reflections = RenderSettings.reflectionIntensity;
        RenderSettings.reflectionIntensity = 0.12f;     // אחרת שמי היום משתקפים ברצפה ובזכוכית
        sunMoved = true;
        Nm.Sun.transform.rotation = Quaternion.Euler(moonAngles);
        voice = Source(false);
        clock = Source(true);
        if (clockTick != null) { clock.clip = clockTick; clock.volume = 0.3f; clock.Play(); }
        Lamps();
    }

    AudioSource Source(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        return s;
    }

    void OnDisable()
    {
        if (sunMoved) RenderSettings.reflectionIntensity = reflections;
        if (sunMoved && Nm != null && Nm.Sun != null) Nm.Sun.transform.rotation = sunRotation;
        sunMoved = false;
    }

    // ---------- מהלך ----------

    public override void OnStarted()
    {
        base.OnStarted();
        if (Nm.Shadow != null)
        {
            lurker = gameObject.AddComponent<HouseShadow>();
            lurker.Init(Nm.Shadow, Nm.Player, data.shadowSpots);
        }
        Say(lines.opening);
        started = true;
    }

    protected override void OnCollected(Collectible c)
    {
        base.OnCollected(c);
        if (memoryPickup != null) voice.PlayOneShot(memoryPickup);
        SayNow(lines.For(c.id));
        if (!CanComplete || finalQueued) return;
        Say(lines.last);
        finalQueued = true;
        if (HudUI.Instance != null) HudUI.Instance.Objective("Go to the couch", 8f);
    }

    // בשורת המטרה ולא בכתוביות: שם רצה המריבה. מה חסר רואים ברשימה
    public override void OnGoalBlocked()
    {
        if (HudUI.Instance != null) HudUI.Instance.Objective("Not yet. Find the three memories first", 4f);
    }

    void Update()
    {
        if (data == null || Time.deltaTime <= 0f) return;
        Lamps();
        if (!started || ended) return;

        var room = HouseLayout.RoomAt(Nm.Player.position);
        if (room != null && room.floor == 1 && Nm.Player.position.y > HouseLayout.Storey - 0.4f)
        {
            // ראש המדרגות, מול הדלת של הבן: אי אפשר להגיע לקומה השנייה בלי לעבור כאן
            if (!atSonDoor && floorCreak != null) voice.PlayOneShot(floorCreak);
            atSonDoor = true;
            bool near = room.id == RoomId.Son && (Nm.Player.position - data.son).magnitude < 2.4f;
            if (near && sonDoorSaid && !sonRoomSaid && !Speaking) { sonRoomSaid = true; Say(lines.sonRoom); }
        }
        if (atSonDoor && !sonDoorSaid) { sonDoorSaid = true; SayNext(lines.sonDoor); }

        Talk();
    }

    // ---------- השורות ----------

    void Say(FightLine[] part) { foreach (var l in part) queue.Enqueue(l); }

    // זיכרון חדש קוטע את מה שנשאר מהקודם: מה ששומעים תמיד שייך למה שמצאו. הרגע של הבן לא נקטע
    void SayNow(FightLine[] part)
    {
        bool son = System.Array.Exists(lines.sonDoor, l => l.Shown == LastLine);
        bool waiting = System.Array.Exists(lines.sonDoor, queue.Contains); // עוד לא נאמר: נשאר ראשון בתור
        queue.Clear();
        if (!son) speaking = Mathf.Min(speaking, 0.4f);
        if (waiting) Say(lines.sonDoor);
        Say(part);
    }

    // כמעט מיד, לפני כל מה שמחכה: הרגע מול הדלת של הבן לא הולך לאיבוד
    void SayNext(FightLine[] part)
    {
        var waiting = queue.ToArray();
        queue.Clear();
        speaking = Mathf.Min(speaking, 0.8f);
        Say(part);
        Say(waiting);
    }

    void Talk()
    {
        if (speaking > 0f)
        {
            speaking -= Time.deltaTime;
            return;
        }
        if (queue.Count > 0)
        {
            var l = queue.Dequeue();
            float seconds = l.clip != null ? Mathf.Max(l.seconds, l.clip.length) : l.seconds;
            LastLine = l.Shown;
            if (HudUI.Instance != null) HudUI.Instance.Subtitle(l.Shown, seconds);
            if (l.clip != null) voice.PlayOneShot(l.clip);
            speaking = seconds + 0.25f;
            silence = 0f;
            return;
        }
        if (finalQueued) return;
        silence += Time.deltaTime;
        if (silence < quietEvery || quiet >= lines.quiet.Length) return;
        queue.Enqueue(lines.quiet[quiet++]);
    }

    // ---------- אורות ----------

    // רק הקומה של השחקן דולקת. המסדרונות תמיד: רואים אותם דרך פתח המדרגות
    void Lamps()
    {
        if (lamps == null) return;
        float y = Nm.Player.position.y;
        foreach (var l in lamps)
        {
            bool upper = l.transform.position.y > HouseLayout.Storey;
            l.enabled = l.name.StartsWith("Always") || (upper ? y > 0.6f : y < HouseLayout.Storey - 0.6f);
        }
    }

    // ---------- הסוף ----------

    public override IEnumerator BeforeEnd()
    {
        ended = true;
        LastWords();
        if (lurker != null) lurker.StandBy(data.couchShadow);

        // מתיישב: הקפסולה כבויה (היא בתוך הספה), והגוף עובר לישיבה. NightManager מדליק אותה בלילה הבא
        var player = Nm.Player;
        if (player.TryGetComponent(out CharacterController cc)) cc.enabled = false;
        var anim = Nm.Controller.Animator;
        if (anim != null)
        {
            anim.SetFloat("Speed", 0f);
            anim.SetBool("Riding", true);               // מצב Riding = ‏SittingIdle
            anim.CrossFadeInFixedTime("Riding", 0.5f);
        }
        StartCoroutine(LastShot());
        Vector3 from = player.position, to = data.couch + Quaternion.Euler(0f, data.couchYaw, 0f) * Vector3.forward * 0.12f + Vector3.down * sitDrop;
        Quaternion turn = player.rotation, face = Quaternion.Euler(0f, data.couchYaw, 0f);
        float t = 0f;
        for (; t < 0.7f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
            player.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Slerp(turn, face, k));
            yield return null;
        }
        player.SetPositionAndRotation(to, face);
        // רק רגע אחד עם הצל לידו: בלי המתנה מתה ביעד
        for (; t < couchSeconds; t += Time.deltaTime) yield return null;
    }

    // מגיע לספה לפני שהמריבה נגמרה: נשארת שורה אחת. אם הגירושין עוד לא נאמרו הם השורה הזאת, אחרת האחרונה
    void LastWords()
    {
        if (lines.last.Length == 0) return;
        var l = queue.Contains(lines.last[0]) ? lines.last[0] : queue.Count > 0 ? lines.last[lines.last.Length - 1] : null;
        queue.Clear();
        speaking = 0f;
        if (l == null) return;
        voice.Stop();
        queue.Enqueue(l);
        Talk();
    }

    // המצלמה מתרחקת מולו: הוא על הספה, והצל עומד לידו. LoadNight מחזיר את המצלמה הרגילה
    IEnumerator LastShot()
    {
        Nm.PlayerCamera.enabled = false;
        var cam = Nm.PlayerCamera.transform;
        Vector3 n = Quaternion.Euler(0f, data.couchYaw, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, n);
        float s = Vector3.Dot(data.couchShadow - data.couch, side) >= 0f ? 1f : -1f;
        Vector3 from = cam.position, to = data.couch + n * shotDistance - side * s * 0.45f + Vector3.up * 1.35f;
        Quaternion a = cam.rotation, b = Quaternion.LookRotation(data.couch + side * s * 0.4f + Vector3.up * 0.95f - to);
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 1.6f);
            cam.SetPositionAndRotation(Vector3.Lerp(from, to, k) - n * Mathf.Min(t, 25f) * 0.012f, Quaternion.Slerp(a, b, k)); // ומתקרבת לאט
            yield return null;
        }
    }

    // יושב: רק הידיים עולות לראש
    public override IEnumerator EndPose()
    {
        var anim = Nm.Controller.Animator;
        if (anim != null && anim.TryGetComponent(out HeroIK ik)) ik.GrabHead(0.35f);
        yield break;
    }
}
