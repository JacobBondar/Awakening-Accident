using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// השחקן האוטומטי ובדיקות הזרעים של Phase C. נקרא דרך AutopilotBridge. עורך בלבד.
// משחק עם אירועי מקלדת אמיתיים ובלי Teleport. את העכבר מחליף סיבוב ה-yaw של המצלמה.
public static class Stage11AutoPlayer
{
    static void Log(string s) => Debug.Log("[AUTO] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static readonly FieldInfo Yaw = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);

    // Run "<לילה 0-6> <seed, -1 = של הלילה> <שניות אמיתיות>": טוען את הלילה ומשחק עד שהוא מסתיים
    static void Run(string arg)
    {
        var p = arg.Split(' ');
        NightManager.TestSeed = int.Parse(p[1]) < 0 ? (int?)null : int.Parse(p[1]);
        typeof(Stage11Checks).GetMethod("LoadNight", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { p[0] });
        Play(p[2]);
    }

    // Play "<שניות אמיתיות>": משחק את הלילה הנוכחי מהמקום שבו השחקן עומד
    static void Play(string seconds)
    {
        Stop();
        var bait = lure; lure = null;
        float end = Time.realtimeSinceStartup + F(seconds);
        var go = new GameObject("Stage11AutoPlayer");
        Object.DontDestroyOnLoad(go);
        var held = new List<Key>();
        int night = NightManager.Instance.CurrentNight, seed = 0, deaths = 0, waits = 0;
        float t0 = -1f, minDanger = 99f, progress = 0f, dist = 0f, repath = 0f;
        bool wasBusy = true; Vector3 last = Vector3.zero, mark = Vector3.zero; List<Vector3> path = null;

        void Keys(params Key[] keys)
        {
            if (keys.SequenceEqual(held)) return;
            held = keys.ToList();
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        }
        void Finish(string how)
        {
            Keys();
            Object.Destroy(go);
            Log($"night {night + 1} seed {seed} {how} t={(t0 < 0 ? 0 : Time.time - t0):0.0}s walked={dist:0}m deaths={deaths} waits={waits} closest danger={minDanger:0.0}m");
        }

        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            var nm = NightManager.Instance;
            if (nm == null) { Finish("scene left"); return; }
            if (Time.realtimeSinceStartup > end) { Finish("TIMEOUT at " + nm.Player.position); return; }
            if (t0 >= 0f && nm.CurrentNight != night) { Finish("DONE"); return; }
            night = nm.CurrentNight;
            if (nm.Busy || nm.Level == null || !nm.IsInputOn || Time.timeScale == 0f)
            {
                Stage11Lanes.Release();
                if (!wasBusy && nm.Busy && Vector3.Distance(nm.Player.position, Goal(nm)) > 4f) { deaths++; if (bait != null) { Finish("DIED as asked at " + nm.Player.position); return; } Log($"died at {nm.Player.position}, {Time.time - t0:0.0}s"); }
                wasBusy = true; Keys(); path = null; return;
            }
            Vector3 me = nm.Player.position;
            if (wasBusy) { wasBusy = false; last = mark = me; progress = Time.time; if (t0 < 0f) { t0 = Time.time; seed = nm.Seed; } }
            Vector3 step = me - last; step.y = 0f; dist += step.magnitude; last = me;

            if (nm.Mode is ILaneRun run) { Stage11Lanes.Step(run); return; } // לילה של נתיבים: מקשים משלו

            var dangers = Dangers();
            foreach (var d in dangers) minDanger = Mathf.Min(minDanger, Flat(d.DangerPoint - me).magnitude);

            if (path == null || Time.time > repath)
            {
                repath = Time.time + 0.25f;
                path = bait != null ? Path(nm.Level, me, new List<Vector3> { bait() }, new List<IDanger>()) : Time.time - t0 > 30f && Around(nm, me) is { } safe ? safe : Path(nm.Level, me, Targets(nm), dangers.Where(d => Noticed(d, me)).ToList());
            }
            if (path == null) { waits++; repath = Time.time + 0.3f; Keys(); if (Time.time - progress > 20f) { Finish("FAIL no way at " + me); } return; }
            while (path.Count > 1 && Flat(path[0] - me).magnitude < 0.45f) path.RemoveAt(0);

            if (Flat(me - mark).magnitude > 1f) { mark = me; progress = Time.time; }
            if (Time.time - progress > 10f) { Finish("FAIL stuck at " + me); return; }
            Vector3 dir = Flat(path[0] - me);
            float want = Quaternion.LookRotation(dir).eulerAngles.y, now = (float)Yaw.GetValue(nm.PlayerCamera);
            Yaw.SetValue(nm.PlayerCamera, Mathf.MoveTowardsAngle(now, want, 200f * Time.deltaTime));
            bool turn = Mathf.Abs(Mathf.DeltaAngle(now, want)) > 60f;
            if (turn) Keys(); else Keys(Key.W, Key.LeftShift);
        };
    }

    // Batch "<לילה> <seed ראשון> <כמה> <שניות לכל אחד>": כמה seeds ברצף, כולל הפתיחה. כל אחד עד היעד
    static void Batch(string arg)
    {
        var p = arg.Split(' '); int seed = int.Parse(p[1]), left = int.Parse(p[2]); float each = F(p[3]), until = 0f; bool ran = false;
        var go = new GameObject("Stage11Batch"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (NightManager.Instance == null) { Object.Destroy(go); return; }
            bool playing = GameObject.Find("Stage11AutoPlayer") != null;
            if (playing || Time.realtimeSinceStartup < until) return;
            if (ran && left == 0) { NightManager.TestSeed = null; Log("batch finished"); Object.Destroy(go); return; }
            if (NightManager.Instance.Busy && ran && Time.realtimeSinceStartup < until + 3f) return;
            ran = true; left--; until = Time.realtimeSinceStartup + 2f;
            Run($"{p[0]} {seed++} {p[3]}");
        };
    }

    // Meet "<שניות> <Spider|Hole>": הולך בכוונה אל הסכנה (מקשים אמיתיים), כדי לבדוק מוות. Spider = כל IDanger
    static System.Func<Vector3> lure;
    static void Meet(string arg)
    {
        var p = arg.Split(' ');
        if (p[1] == "Hole") { var h = Object.FindObjectsByType<KillZone>(FindObjectsSortMode.None).Where(k => k.name == "Hole").OrderBy(k => Vector3.Distance(k.transform.position, NightManager.Instance.Player.position)).First(); lure = () => Flat(h.transform.position); }
        else lure = () => { var me = NightManager.Instance.Player.position; return Flat(Dangers().OrderBy(d => Vector3.Distance(d.DangerPoint, me)).First().DangerPoint); };
        Play(p[0]);
        var f = lure; Log("walks into the " + p[1]);
    }

    static void Stop()
    {
        foreach (var s in Object.FindObjectsByType<Stage11Sampler>(FindObjectsSortMode.None)) if (s.name == "Stage11AutoPlayer") Object.Destroy(s.gameObject);
        if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    }

    // כמו שחקן אמיתי: יודע רק על סכנות קרובות שהוא יכול לראות
    static bool Noticed(IDanger d, Vector3 me)
    {
        float r = Vector3.Distance(d.DangerPoint, me);
        if (d is JamBike) return r < 9f; // החצים על הכביש מהבהבים 25 מ' לפניו, גם כשהוא עצמו מוסתר
        int mask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << NightManager.Instance.Player.gameObject.layer));
        return r < 3f || r < 7f && !Physics.Linecast(me + Vector3.up * 0.7f, d.DangerPoint + Vector3.up * 0.7f, mask, QueryTriggerInteraction.Ignore);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    static Vector3 Goal(NightManager nm) { if (nm.Mode is HouseMode h) return h.House.couchStand; var g = Object.FindFirstObjectByType<GoalTrigger>(); return g != null ? g.transform.position : nm.Level.route.Count > 0 ? nm.Level.route[^1] : nm.Player.position; }
    internal static List<IDanger> Dangers() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IDanger>().ToList();

    // בבית הזיכרון על רהיט, והמשבצת הקרובה אליו יכולה להיות כיס סגור מאחוריו: הולכים לנקודה שהמחולל הוכיח
    static Vector3 Stand(NightManager nm, Vector3 item) => nm.Mode is HouseMode h ? h.House.memories.OrderBy(m => Vector3.Distance(m.pos, item)).First().stand : item;

    // ליל 3: אם הוא מתרוצץ מול סיור יותר מ-30 שניות, עובר לדרך שהמחולל הוכיח: לא חוצה אף קו סיור
    static List<Vector3> Around(NightManager nm, Vector3 me)
    {
        if (nm.Mode is not EnlistMode m) return null; var data = (OpenData)typeof(OpenMode).GetProperty("Data", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(m);
        var g = nm.Level.grids[0];
        var cells = GridPath.Bfs(data.walk, g.Nearest(me), data.goal, new HashSet<Vector2Int>(data.patrols.SelectMany(p => p)));
        if (cells == null || cells.Count == 0) return null;
        var path = cells.Skip(1).Select(g.World).ToList(); path.Add(Goal(nm));
        return path;
    }

    static Vector3 aim; // הפריט שכבר הולכים אליו: בלי זה הוא מתחלף הלוך ושוב כשסכנה זזה
    static List<Vector3> Targets(NightManager nm)
    {
        var items = Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None).Select(c => Stand(nm, c.transform.position)).ToList();
        if (items.Count == 0) return new List<Vector3> { Goal(nm) };
        if (!items.Contains(aim)) aim = items.OrderBy(p => Vector3.Distance(p, nm.Player.position)).First();
        return new List<Vector3> { aim };
    }

    // Dijkstra על כל הרשתות (שמונה כיוונים, בלי לחתוך פינות), עם מחיר על קרבה לסכנה
    static List<Vector3> Path(LevelInfo level, Vector3 me, List<Vector3> targets, List<IDanger> dangers)
    {
        var grids = level.grids;
        if (grids.Count == 0) return null;
        int GridOf(Vector3 p) => Enumerable.Range(0, grids.Count).OrderBy(i => Mathf.Abs(grids[i].origin.y - p.y)).First();
        (int g, Vector2Int c) Node(Vector3 p) { int g = GridOf(p); return (g, grids[g].Nearest(p)); }
        var start = Node(me);
        if (NightManager.Instance.Mode is HouseMode)
        {
            // החליק לפינה שהרשת (עם שוליים) חושבת לסגורה: יוצאים אל המשבצת הקרובה שמגיעים אליה מההתחלה
            var g = grids[start.g]; Vector3 root = start.g == GridOf(level.spawnPoint.position) ? level.spawnPoint.position : level.links[0].b;
            var reach = new HashSet<Vector2Int>(GridPath.Reachable(g.walk, g.Nearest(root)));
            if (!reach.Contains(start.c)) { start.c = reach.OrderBy(c => Flat(g.World(c) - me).magnitude).First(); if (Flat(g.World(start.c) - me).magnitude > 0.12f) return new List<Vector3> { g.World(start.c) }; }
        }
        var ends = targets.ToDictionary(t => Node(t), t => t);
        float Cost((int g, Vector2Int c) n)
        {
            Vector3 w = grids[n.g].World(n.c); float cost = 0f;
            foreach (var d in dangers)
            {
                Vector3 to = w - d.DangerPoint; if (Mathf.Abs(to.y) > 2f) continue;
                float gap = Flat(to).magnitude - d.DangerRadius;
                if (gap < 1.2f) cost += 200f; else if (gap < 5f) cost += (5f - gap) * 4f;
            }
            return cost;
        }
        var best = new Dictionary<(int, Vector2Int), float> { [start] = 0f };
        var from = new Dictionary<(int, Vector2Int), (int, Vector2Int)>();
        var open = new Heap(); open.Push(start, 0f); var done = new HashSet<(int, Vector2Int)>();
        while (open.Count > 0)
        {
            var n = open.Pop();
            if (!done.Add(n)) continue;
            if (ends.TryGetValue(n, out var target))
            {
                var path = new List<Vector3> { target };
                while (from.TryGetValue(n, out var prev)) { n = prev; path.Insert(0, grids[n.g].World(n.c)); }
                if (path.Count > 1) path.RemoveAt(0); // המשבצת שעומדים בה
                return path;
            }
            void Go((int g, Vector2Int c) m, float len)
            {
                float d = best[n] + len + Cost(m);
                if (done.Contains(m) || (best.TryGetValue(m, out float old) && old <= d)) return;
                best[m] = d; from[m] = n; open.Push(m, d);
            }
            var walk = grids[n.g].walk; float cell = grids[n.g].cell;
            bool Ok(Vector2Int c) => GridPath.Inside(walk, c) && walk[c.x, c.y];
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    var c = n.c + new Vector2Int(x, y);
                    if ((x == 0 && y == 0) || !Ok(c)) continue;
                    if (x != 0 && y != 0 && (!Ok(n.c + new Vector2Int(x, 0)) || !Ok(n.c + new Vector2Int(0, y)))) continue;
                    Go((n.g, c), cell * (x != 0 && y != 0 ? 1.41f : 1f));
                }
            foreach (var (a, b) in level.links)
            {
                var na = Node(a); var nb = Node(b);
                if (na.Equals(n)) Go(nb, Vector3.Distance(a, b));
                if (nb.Equals(n)) Go(na, Vector3.Distance(a, b));
            }
        }
        return null;
    }

    // ערימה: הרשת של לילה 5 גדולה (כ-9,000 תאים), וחיפוש המינימום ברשימה איטי מדי
    class Heap
    {
        readonly List<((int g, Vector2Int c) n, float d)> a = new();
        public int Count => a.Count;
        public void Push((int g, Vector2Int c) n, float d)
        {
            a.Add((n, d));
            for (int i = a.Count - 1; i > 0 && a[i].d < a[(i - 1) / 2].d; i = (i - 1) / 2) (a[i], a[(i - 1) / 2]) = (a[(i - 1) / 2], a[i]);
        }
        public (int g, Vector2Int c) Pop()
        {
            var top = a[0].n; a[0] = a[^1]; a.RemoveAt(a.Count - 1);
            for (int i = 0; ;)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < a.Count && a[l].d < a[m].d) m = l;
                if (r < a.Count && a[r].d < a[m].d) m = r;
                if (m == i) return top;
                (a[i], a[m]) = (a[m], a[i]); i = m;
            }
        }
    }

    // ---------- מחוץ ל-Play ----------

    // Seeds "<n>": כמה seeds תקינים, בפרמטרים לדוגמה של לילות 1, 3, 4 ובכל OpenMode שיש לו prefab. בודק מחדש מבחוץ
    static void Seeds(string arg)
    {
        int n = int.Parse(arg);
        Stat("N3 sample", n, new OpenParams { width = 10, length = 36, obstacleRate = 0.15f, pois = 0, holes = 2, patrols = 4, wallRows = 4, minPath = 38 }, OpenRule.AllDangersBlocked);
        Stat("N4 sample", n, new OpenParams { width = 14, length = 10, obstacleRate = 0.15f, pois = 3, minPoiDistance = 4, holes = 0, patrols = 2, minPath = 10 }, OpenRule.AllDangersBlocked);
        Stat("N1 sample", n, new OpenParams(), OpenRule.AnyOneSpotBlocked);
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:NightProfile"))
        {
            var night = UnityEditor.AssetDatabase.LoadAssetAtPath<NightProfile>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            if (night.modePrefab is OpenMode m && night.tileKit != null) Stat(night.name, n, m.Params, m.Rule);
        }
    }

    static void Stat(string name, int n, OpenParams p, OpenRule rule)
    {
        int ok = 0, bad = 0, maxA = 0, minL = 999, maxL = 0; float sumA = 0f, sumL = 0f; var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int s = 0; s < n; s++)
        {
            var d = OpenGenerator.Generate(s, p, rule, out int a);
            if (d == null) continue;
            ok++; sumA += a; maxA = Mathf.Max(maxA, a);
            var route = GridPath.Bfs(d.walk, d.start, d.goal); // בדיקה עצמאית
            if (route == null || d.holes.Any(h => d.walk[h.x, h.y] || route.Contains(h)) || d.pois.Any(q => GridPath.Bfs(d.walk, d.start, q) == null) || d.holes.Count != p.holes || d.pois.Count != p.pois) { bad++; continue; }
            sumL += route.Count - 1; minL = Mathf.Min(minL, route.Count - 1); maxL = Mathf.Max(maxL, route.Count - 1);
        }
        Log($"{name}: valid {ok}/{n}, bad {bad}, attempts avg {sumA / Mathf.Max(1, ok):0.0} max {maxA}, path {minL}-{maxL} avg {sumL / Mathf.Max(1, ok):0.0}, {sw.ElapsedMilliseconds / (float)n:0.0} ms each");
    }

    // Hud: ממלא את כל שורות הממשק, לצילום
    static void Hud()
    {
        HudUI.Instance.Objective("Find your parents"); HudUI.Instance.Subtitle("Still missing: the ring, the cake");
        HudUI.Instance.Items(new[] { ("The suit", true), ("The ring", false), ("The cake", false) });
    }

    // Brightness: הבהירות הממוצעת של מה שהמצלמה רואה (0-1), וכמה מהתמונה כמעט שחור
    static void Brightness()
    {
        var cam = NightManager.Instance.PlayerCamera.GetComponent<Camera>();
        var tex = new Texture2D(160, 90, TextureFormat.RGB24, false);
        Stage11Checks.Render(cam, tex, 160, 90, 0, 0); tex.Apply();
        var px = tex.GetPixels(); Object.Destroy(tex);
        Log($"brightness {px.Average(c => c.grayscale):0.00}, below 0.04: {px.Count(c => c.grayscale < 0.04f) * 100 / px.Length}%");
    }
}
