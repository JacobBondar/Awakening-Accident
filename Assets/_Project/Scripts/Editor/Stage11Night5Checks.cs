using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// בדיקות של לילה 5. נקרא דרך AutopilotBridge. עורך בלבד. Seeds ו-Surface עובדים בלי Play
public static class Stage11Night5Checks
{
    static void Log(string s) => Debug.Log("[N5] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static NightManager Nm => NightManager.Instance;
    static JamMode Mode => (JamMode)Nm.Mode;
    static readonly FieldInfo Yaw = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);

    static void Seeds(string arg)
    {
        int n = int.Parse(arg), ok = 0, bad = 0, max = 0; float sum = 0f, exposure = 0f, refuge = 0f, route = 0f;
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Mode_Jam.prefab").GetComponent<JamMode>().Street;
        for (int s = 0; s < n; s++)
        {
            var d = JamGenerator.Generate(s, p, out int a);
            if (d == null) continue;
            ok++; sum += a; max = Mathf.Max(max, a); exposure += d.exposure; refuge = Mathf.Max(refuge, d.worstRefuge); route += d.route.Count * d.cell;
            // בדיקה עצמאית
            if (GridPath.Bfs(d.walk, d.start, d.sushiCell) == null || GridPath.Bfs(d.walk, d.sushiCell, d.goal) == null || d.route.Any(c => !d.walk[c.x, c.y] || d.manholes.Any(h => (h - d.World(c)).magnitude < 0.8f))) bad++;
        }
        Log($"valid {ok}/{n}, bad {bad}, attempts avg {sum / Mathf.Max(1, ok):0.0} max {max}, route avg {route / Mathf.Max(1, ok):0} m, between motorbikes avg {exposure / Mathf.Max(1, ok):0.0} m, worst refuge spacing {refuge:0.0} m");
    }

    // Surface: ההפרש בין מה שרואים לבין ה-Collider, לאורך אמצע כל מכונית, במכסה המנוע ובגג (ס"מ)
    static void Surface()
    {
        foreach (var type in JamGenerator.Types)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Jam/Jam_Car_{type.name}.prefab"), new Vector3(0f, -400f, 0f), Quaternion.identity);
            var solid = go.GetComponents<Collider>();
            var seen = go.GetComponentsInChildren<MeshFilter>().Where(m => !m.name.EndsWith("light")).Select(m => m.gameObject.AddComponent<MeshCollider>()).ToArray();
            Physics.SyncTransforms();
            float Top(Collider[] set, float z) { float y = -1f; var ray = new Ray(new Vector3(0.05f, -390f, z), Vector3.down); foreach (var c in set) if (c.Raycast(ray, out var h, 20f)) y = Mathf.Max(y, h.point.y + 400f); return y; }
            string line = ""; float worst = 0f;
            for (int i = 0; i <= 12; i++)
            {
                float z = Mathf.Lerp(-0.46f, 0.46f, i / 12f) * type.length, a = Top(solid, z), b = Top(seen, z);
                worst = Mathf.Max(worst, Mathf.Abs(a - b)); line += $" {b * 100:0}/{(a - b) * 100:+0;-0;0}";
            }
            Log($"{type.name}: visible height / collider error in cm, back to front:{line}  worst {worst * 100:0}");
            Object.DestroyImmediate(go);
        }
    }

    static void Place(Vector3 at, Vector3 look)
    {
        var cc = Nm.Player.GetComponent<CharacterController>(); look -= at; look.y = 0f; var rot = Quaternion.LookRotation(look);
        cc.enabled = false; Nm.Player.SetPositionAndRotation(at, rot); cc.enabled = true; Nm.Controller.ResetMotion();
        Yaw.SetValue(Nm.PlayerCamera, rot.eulerAngles.y);
        Log($"at {at}");
    }

    // GoTo sushi|police|hole|bike|hood|roof: מציב את השחקן לצילום או לבדיקת עמידה
    static void GoTo(string what)
    {
        var d = Mode.StreetData; var p = Mode.Street; var root = Nm.Level.transform;
        Vector3 W(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));
        if (what == "sushi") Place(W(d.sushiSide * 7.6f, 0.15f, d.sushi.y - 4f), W(d.sushi.x, 0f, d.sushi.y));
        else if (what == "police") Place(W(0f, 0f, p.length - 6f), W(0f, 0f, p.length + 8f));
        else if (what == "hole") Place(W(d.manholes[0].x, 0f, d.manholes[0].y - 3f), W(d.manholes[0].x, 0f, d.manholes[0].y));
        else if (what == "bike") { float x = JamGenerator.GapX(p, d.bikeGaps[0]); Place(W(x, 0f, p.length * 0.6f), W(x, 0f, p.length)); }
        else if (what == "gate") Place(W(JamGenerator.GapX(p, d.freeGap), 0f, p.length - 2.5f), W(0f, 0f, p.length + 4f));
        else if (what == "behind") // 1.6 מ' מאחורי המכונית הנמוכה הראשונה בנתיב, פונה אליה
        {
            var c = d.cars.Where(o => o.lane >= 2 && JamGenerator.Types[o.type].name.Contains("sedan") || o.lane >= 2 && JamGenerator.Types[o.type].name == "taxi").OrderBy(o => o.z)
                .First(o => !d.cars.Any(q => q.lane == o.lane && q.z < o.z && o.z - o.length / 2f - (q.z + q.length / 2f) < 1.55f));
            float x = JamGenerator.LaneX(p, c.lane), z = c.z - c.length / 2f;
            Place(W(x, 0.05f, z - 0.9f), W(x, 0f, z)); Log($"behind a {JamGenerator.Types[c.type].name}, its roof is at z {c.z:0.0}");
        }
        else if (what == "tight") // מעל הרווח הצר בין שתי מכוניות נמוכות
        {
            var c = d.cars.First(o => !JamGenerator.Types[o.type].tall && d.cars.Any(q => q.lane == o.lane && !JamGenerator.Types[q.type].tall && q.z > o.z && q.z - q.length / 2f - o.z - o.length / 2f < 0.7f));
            Place(W(JamGenerator.LaneX(p, c.lane), 1.4f, c.z + c.length / 2f + 0.25f), W(JamGenerator.LaneX(p, c.lane), 0f, c.z + 20f));
        }
        else
        {
            var c = d.cars.First(o => JamGenerator.Types[o.type].name == "sedan" && o.lane >= 2 && o.z > 15f);
            float x = JamGenerator.LaneX(p, c.lane), z = c.z + c.length * (what == "roof" ? -0.05f : 0.35f);
            Place(W(x, 1.9f, z), W(x, 0f, z + 10f));
        }
    }

    // Stand: כמה הרגליים מעל מה שרואים מתחתיו (אחרי GoTo hood / roof)
    static void Stand()
    {
        var a = Nm.Controller.Animator; float foot = Mathf.Min(a.GetBoneTransform(HumanBodyBones.LeftToes).position.y, a.GetBoneTransform(HumanBodyBones.RightToes).position.y);
        Log($"player {Nm.Player.position}, grounded {Nm.Player.GetComponent<CharacterController>().isGrounded}, lowest toe bone {foot - Nm.Player.position.y:0.000} above the root");
    }

    static void Status()
    {
        var s = Mode.Follower;
        Log($"sushi {Mode.Has("sushi")}, bikes {string.Join(", ", Mode.Bikes.Select(b => $"{b.Now} runs {b.Runs} at {b.transform.position}"))}, shadow visible {s.Visible} stands {s.Stands} {Vector3.Distance(s.transform.position, Nm.Player.position):0.0} m, " +
            $"renderers {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}, fps {1f / Time.smoothDeltaTime:0}");
    }

    // Watch "<שניות>": המרחק הקטן ביותר של הצל מהשחקן, וכמה זמן האזהרה לפני שאופנוע עבר לידו
    static void Watch(string arg)
    {
        float end = Time.time + F(arg), near = 99f, visible = 0f, total = 0f; var warn = new System.Collections.Generic.Dictionary<JamBike, float>();
        var go = new GameObject("N5Watch");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null || !(Nm.Mode is JamMode m) || Time.time > end) { Log($"shadow nearest {near:0.0} m, visible {visible / Mathf.Max(0.01f, total) * 100f:0}% of the time"); Object.Destroy(go); return; }
            total += Time.deltaTime;
            if (m.Follower.Visible && !Nm.Busy) { visible += Time.deltaTime; near = Mathf.Min(near, Vector3.Distance(m.Follower.transform.position, Nm.Player.position)); }
            foreach (var b in m.Bikes)
            {
                if (b.Now == JamBike.State.Warning && !warn.ContainsKey(b)) warn[b] = Time.time;
                if (b.Now == JamBike.State.Riding && warn.TryGetValue(b, out float t) && Vector3.Distance(b.transform.position, Nm.Player.position) < 3f) { Log($"motorbike passed at {Vector3.Distance(b.transform.position, Nm.Player.position):0.0} m, {Time.time - t:0.0} s after the warning"); warn.Remove(b); }
                if (b.Now == JamBike.State.Waiting) warn.Remove(b);
            }
        };
    }

    static Transform Anchor(string n)
    {
        if (n == "player") return Nm.Player;
        if (n == "police") return Object.FindObjectsByType<PoliceCar>(FindObjectsSortMode.None).OrderBy(c => Mathf.Abs(c.transform.position.x)).First().transform;
        if (n == "goal") return Object.FindFirstObjectByType<GoalTrigger>().transform;
        if (n == "sushi") return Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None).First().transform.parent;
        if (n == "hole") return Object.FindObjectsByType<KillZone>(FindObjectsSortMode.None).Where(k => k.name == "Hole").OrderBy(k => k.transform.position.z).First().transform.parent;
        if (n == "bike") return Mode.Bikes.OrderByDescending(b => b.Now == JamBike.State.Riding).First().transform;
        if (n == "shadow") return Mode.Follower.transform;
        return GameObject.Find("SpawnPoint").transform;
    }

    // Views <שם> <עוגן>:<מרחק>,<גובה>,<זווית סביבו, 0 = מלפניו>,<גובה המבט>[,<שדה ראייה>] ...
    static void Views(string arg)
    {
        var p = arg.Split(' '); int n = p.Length - 1, cols = Mathf.Min(3, n), rows = (n + cols - 1) / cols; const int W = 640, H = 360;
        var main = Nm.PlayerCamera.GetComponent<Camera>(); Vector3 pos = main.transform.position; Quaternion rot = main.transform.rotation; float fov = main.fieldOfView;
        var tex = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++)
        {
            var q = p[i + 1].Split(':'); var v = q[1].Split(',').Select(F).ToArray(); var t = Anchor(q[0]);
            main.transform.position = t.position + Quaternion.Euler(0f, t.eulerAngles.y + v[2], 0f) * Vector3.forward * v[0] + Vector3.up * v[1];
            main.transform.LookAt(t.position + Vector3.up * v[3]); main.fieldOfView = v.Length > 4 ? v[4] : 60f;
            Stage11Checks.Render(main, tex, W, H, (i % cols) * W, (rows - 1 - i / cols) * H);
        }
        main.transform.SetPositionAndRotation(pos, rot); main.fieldOfView = fov;
        tex.Apply(); System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        Status();
    }

    // WalkTo goal|hole|sushi|bike <שניות>: הולך לשם במקשים אמיתיים, בלי להיזהר
    static void WalkTo(string arg)
    {
        var p = arg.Split(' '); var t = Anchor(p[0]); var f = BindingFlags.Static | BindingFlags.NonPublic;
        typeof(Stage11AutoPlayer).GetField("lure", f).SetValue(null, (System.Func<Vector3>)(() => new Vector3(t.position.x, 0f, t.position.z)));
        typeof(Stage11AutoPlayer).GetMethod("Play", f).Invoke(null, new object[] { p[1] });
    }

    // Moments <קידומת> <שניות>: מצלם את המסך ברגעים של המשחק, ומודד זמן לפריים. להפעיל אחרי Run
    static void Moments(string arg)
    {
        var p = arg.Split(' '); float end = Time.time + F(p[1]), last = Time.time, goalAt = -1f, worst = 0f, sum = 0f; int frames = 0, walk = 0; bool had = false;
        var done = new System.Collections.Generic.HashSet<string>(); var cam = Nm.PlayerCamera.GetComponent<Camera>();
        var go = new GameObject("N5Moments"); Object.DontDestroyOnLoad(go);
        void Shot(string n) { if (!done.Add(n)) return; last = Time.time; ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}_{n}.png"); Log($"moment {n} t={Time.time:0.0} at {Nm.Player.position}"); }
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null || Time.time > end || !(Nm.Mode is JamMode))
            {
                Log($"frame time avg {sum / Mathf.Max(1, frames) * 1000f:0.0} ms, worst {worst * 1000f:0} ms over {frames} frames" + (goalAt > 0f ? $"; next night {Time.time - goalAt:0.0}s after the goal" : ""));
                Object.Destroy(go); return;
            }
            if (Nm.Level == null) return;
            if (Nm.Busy)
            {
                if (goalAt < 0f && Mode.CanComplete && Vector3.Distance(Nm.Player.position, Anchor("goal").position) < 4f) goalAt = Time.time;
                if (goalAt > 0f) { float t = Time.time - goalAt; if (t > 1.2f) Shot("end1"); if (t > 2.4f) Shot("end2"); if (t > 3.3f) Shot("end3"); }
                return;
            }
            if (goalAt > 0f) return;
            frames++; sum += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (Mode.Has("sushi") && !had) { had = true; last = Time.time; }
            if (Time.time - last < 0.6f) return;
            if (had) Shot("sushi");
            foreach (var b in Mode.Bikes)
            {
                Vector3 v = cam.WorldToViewportPoint(b.transform.position + Vector3.up); float d = Vector3.Distance(b.transform.position, Nm.Player.position);
                if (b.Now == JamBike.State.Riding && v.z > 0f && v.x > 0.15f && v.x < 0.85f && !Physics.Linecast(cam.transform.position, b.transform.position + Vector3.up, LayerMask.GetMask("LevelProps", "LevelWalls"))) { if (d < 9f) Shot("bikeNear"); else if (d < 24f) Shot("bikeFar"); }
            }
            if (Time.time - last > 3f && walk < 8) Shot("walk" + walk++);
        };
    }

    // LookBack: מסובב את המצלמה לאחור, כמו עכבר
    static void LookBack() => Yaw.SetValue(Nm.PlayerCamera, (float)Yaw.GetValue(Nm.PlayerCamera) + 180f);

    // PauseEnd: מחכה לנסיעה בסוף, לוחץ Esc באמצע, מודד ששום דבר לא זז 2 שניות, ולוחץ שוב. להפעיל אחרי Run
    static void PauseEnd()
    {
        float at = -1f, pausedAt = -1f; Vector3 car = Vector3.zero; bool resumed = false; float key = 0f;
        var go = new GameObject("N5Pause"); Object.DontDestroyOnLoad(go);
        void Esc() { UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape)); key = Time.realtimeSinceStartup + 0.1f; }
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null || !(Nm.Mode is JamMode) || resumed && key == 0f) { Object.Destroy(go); return; }
            if (key > 0f && Time.realtimeSinceStartup > key) { key = 0f; UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState()); }
            if (at < 0f) { if (Nm.Busy && Mode.CanComplete && Vector3.Distance(Nm.Player.position, Anchor("goal").position) < 4f) at = Time.time; return; }
            var now = Anchor("police").position;
            if (pausedAt < 0f) { if (Time.time - at > 2.6f) { Esc(); pausedAt = Time.realtimeSinceStartup; } return; }
            if (Time.realtimeSinceStartup - pausedAt < 0.4f) { car = now; return; }
            if (!resumed && Time.realtimeSinceStartup - pausedAt > 2.4f) { Log($"paused in the drive-off: timeScale {Time.timeScale}, the police car moved {Vector3.Distance(car, now):0.000} m in 2 s"); resumed = true; Esc(); }
        };
    }
}
