using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// בדיקות ליל 6, דרך AutopilotBridge ("call Stage11Night6Checks.X arg"). עורך בלבד.
public static class Stage11Night6Checks
{
    static void Log(string s) => Debug.Log("[N6] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static HouseMode Mode => NightManager.Instance != null ? NightManager.Instance.Mode as HouseMode : null;

    // Seeds <n>: מחוץ ל-Play. כמה בתים תקינים, כמה ניסיונות, אורך המסלול הקצר לפי סדר הזיכרונות
    static void Seeds(string arg)
    {
        int n = int.Parse(arg), ok = 0, max = 0, noPath = 0;
        float sum = 0f, min = float.MaxValue, longest = 0f;
        var rooms = new Dictionary<RoomId, int>();
        for (int s = 0; s < n; s++)
        {
            var d = HouseGenerator.Generate(s, out int a);
            if (d == null) { Log($"seed {s} FAILED"); continue; }
            ok++; sum += a; max = Mathf.Max(max, a);
            float len = 0f; Vector3 at = HouseLayout.Spawn;
            foreach (var to in d.memories.Select(m => m.stand).Append(d.couchStand))
            {
                var p = HouseGenerator.Path(d, at, to);
                if (p == null) { noPath++; break; }
                for (int i = 1; i < p.Count; i++) len += Vector3.Distance(p[i - 1], p[i]);
                at = to;
            }
            min = Mathf.Min(min, len); longest = Mathf.Max(longest, len);
            foreach (var m in d.memories) { rooms.TryGetValue(m.room, out int c); rooms[m.room] = c + 1; }
        }
        Log($"seeds {ok}/{n}, no path {noPath}, attempts avg {sum / Mathf.Max(1, ok):0.0} max {max}, route {min:0}-{longest:0} m, rooms " + string.Join(" ", rooms.Select(r => $"{r.Key} {r.Value}")));
    }

    static void Info()
    {
        var d = Mode.House;
        Log($"seed {d.seed} pieces {d.pieces.Count} couch {d.couch} yaw {d.couchYaw} son {d.son} | " + string.Join(", ", d.memories.Select(m => $"{m.id} {m.room} {m.pos}")));
    }

    // Kill חייב להחזיר false
    static void Death() => Log($"kill hit {NightManager.Instance.Kill(DeathCause.Hit)} caught {NightManager.Instance.Kill(DeathCause.Caught)}");

    // ---------- הולך עם מקשים, בלי Teleport ----------

    class Walker
    {
        public System.Func<Vector3?> next;      // היעד הבא. null = סיימנו
        public System.Action<string> done;
        List<Vector3> path;
        int k;
        float still, best, start;
        Key[] held = new Key[0];
        static readonly FieldInfo Yaw = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);

        // מדידות
        float lastCam = float.NaN, maxCamStep, minCam = 99f;
        int airborne, inWall, frames, stairFrames, back;
        float stairStep, stairJerk, lastDy, lastY = float.NaN, lastPull, maxPull, bodyJerk, lastBody; int jumps; string where = "";

        public void Begin() { start = Time.time; }

        void Keys(params Key[] keys)
        {
            if (keys.SequenceEqual(held)) return;
            held = keys;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        }

        public string Report => $"t={Time.time - start:0.0} frames {frames} camera step max {maxCamStep:0.000} m, camera in wall {inWall}, closest camera {minCam:0.00} m, airborne frames {airborne}; camera pulled in > 0.4 m in one frame: {jumps}{where}; ON STAIRS {stairFrames} frames: camera dy max {stairStep:0.000}, change of dy max {stairJerk:0.000}, camera distance step {maxPull:0.000}, body change of dy {bodyJerk:0.000}, body went back {back}";

        public bool Step()
        {
            var nm = NightManager.Instance;
            if (nm == null || Mode == null) { Keys(); done("mode ended " + Report); return false; }
            if (nm.Busy || !nm.IsInputOn || Time.deltaTime <= 0f)
            {
                Keys();
                if (nm.Busy && path != null) { done("night ended " + Report); return false; }
                return true;
            }
            Measure(nm);
            Vector3 me = nm.Player.position;
            if (path == null || k >= path.Count)
            {
                var to = next();
                if (to == null) { Keys(); done("arrived " + Report); return false; }
                path = HouseGenerator.Path(Mode.House, me, to.Value);
                if (path == null) { Keys(); done($"NO PATH from {me} to {to.Value}"); return false; }
                path.Add(to.Value);
                k = 0; still = 0f; best = float.MaxValue;
            }
            Vector3 d = path[k] - me; d.y = 0f;
            if (d.magnitude < (k < path.Count - 1 ? 0.45f : 0.3f)) { k++; best = float.MaxValue; still = 0f; return true; }
            if (d.magnitude < best - 0.03f) { best = d.magnitude; still = 0f; } else still += Time.deltaTime;
            if (still > 4f) { Keys(); done($"STUCK at {me} going to {path[k]} ({k}/{path.Count}) " + Report); return false; }

            float want = Quaternion.LookRotation(d).eulerAngles.y, now = (float)Yaw.GetValue(nm.PlayerCamera);
            now = Mathf.MoveTowardsAngle(now, want, 300f * Time.deltaTime);
            Yaw.SetValue(nm.PlayerCamera, now);
            float off = Mathf.Abs(Mathf.DeltaAngle(now, want));
            if (off > 28f) Keys(); else if (off > 12f) Keys(Key.W); else Keys(Key.W, Key.LeftShift);
            return true;
        }

        public void Measure(NightManager nm)
        {
            frames++;
            Vector3 cam = nm.PlayerCamera.transform.position;
            if (!float.IsNaN(lastCam)) maxCamStep = Mathf.Max(maxCamStep, Mathf.Abs(cam.y - lastCam));
            float y = nm.Player.position.y, pull = Vector3.Distance(cam, nm.Controller.CameraTarget.position), dy = cam.y - lastCam, body = y - lastY;
            if (lastPull - pull > 0.4f) { jumps++; if (jumps < 6) where += $" [{nm.Player.position.x:0.0},{y:0.0},{nm.Player.position.z:0.0} yaw {nm.PlayerCamera.transform.eulerAngles.y:0} {lastPull:0.0}>{pull:0.0}]"; }
            if (y > 0.25f && y < HouseLayout.Storey - 0.25f)
            {
                if (stairFrames > 0 && lastY > 0.25f && lastY < HouseLayout.Storey - 0.25f)
                {
                    stairStep = Mathf.Max(stairStep, Mathf.Abs(dy)); maxPull = Mathf.Max(maxPull, Mathf.Abs(pull - lastPull));
                    // לפי זמן: פריים ארוך הוא לא קפיצה. מטרים לפריים של 1/60
                    float k = 1f / 60f / Time.deltaTime; stairJerk = Mathf.Max(stairJerk, Mathf.Abs(dy * k - lastDy)); bodyJerk = Mathf.Max(bodyJerk, Mathf.Abs(body * k - lastBody));
                    if (lastBody * body < 0f && Mathf.Abs(body) > 0.001f) back++;
                    lastDy = dy * k; lastBody = body * k;
                }
                else { lastDy = dy / 60f / Time.deltaTime; lastBody = body / 60f / Time.deltaTime; }
                stairFrames++;
            }
            lastY = y; lastPull = pull;
            lastCam = cam.y;
            minCam = Mathf.Min(minCam, Vector3.Distance(cam, nm.Controller.CameraTarget.position));
            if (nm.Controller.Airborne) airborne++;
            if (Physics.CheckSphere(cam, 0.06f, 1 << LayerMask.NameToLayer("LevelWalls"), QueryTriggerInteraction.Ignore)) inWall++;
        }
    }

    static void Run(Walker w)
    {
        var go = new GameObject("Stage11Night6Walk");
        w.Begin();
        go.AddComponent<Stage11Sampler>().Sample = () => { if (!w.Step()) Object.Destroy(go); };
    }

    // Measure <שניות משחק>: אותן מדידות מצלמה בזמן ש-Stage11AutoPlayer.Play / Run משחק
    static void Measure(string seconds)
    {
        float end = Time.time + F(seconds);
        var w = new Walker();
        w.Begin();
        var go = new GameObject("Stage11Night6Measure");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            var nm = NightManager.Instance;
            if (nm == null || Mode == null || Time.time > end) { Log("MEASURE " + w.Report); Object.Destroy(go); return; }
            if (!nm.Busy && nm.IsInputOn && Time.deltaTime > 0f) w.Measure(nm);
        };
    }

    // Stairs <n>: ‏n פעמים למעלה ולמטה
    static void Stairs(string arg)
    {
        int trips = int.Parse(arg) * 2, i = 0;
        var w = new Walker { next = () => i >= trips ? (Vector3?)null : ++i % 2 == 1 ? HouseLayout.StairTop : HouseLayout.StairBottom };
        w.done = s => Log($"STAIRS {i}/{trips} {s}");
        Run(w);
    }

    // Tour: עובר בכל החדרים (מרכז כל חדר), לבדיקת המצלמה
    static void Tour()
    {
        int i = 0;
        var order = new[] { RoomId.Living, RoomId.Dining, RoomId.Kitchen, RoomId.Study, RoomId.Bedroom, RoomId.Bathroom, RoomId.Storage, RoomId.Son };
        var w = new Walker { next = () => i >= order.Length ? (Vector3?)null : Free(HouseLayout.Get(order[i++])) };
        w.done = s => Log($"TOUR {i}/{order.Length} {s}");
        Run(w);
    }

    // הנקודה הפנויה הכי קרובה למרכז החדר שיש אליה דרך
    static Vector3 Free(HouseRoom r)
    {
        var g = Mode.House.grids[r.floor];
        var reach = GridPath.Reachable(g.walk, g.Cell(r.floor == 0 ? HouseLayout.Spawn : HouseLayout.StairHigh));
        return reach.Select(c => g.World(c)).Where(p => HouseLayout.RoomAt(p) == r).OrderBy(p => Vector3.Distance(p, r.Center)).First();
    }

    // Look "x y z yaw": מציב את השחקן לצילום
    static void Look(string arg)
    {
        var p = arg.Split(' ').Select(F).ToArray();
        Stage11Flow.Place(new Vector3(p[0], p[1], p[2]), Quaternion.Euler(0f, p[3], 0f) * Vector3.forward);
    }

    static void Shadow()
    {
        var nm = NightManager.Instance;
        var h = Mode.GetComponent<HouseShadow>();
        nm.Shadow.TryGetComponent(out ShadowSkin skin);
        Log($"shadow {nm.Shadow.Now} holding {(h ? h.Holding : false)} alpha {skin.Alpha:0.00} at {nm.Shadow.transform.position}, player {nm.Player.position}, peeks {nm.Shadow.Peeks}");
    }

    // Views <שם> <x,y,z,yaw,pitch[,fov]> ...: תמונות מתוך הבית, בלי ממשק. שלוש בשורה
    static void Views(string arg)
    {
        var p = arg.Split(' '); int n = p.Length - 1, cols = Mathf.Min(3, n), rows = (n + cols - 1) / cols; const int W = 640, H = 360;
        var main = NightManager.Instance.PlayerCamera.GetComponent<Camera>(); Vector3 pos = main.transform.position; Quaternion rot = main.transform.rotation; float fov = main.fieldOfView;
        var tex = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++)
        {
            var v = p[i + 1].Split(',').Select(F).ToArray();
            main.transform.SetPositionAndRotation(new Vector3(v[0], v[1], v[2]), Quaternion.Euler(v[4], v[3], 0f)); main.fieldOfView = v.Length > 5 ? v[5] : 70f;
            Stage11Checks.Render(main, tex, W, H, (i % cols) * W, (rows - 1 - i / cols) * H);
        }
        main.transform.SetPositionAndRotation(pos, rot); main.fieldOfView = fov;
        tex.Apply(); System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        Log("views " + p[0]);
    }

    // Moments <קידומת> <שניות>: מצלם את המסך ברגעים של הלילה, רושם כל שורה, ומודד זמן לפריים. להפעיל אחרי Run
    static void Moments(string arg)
    {
        var p = arg.Split(' '); float end = Time.time + F(p[1]), last = Time.time, sum = 0f, worst = 0f, endAt = -1f, nearest = 99f; int frames = 0, got = 0, over = 0; string line = ""; bool son = false, up = false;
        var done = new HashSet<string>(); var w = new Walker(); w.Begin();
        var go = new GameObject("N6Moments"); Object.DontDestroyOnLoad(go);
        void Shot(string n) { if (!done.Add(n)) return; ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}_{n}.png"); Log($"moment {n} t={Time.time:0.0} at {NightManager.Instance.Player.position}"); }
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            var nm = NightManager.Instance;
            if (nm == null || Mode == null || Time.time > end)
            {
                Log($"frame avg {sum / Mathf.Max(1, frames) * 1000f:0.0} ms, worst {worst * 1000f:0} ms, over 33 ms {over}/{frames}; shadow nearest {nearest:0.0} m; {w.Report}" + (endAt > 0f ? $"; next night {Time.time - endAt:0.0}s after the couch" : ""));
                Object.Destroy(go); return;
            }
            if (nm.Level == null) return;
            if (Mode.LastLine != line) { line = Mode.LastLine; Log($"line t={Time.time:0.0} \"{line}\""); }
            if (Mode.Ended)
            {
                if (endAt < 0f) endAt = Time.time;
                float t = Time.time - endAt; if (t > 1.6f) Shot("couch"); if (!Mode.Speaking && t > 3f && nm.Controller.Animator.TryGetComponent(out HeroIK _)) { if (last < endAt) last = Time.time; if (Time.time - last > 1.9f) Shot("pain"); }
                return;
            }
            if (nm.Busy || Time.deltaTime <= 0f) return;
            w.Measure(nm); frames++; sum += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > 0.033f) over++;
            if (nm.Shadow != null && nm.Shadow.GetComponent<ShadowSkin>().Alpha > 0.5f) nearest = Mathf.Min(nearest, Vector3.Distance(nm.Shadow.transform.position, nm.Player.position));
            if (Time.time - last > 1.2f) Shot("start");
            if (Mode.Collected > got) { got = Mode.Collected; last = Time.time; Log($"collected {got} t={Time.time:0.0} at {nm.Player.position}"); }
            if (got > 0 && Time.time - last > 1.2f) Shot("got" + got);
            if (!up && nm.Player.position.y > 1.4f && nm.Player.position.y < 1.9f) { up = true; Shot("stairs"); }
            if (Mode.SonSaid && !son && line.Contains("heard")) { son = true; Shot("son"); }
            if (got == 3 && HouseLayout.RoomAt(nm.Player.position)?.id == RoomId.Living) Shot("living");
        };
    }

    // Status: מצב המשחק, מספר Renderers ואורות דולקים
    static void Status()
    {
        var nm = NightManager.Instance;
        Log($"night {nm.CurrentNight + 1} busy {nm.Busy} player {nm.Player.position} got {(Mode ? Mode.Collected : -1)} line \"{(Mode ? Mode.LastLine : "")}\" renderers {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length} lights {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled)} shadowed {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.shadows != LightShadows.None)} fps {1f / Time.smoothDeltaTime:0} timeScale {Time.timeScale}");
    }

    // GoTo x y z: הולך לשם במקשים אמיתיים
    static void GoTo(string arg)
    {
        var p = arg.Split(' ').Select(F).ToArray(); bool sent = false;
        var w = new Walker { next = () => { if (sent) return null; sent = true; return new Vector3(p[0], p[1], p[2]); } };
        w.done = s => Log("GOTO " + s);
        Run(w);
    }

    static void GoCouch() { var c = Mode.House.couchStand; GoTo($"{c.x} {c.y} {c.z}"); }

    // PauseEnd: כשהוא כבר יושב, לוחץ Esc, בודק שכלום לא זז 2 שניות ושהשורה לא התקדמה, וממשיך. להפעיל אחרי Run
    static void PauseEnd()
    {
        float at = -1f, paused = -1f, release = 0f; Vector3 cam = Vector3.zero; string line = ""; bool done = false;
        var go = new GameObject("N6Pause"); Object.DontDestroyOnLoad(go);
        void Esc() { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Escape)); release = Time.realtimeSinceStartup + 0.15f; }
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Mode == null || done && release == 0f) { Object.Destroy(go); return; }
            if (release > 0f && Time.realtimeSinceStartup > release) { release = 0f; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); }
            if (at < 0f) { if (Mode.Ended) at = Time.time; return; }
            var now = NightManager.Instance.PlayerCamera.transform.position;
            if (paused < 0f) { if (Time.time - at > 2.5f) { Esc(); paused = Time.realtimeSinceStartup; } return; }
            if (Time.realtimeSinceStartup - paused < 0.5f) { cam = now; line = Mode.LastLine; return; }
            if (!done && Time.realtimeSinceStartup - paused > 2.5f) { Log($"paused on the couch: timeScale {Time.timeScale}, camera moved {Vector3.Distance(cam, now):0.0000} m, same line {line == Mode.LastLine}"); done = true; Esc(); }
        };
    }

    // Map <חצי רוחב בתאים>: סביב השחקן. # חסום, . מגיעים מההתחלה, o פנוי אבל כיס סגור לפי הרשת, P השחקן, G הזיכרונות. למעלה = צפון
    static void Map(string arg)
    {
        int r = int.Parse(arg); Vector3 me = NightManager.Instance.Player.position; int f = HouseLayout.FloorOf(me.y); var g = Mode.House.grids[f];
        var reach = GridPath.Reachable(g.walk, g.Cell(f == 0 ? HouseLayout.Spawn : HouseLayout.StairHigh)); var c = g.Cell(me); var items = Mode.House.memories.Select(m => g.Cell(m.stand)).ToList();
        for (int y = c.y + r; y >= c.y - r; y--)
        {
            string line = "";
            for (int x = c.x - r; x <= c.x + r; x++) { var p = new Vector2Int(x, y); line += p == c ? 'P' : !GridPath.Inside(g.walk, p) ? ' ' : items.Contains(p) ? 'G' : !g.walk[x, y] ? '#' : reach.Contains(p) ? '.' : 'o'; }
            Log("MAP " + line);
        }
        Log($"MAP centre {me}, cell {g.cell} m");
    }

    // Pockets <n>: מחוץ ל-Play. בכמה בתים יש כיס סגור (לפי הרשת) גדול מ-6 תאים, שנוגע ב-3 תאים במקום שאפשר להגיע אליו
    static void Pockets(string arg)
    {
        int n = int.Parse(arg), houses = 0; string first = "";
        for (int s = 0; s < n; s++)
        {
            var d = HouseGenerator.Generate(s, out _); if (d == null) continue; int worst = 0;
            for (int f = 0; f < 2; f++)
            {
                var g = d.grids[f]; var seen = new HashSet<Vector2Int>(GridPath.Reachable(g.walk, g.Cell(f == 0 ? HouseLayout.Spawn : HouseLayout.StairHigh)));
                for (int x = 0; x < g.walk.GetLength(0); x++) for (int y = 0; y < g.walk.GetLength(1); y++)
                {
                    var p = new Vector2Int(x, y); if (!g.walk[x, y] || seen.Contains(p)) continue;
                    var pocket = GridPath.Reachable(g.walk, p); worst = Mathf.Max(worst, pocket.Count()); foreach (var q in pocket) seen.Add(q);
                }
            }
            if (worst > 6) { houses++; if (first.Length < 200) first += $" {s}:{worst}"; }
        }
        Log($"POCKETS in {houses}/{n} houses, seed:cells{first}");
    }
}
