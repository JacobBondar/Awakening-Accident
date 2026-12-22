using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// בדיקות לילות של נתיבים (2 ו-7), דרך AutopilotBridge ("call Stage11Lanes.X arg"). עורך בלבד.
public static class Stage11Lanes
{
    static void Log(string s) => Debug.Log("[LANES] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static NightManager Nm => NightManager.Instance;
    static RunnerMode Runner => Nm != null ? Nm.Mode as RunnerMode : null;

    // SeedStats <n>: מחוץ ל-Play. כל seed: מסלול תקין, ורכיבה מדומה לפי safeLane בלי אף פגיעה
    static void SeedStats(string arg)
    {
        int n = int.Parse(arg);
        var mode = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Mode_Runner.prefab").GetComponent<RunnerMode>();
        var p = mode.Lanes;
        int ok = 0, max = 0, illegal = 0;
        float attempts = 0f, rows = 0f, moves = 0f;
        for (int s = 0; s < n; s++)
        {
            var d = LaneGenerator.Generate(s, p, out int a);
            if (d == null) continue;
            ok++; attempts += a; max = Mathf.Max(max, a); rows += d.rows.Count;
            int lane = p.lanes / 2;
            for (int i = 0; i < d.rows.Count; i++)
            {
                if (!LaneGenerator.CanMove(d, p, i, lane, d.safeLane[i])) illegal++;
                moves += Mathf.Abs(d.safeLane[i] - lane);
                lane = d.safeLane[i];
            }
        }
        Log($"valid {ok}/{n}, illegal steps {illegal}, attempts avg {attempts / Mathf.Max(1, ok):0.0} max {max}, rows avg {rows / Mathf.Max(1, ok):0.0}, lane changes avg {moves / Mathf.Max(1, ok):0.0}");
    }

    // ---------- שחקן אוטומטי, מקשים אמיתיים ----------

    static readonly List<Key> held = new List<Key>();
    static int wait;            // פריימים עד שמותר ללחוץ שוב: wasPressedThisFrame צריך שחרור באמצע

    static void Keys(params Key[] keys)
    {
        if (keys.SequenceEqual(held)) return;
        held.Clear(); held.AddRange(keys);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
    }

    public static void Release() => Keys();

    // Moments <שם>: צילום אחד של כל רגע: שיא קפיצה, אמצע מעבר נתיב, ידיים על הראש במחסן
    static void Moments(string name)
    {
        bool jump = false, turn = false; float shut = 0f;
        var go = new GameObject("Stage11LaneMoments");
        void Shot(string s) => ScreenCapture.CaptureScreenshot($"Logs/autopilot/{name}_{s}.png");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null) { Object.Destroy(go); return; }
            var r = Runner;
            if (r == null || r.Track == null) return;
            var m = r.Mover.motion;
            if (!jump && m.Y > m.jumpHeight * 0.93f) { jump = true; Shot("jump"); }
            else if (!turn && r.Mover.Z > 60f && !m.Airborne && Mathf.Abs(m.VelX) > 9f) { turn = true; Shot("turn"); }
            if (!r.Track.Shed.Closed || r.Mover.Speed > 0.2f) return;
            shut += Time.deltaTime;
            if (shut > 0.55f) { Shot("head"); Object.Destroy(go); }
        };
    }

    // Shots "<שם> <z> <z> ...": צילום Game view כשהוא עובר כל מרחק
    static void Shots(string arg)
    {
        var p = arg.Split(' '); int i = 1;
        var go = new GameObject("Stage11LaneShots");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (i >= p.Length || Nm == null) { Object.Destroy(go); return; }
            if (!(Nm.Mode is ILaneRun run)) return;
            if (run.Mover.Z < F(p[i])) return;
            ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}{i}.png");
            Now();
            i++;
        };
    }

    // פריים אחד. נקרא גם מ-Stage11AutoPlayer.Play ומ-Stage11Flow.AutoWalk כש-Mode הוא ILaneRun
    public static void Step(ILaneRun run)
    {
        var d = run.Data; var mover = run.Mover; var m = mover.motion;
        int row = 0;
        while (row < d.rows.Count && run.RowZ(row) < mover.Z - 1f) row++;
        if (row >= d.rows.Count) { Keys(); return; }
        int want = d.safeLane[row];

        if (mover.steering == LaneMover.Steering.Free)
        {
            float dx = m.LaneX(want) - m.X;
            if (Mathf.Abs(dx) < 0.25f) Keys(); else Keys(dx < 0f ? Key.A : Key.D);
            return;
        }
        if (wait > 0) { wait--; Keys(); return; }
        if (m.Lane != want) { Keys(want < m.Lane ? Key.A : Key.D); wait = 2; return; }
        float ahead = run.RowZ(row) - mover.Z;
        if (d.rows[row][want] == LaneCell.Low && !m.Airborne && ahead > 0f && ahead < mover.Speed * m.airTime * 0.5f + 0.1f) { Keys(Key.Space); wait = 2; return; }
        Keys();
    }

    // Play <שניות אמיתיות>: רוכב עד סוף הלילה
    static void Play(string arg) => Watch(arg, true);
    // Idle <שניות אמיתיות>: בלי לגעת במקשים. חייב להיתפס
    static void Idle(string arg) => Watch(arg, false);

    static void Watch(string arg, bool drive)
    {
        float end = Time.realtimeSinceStartup + F(arg), t0 = 0f, minGap = 99f, maxStep = 0f, lastX = 0f, laneStart = 0f, laneMax = 0f, laneMin = 9f;
        int night = Nm.CurrentNight, deaths = 0, frames = 0; bool wasBusy = true;
        var go = new GameObject("Stage11Lanes"); Object.DontDestroyOnLoad(go);
        LaneMover bound = null; bool changing = false;
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm == null || Time.realtimeSinceStartup > end || Nm.CurrentNight != night)
            {
                Keys();
                Log($"night {night + 1} {(Nm != null && Nm.CurrentNight != night ? "DONE" : "TIMEOUT")} deaths {deaths} smallest gap {minGap:0.0} lane change {laneMin:0.00}-{laneMax:0.00}s max sideways {maxStep:0.000} m/frame, {frames} frames");
                Object.Destroy(go);
                return;
            }
            if (!(Nm.Mode is ILaneRun run) || run.Data == null) return;
            var r = Runner; var mv = run.Mover;
            if (bound != mv) { bound = mv; mv.Steered += _ => { laneStart = Time.time; changing = true; }; }
            if (Nm.Busy || !Nm.IsInputOn)
            {
                if (!wasBusy)
                {
                    bool goal = mv.Z >= run.Data.length - 3f;
                    if (!goal) deaths++;
                    Log($"{(goal ? "GOAL" : "DEATH")} after {Time.time - t0:0.0}s at {mv.Z:0} of {run.Data.length:0} m, hits {(r != null ? r.Hits : 0)}, shadow peeks {(Nm.Shadow ? Nm.Shadow.Peeks : 0)}");
                }
                wasBusy = true; Keys(); return;
            }
            if (wasBusy) { wasBusy = false; t0 = Time.time; lastX = mv.motion.X; }
            if (Time.deltaTime <= 0f) return;
            frames++;
            maxStep = Mathf.Max(maxStep, Mathf.Abs(mv.motion.X - lastX)); lastX = mv.motion.X;
            if (changing && Mathf.Abs(mv.motion.X - mv.motion.LaneX(mv.motion.Lane)) < 0.01f) { changing = false; float s = Time.time - laneStart; laneMin = Mathf.Min(laneMin, s); laneMax = Mathf.Max(laneMax, s); }
            if (r != null) minGap = Mathf.Min(minGap, r.Chase.Value);
            if (drive) Step(run);
        };
    }

    // מצב עכשיו
    static void Now()
    {
        var r = Runner;
        if (r == null) { Log("no runner"); return; }
        Log($"z {r.Mover.Z:0.0} speed {r.Mover.Speed:0.0} lane {r.Mover.motion.Lane} x {r.Mover.motion.X:0.00} gap {r.Chase.Value:0.0} shown {r.Pack.Shown:0.0} hits {r.Hits} busy {Nm.Busy}");
    }

    // Trip <n>: n פגיעות מיד, כדי לראות את הרודפים מתקרבים בצילום
    static void Trip(string arg)
    {
        for (int i = int.Parse(arg); i > 0; i--) Runner.Chase.Hit();
        Now();
    }

    // Skip <z>: מקדם אותו לאורך המסלול (רק לצילומים, לא להוכחה שהלילה עובד)
    static void Skip(string arg)
    {
        var cc = Nm.Player.GetComponent<CharacterController>();
        typeof(LaneMover).GetProperty("Z").SetValue(Runner.Mover, F(arg));
        cc.enabled = false; cc.transform.position = Runner.Mover.Origin + Vector3.forward * F(arg); cc.enabled = true;
    }
}
