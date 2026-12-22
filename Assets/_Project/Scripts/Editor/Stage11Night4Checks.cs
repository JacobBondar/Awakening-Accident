using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// בדיקות של לילה 4. נקרא דרך AutopilotBridge. עורך בלבד. Seeds עובד בלי Play
public static class Stage11Night4Checks
{
    static void Log(string s) => Debug.Log("[N4] " + s);
    static NightManager Nm => NightManager.Instance;
    static WeddingMode Mode => (WeddingMode)Nm.Mode;
    static readonly FieldInfo Yaw = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);

    static void Seeds(string arg)
    {
        int n = int.Parse(arg), ok = 0, bad = 0, max = 0; float sum = 0f, tour = 0f;
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Mode_Wedding.prefab").GetComponent<WeddingMode>().Hall;
        for (int s = 0; s < n; s++)
        {
            var d = WeddingGenerator.Generate(s, p, out int a);
            if (d == null) continue;
            ok++; sum += a; max = Mathf.Max(max, a); tour += d.tour;
            var danger = WeddingGenerator.Danger(d); // בדיקה עצמאית: התחלה -> פריט -> חופה, בלי לעבור ליד מלצר
            if (d.items.Any(i => !WeddingGenerator.Around(d, i).Any(c => GridPath.Bfs(d.walk, d.start, c, danger) != null && GridPath.Bfs(d.walk, c, d.goal, danger) != null))) bad++;
        }
        Log($"valid {ok}/{n}, bad {bad}, attempts avg {sum / Mathf.Max(1, ok):0.0} max {max}, tour avg {tour / Mathf.Max(1, ok):0} m");
    }

    // GoTo ring|cake|suit|bar|goal|start <מטרים>: מציב את השחקן במרחק הזה, פונה אליו. רק לצילום
    static void GoTo(string arg)
    {
        var a = arg.Split(' '); var d = Mode.HallData; var g = Nm.Level.grids[0];
        int i = System.Array.IndexOf(WeddingData.ItemIds, a[0]); float want = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
        Vector2 at = i >= 0 ? d.items[i] : a[0] == "bar" ? d.bar - Vector2.right * d.barSide * 1.2f : a[0] == "goal" ? d.chuppah : d.World(d.start);
        Vector3 to = Nm.Level.transform.TransformPoint(new Vector3(at.x, 0f, at.y)); Vector3 best = g.World(d.start); float score = 99f;
        for (int x = 0; x < g.walk.GetLength(0); x++)
            for (int y = 0; y < g.walk.GetLength(1); y++)
            {
                if (!g.walk[x, y]) continue;
                Vector3 p = g.World(new Vector2Int(x, y)); float e = Mathf.Abs(Vector3.Distance(p, to) - want) + (a[0] == "bar" ? Mathf.Abs(p.z - to.z) * 0.4f : 0f);
                if (e < score && !Physics.Linecast(p + Vector3.up * 1.6f, to + Vector3.up * 1.6f, LayerMask.GetMask("LevelWalls", "LevelProps"))) { score = e; best = p; }
            }
        var cc = Nm.Player.GetComponent<CharacterController>(); Quaternion look = Quaternion.LookRotation(new Vector3(to.x - best.x, 0f, to.z - best.z));
        cc.enabled = false; Nm.Player.SetPositionAndRotation(best, look); cc.enabled = true;
        Yaw.SetValue(Nm.PlayerCamera, look.eulerAngles.y);
        Log($"at {best}, {Vector3.Distance(best, to):0.0} m from {a[0]}");
    }

    static void Status()
    {
        var anim = Nm.Controller.Animator;
        Log($"collected {Mode.Collected} ({string.Join(",", WeddingData.ItemIds.Where(Mode.Has))}) can complete {Mode.CanComplete}, body {anim.name}, toasted {Mode.Toasted} now {Mode.Toasting}, shadow {(Nm.Shadow != null ? Nm.Shadow.Now.ToString() : "-")}, " +
            $"lights {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length}, animators {Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Length}, fps {1f / Time.smoothDeltaTime:0}");
    }

    // כמה הרגליים של היושבים מעל הרצפה והאגן מעל המושב (ל-kit.seatDrop)
    static void Seated()
    {
        foreach (var s in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Seat").Take(60))
        {
            var a = s.GetComponentInChildren<Animator>(); if (a == null) continue;
            Log($"hips {a.GetBoneTransform(HumanBodyBones.Hips).position.y - s.position.y:0.00} foot {a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - s.position.y:0.00} hips forward {s.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.Hips).position).z:0.00}");
            return;
        }
    }

    static Transform Anchor(string n)
    {
        if (n == "player") return Nm.Player;
        if (n == "goal") return Object.FindFirstObjectByType<GoalTrigger>().transform;
        if (n == "waiter") return Object.FindFirstObjectByType<Hazard>().transform;
        if (n == "bar") return GameObject.Find("Wed_Bar(Clone)").transform;
        if (n == "table") return Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Wed_Table(Clone)").OrderByDescending(t => t.GetComponentsInChildren<Animator>().Length).First();
        if (n == "clap") return GameObject.Find("Clapper").transform;
        if (n == "shadow") return Nm.Shadow.transform;
        return Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(c => c.id == n).transform;
    }

    // Views <שם> <עוגן>:<מרחק>,<גובה>,<זווית סביבו>,<גובה המבט>[,<שדה ראייה>] ...  זווית 0 = מלפניו. dance = אמצע הרחבה
    static void Views(string arg)
    {
        var p = arg.Split(' '); int n = p.Length - 1, cols = Mathf.Min(3, n), rows = (n + cols - 1) / cols; const int W = 640, H = 360;
        var main = Nm.PlayerCamera.GetComponent<Camera>(); Vector3 pos = main.transform.position; Quaternion rot = main.transform.rotation; float fov = main.fieldOfView;
        var tex = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++)
        {
            var q = p[i + 1].Split(':'); var v = q[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Vector3 at; Quaternion face = Quaternion.identity;
            if (q[0] == "dance") at = Nm.Level.transform.TransformPoint(new Vector3(Mode.HallData.dance.center.x, 0f, Mode.HallData.dance.center.y));
            else { var t = Anchor(q[0]); at = t.position; face = Quaternion.Euler(0f, t.eulerAngles.y, 0f); }
            main.transform.position = at + face * Quaternion.Euler(0f, v[2], 0f) * Vector3.forward * v[0] + Vector3.up * v[1];
            main.transform.LookAt(at + Vector3.up * v[3]); main.fieldOfView = v.Length > 4 ? v[4] : 60f;
            Stage11Checks.Render(main, tex, W, H, (i % cols) * W, (rows - 1 - i / cols) * H);
        }
        main.transform.SetPositionAndRotation(pos, rot); main.fieldOfView = fov;
        tex.Apply(); System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        Status();
    }

    // Moments <קידומת> <שניות>: מצלם את המסך (עם הממשק) ברגעים של המשחק. להפעיל אחרי Run
    static void Moments(string arg)
    {
        var p = arg.Split(' '); float end = Time.time + float.Parse(p[1]), last = Time.time, goalAt = -1f; int got = 0, walk = 0;
        var done = new System.Collections.Generic.HashSet<string>(); var cam = Nm.PlayerCamera.GetComponent<Camera>();
        var go = new GameObject("N4Moments"); Object.DontDestroyOnLoad(go);
        void Shot(string n) { if (!done.Add(n)) return; last = Time.time; ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}_{n}.png"); Log($"moment {n} t={Time.time:0.0} at {Nm.Player.position}"); }
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null || Time.time > end || !(Nm.Mode is WeddingMode)) { if (goalAt > 0f) Log($"next night {Time.time - goalAt:0.0}s after the goal"); Object.Destroy(go); return; }
            if (Nm.Level == null) return;
            if (Nm.Busy)
            {
                if (Mode.CanComplete && Mode.Collected == 3 && goalAt < 0f && Vector3.Distance(Nm.Player.position, Anchor("goal").position) < 3f) goalAt = Time.time;
                if (goalAt > 0f && Time.time - goalAt > 0.35f) Shot("pain");
                return;
            }
            if (Mode.Collected != got) { got = Mode.Collected; last = Time.time; Log($"collected {got} at {Time.time:0.0}, body {Nm.Controller.Animator.name}"); }
            if (Time.time - last < 0.7f) return;
            if (got > 0) Shot("got" + got);
            var bv = cam.WorldToViewportPoint(Anchor("bar").position + Vector3.up * 1.5f); if (Mode.Toasting && bv.z > 0f && bv.x > 0.2f && bv.x < 0.8f) Shot("toast");
            var s = Nm.Shadow; Vector3 v = cam.WorldToViewportPoint(s.transform.position + Vector3.up * 1.5f);
            if (s.Now == ShadowFigure.State.Watching && v.z > 0f && v.x > 0.1f && v.x < 0.9f) Shot("peek");
            if (Vector3.Distance(Nm.Player.position, Anchor("goal").position) < 5.5f) Shot("goal");
            if (Time.time - last > 3f && walk < 6) Shot("walk" + walk++);
        };
    }

    // CamWatch <שניות>: קפיצות של המרחק בין המצלמה לשחקן, וכמה זמן היא קרובה מאוד
    static void CamWatch(string sec)
    {
        float end = Time.time + float.Parse(sec), last = -1f, worst = 0f, min = 99f; int n = 0, close = 0, jumps = 0; var go = new GameObject("N4Cam");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null || !(Nm.Mode is WeddingMode) || Time.time > end) { Log($"camera: {n} frames, distance min {min:0.00}, biggest change in a frame {worst:0.00}, over 0.3 m {jumps}, closer than 1.2 m {close * 100 / Mathf.Max(1, n)}%"); Object.Destroy(go); return; }
            if (Nm.Busy) { last = -1f; return; }
            float d = Vector3.Distance(Nm.PlayerCamera.transform.position, Nm.Controller.CameraTarget.position); n++; min = Mathf.Min(min, d); if (d < 1.2f) close++;
            if (last > 0f) { float c = Mathf.Abs(d - last); worst = Mathf.Max(worst, c); if (c > 0.3f) { jumps++; Log($"camera jump {last:0.00} > {d:0.00} at {Nm.Player.position} yaw {Nm.PlayerCamera.transform.eulerAngles.y:0}, dt {Time.deltaTime * 1000f:0} ms"); } }
            last = d;
        };
    }

    // WalkTo goal|ring|cake|suit|waiter <שניות>: הולך לשם במקשים אמיתיים
    static void WalkTo(string arg)
    {
        var p = arg.Split(' '); var t = Anchor(p[0]); var f = BindingFlags.Static | BindingFlags.NonPublic;
        typeof(Stage11AutoPlayer).GetField("lure", f).SetValue(null, (System.Func<Vector3>)(() => new Vector3(t.position.x, 0f, t.position.z)));
        typeof(Stage11AutoPlayer).GetMethod("Play", f).Invoke(null, new object[] { p[1] });
    }

    // DrinkClip: גובה שתי הידיים והמרחק מהראש לאורך הקליפ Drinking (על Hero_Suit), מחוץ ל-Play
    static void DrinkClip()
    {
        var clip = Stage11AnimBuilder.Clip("Drinking");
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Hero/Hero_Suit.prefab"));
        var a = go.GetComponentInChildren<Animator>(); string line = "";
        for (float t = 0f; t < clip.length; t += clip.length / 24f)
        {
            clip.SampleAnimation(a.gameObject, t);
            Vector3 h = a.GetBoneTransform(HumanBodyBones.Head).position, l = a.GetBoneTransform(HumanBodyBones.LeftHand).position, r = a.GetBoneTransform(HumanBodyBones.RightHand).position;
            line += $" {t:0.0}:L{l.y - h.y:0.00}/{Vector3.Distance(l, h):0.00} R{r.y - h.y:0.00}/{Vector3.Distance(r, h):0.00}";
        }
        Object.DestroyImmediate(go);
        Log($"drinking {clip.length:0.0}s, hand height from the head / distance:{line}");
    }
}
