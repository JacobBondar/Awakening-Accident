using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// בדיקות ליל 7, דרך AutopilotBridge ("call Stage11Drive.X arg"). עורך בלבד.
public static class Stage11Drive
{
    static void Log(string s) => Debug.Log("[DRIVE] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static NightManager Nm => NightManager.Instance;
    static DriveMode Mode => Nm != null ? Nm.Mode as DriveMode : null;

    static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));

    // לאן להגה לפנות עכשיו, לפי מסלול הפתרון. בעיניים עצומות: ידיים קפואות
    static float Steer(TrafficRun run, LaneMotion m, float z, float lids)
    {
        int row = run.Row(z);
        if (row >= run.data.rows.Count || lids > 0.5f) return 0f;
        float dx = m.LaneX(run.data.safeLane[row]) - m.X;
        return Mathf.Abs(dx) < 0.25f ? 0f : Mathf.Sign(dx);
    }

    // Seeds <n>: מחוץ ל-Play. כל seed: תנועה תקינה, ונסיעה מדומה (היגוי, סחיפה, עצימות) עד הרמזור בלי פגיעה
    static void Seeds(string arg)
    {
        int n = int.Parse(arg), ok = 0, max = 0, crashed = 0, idle = 0; float attempts = 0f, rows = 0f;
        var mode = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Mode_Drive.prefab").GetComponent<DriveMode>();
        for (int s = 0; s < n; s++)
        {
            var d = LaneGenerator.Generate(s, mode.Lanes, out int a);
            if (d == null) continue;
            ok++; attempts += a; max = Mathf.Max(max, a); rows += d.rows.Count;
            if (!Simulate(mode, d, true)) crashed++;
            if (!Simulate(mode, d, false)) idle++;
        }
        Log($"valid {ok}/{n}, attempts avg {attempts / Mathf.Max(1, ok):0.0} max {max}, rows avg {rows / Mathf.Max(1, ok):0.0}, crashes when steering {crashed}, crashes when idle {idle}/{ok}");
    }

    static bool Simulate(DriveMode mode, LaneData d, bool steer)
    {
        var run = new TrafficRun(d, mode.Lanes, mode.DriveSpeed);
        var src = mode.Mover.motion;
        var m = new LaneMotion { lanes = src.lanes, laneWidth = src.laneWidth, steerSpeed = src.steerSpeed, jumpHeight = 0f };
        m.Reset(m.lanes / 2);
        const float dt = 1f / 60f;
        for (float z = 0f; z < run.RoadLength; z += mode.DriveSpeed * dt)
        {
            float lids = run.Lids(z);
            m.StepFree(dt, steer ? Steer(run, m, z, lids) : 0f, Mathf.Lerp(0.6f, 1.2f, lids) * DriveMode.DriftSide(z));
            if (run.Hits(m.X, z, z + mode.DriveSpeed * dt, mode.HalfSize.x, mode.HalfSize.y, m, new Vector3(1.9f, 1.6f, 4.5f), out _, out _)) return false;
        }
        return true;
    }

    // Play <שניות אמיתיות> [drive|idle|crash (לא נוגע עד ההתנגשות הראשונה)] [none|left|right] [watch = בלי לדלג]: מדלג על הסצנות, נוהג במקשים אמיתיים, והפרמטר האחרון = מה לוחצים בזמן הרמזור
    static void Play(string arg)
    {
        var p = arg.Split(' ');
        float end = Time.realtimeSinceStartup + F(p[0]), started = 0f, next = 0f;
        bool watch = p.Contains("watch"), drive = p.Length < 2 || p[1] == "drive", first = p.Length > 1 && p[1] == "crash", wasBusy = true, hit = false;
        Key[] last = p.Length < 3 || p[2] == "none" ? new Key[0] : new[] { p[2] == "left" ? Key.A : Key.D };
        int deaths = 0; string part = "";
        var go = new GameObject("Stage11Drive"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (pausing) return;
            var mode = Mode;
            if (Time.realtimeSinceStartup > end) { Keys(); Log("TIMEOUT"); Object.Destroy(go); return; }
            if (mode == null)
            {
                if (part != "Finale") return;
                Keys(); Log($"DONE deaths {deaths}, screen covered {Nm != null && Nm.Transition.Covered}, the ending has started"); Object.Destroy(go);
                return;
            }
            if (mode.Now != part) { part = mode.Now; Log($"t={Time.time:0.0} {part} z {mode.Mover.Z:0} x {mode.Mover.motion.X:0.0}"); }
            if (part.StartsWith("vignette") && watch) return;
            if (part.StartsWith("vignette")) { bool down = Time.time > next; if (down) next = Time.time + 1f; if (down) Keys(Key.Space); else Keys(); return; }
            if (part == "Finale")
            {
                Keys(last);
                if (!hit && Nm.Transition.Covered) { hit = true; Log($"HIT t={Time.time:0.0} z {mode.Mover.Z:0.0} x {mode.Mover.motion.X:0.00} speed {mode.Mover.Speed:0.0}"); }
                return;
            }
            if (Nm.Busy)
            {
                if (!wasBusy) { deaths++; Log($"CRASH after {Time.time - started:0.0}s at {mode.Mover.Z:0} m, row {mode.CrashRow}, x {mode.Mover.motion.X:0.0}"); }
                wasBusy = true; Keys(); return;
            }
            if (wasBusy) { wasBusy = false; started = Time.time; }
            float s = drive || first && deaths > 0 ? Steer(mode.Run, mode.Mover.motion, mode.Mover.Z, mode.Lids) : 0f;
            if (s == 0f) Keys(); else Keys(s < 0f ? Key.A : Key.D);
        };
    }

    static bool pausing;

    // Pauses: Pause אמיתי (Esc) פעם אחת בכל חלק. בודק שהכול קפוא, חוזר, ובודק שממשיכים מאותו מקום.
    // בסצנה חוזרים עם Enter על הכפתור: אסור שזה גם ידלג
    static void Pauses()
    {
        var done = new System.Collections.Generic.HashSet<string>();
        string now = null, before = null, held = null; float at = 0f; int step = 0;
        var go = new GameObject("Stage11Pauses"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            var mode = Mode;
            if (mode == null) return;
            var cam = Nm.PlayerCamera.transform;
            string State() => $"{mode.Now} z {mode.Mover.Z:0.000} cam {cam.position:0.000} {cam.eulerAngles:0.00} t {Time.time:0.000}";
            if (now == null)
            {
                string k = mode.Now.StartsWith("vignette") ? mode.Now : mode.Now == "Finale" ? (mode.Mover.Speed < 1f ? "face" : "asleep") : Nm.Busy && mode.CrashRow >= 0 ? "crash" : mode.Lids > 0.95f ? "blackout" : mode.Mover.Z > 60f ? "drive" : null;
                if (k == null || done.Contains(k)) return;
                if (at == 0f || held != k) { at = Time.time; held = k; }
                if (Time.time - at < (k == "blackout" ? 0f : k == "crash" ? 0.3f : 1.2f)) return;
                done.Add(now = k); pausing = true; step = 0; at = Time.realtimeSinceStartup;
                Keys(Key.Escape);
                return;
            }
            float t = Time.realtimeSinceStartup - at;
            if (step == 0 && t > 0.2f) { Keys(); before = State(); held = PauseMenu.IsPaused ? "paused" : "NOT PAUSED"; step = 1; }
            else if (step == 1 && t > 1.2f) { held += State() == before ? ", frozen" : ", MOVED " + before + " -> " + State(); Keys(now.StartsWith("vignette") ? Key.Enter : Key.Escape); step = 2; }
            else if (step == 2 && t > 1.3f) { Keys(); step = 3; }
            else if (step == 3 && t > 1.7f)
            {
                Log($"PAUSE in {now}: {held}, resumed {!PauseMenu.IsPaused && Time.timeScale == 1f} | {before} | {State()}");
                now = held = null; at = 0f; pausing = false;
            }
        };
    }

    // Film <שם> <כל כמה שניות> <שניות משחק>: סדרת צילומי מסך של כל הלילה, עד הסוף
    static void Film(string arg)
    {
        var p = arg.Split(' '); float every = F(p[1]), end = Time.time + F(p[2]), next = Time.time; int n = 0;
        var go = new GameObject("Stage11Film"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Time.time > end) { Object.Destroy(go); return; }
            if (Time.time < next) return;
            next = Time.time + every;
            Log($"film {n:000} t={Time.time:0.0} {(Mode != null ? $"{Mode.Now} z {Mode.Mover.Z:0} lids {Mode.Lids:0.0} busy {Nm.Busy}" : "-")}");
            ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}_{n++:000}.png");
        };
    }

    // Frames <שניות אמיתיות>: זמן פריים ממוצע, 95% והגרוע ביותר
    static void Frames(string arg)
    {
        float end = Time.realtimeSinceStartup + F(arg); var all = new System.Collections.Generic.List<float>();
        var go = new GameObject("Stage11Frames"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            all.Add(Time.unscaledDeltaTime * 1000f);
            if (Time.realtimeSinceStartup < end) return;
            all.Sort();
            Log($"frames {all.Count}: avg {all.Average():0.0} ms, 95% {all[(int)(all.Count * 0.95f)]:0.0}, max {all[all.Count - 1]:0.0}, {(Mode != null ? Mode.Now : "-")}");
            Object.Destroy(go);
        };
    }

    static void Now()
    {
        var m = Mode;
        if (m == null) { Log("no drive"); return; }
        Log($"{m.Now} z {m.Mover.Z:0.0}/{m.Road.FinishZ:0} speed {m.Mover.Speed:0.0} x {m.Mover.motion.X:0.00} lids {m.Lids:0.00} busy {Nm.Busy}");
    }

    // Skip <z>: מקפיץ לאורך הכביש. רק לצילומים, לא להוכחה שהלילה עובד
    static void Skip(string arg)
    {
        var mover = Mode.Mover; var cc = Nm.Player.GetComponent<CharacterController>();
        typeof(LaneMover).GetProperty("Z").SetValue(mover, F(arg));
        cc.enabled = false; cc.transform.position = mover.Origin + new Vector3(mover.motion.X, 0f, F(arg)); cc.enabled = true;
    }

    static void Seed(string arg) => NightManager.TestSeed = int.Parse(arg);
}
