using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// בדיקות של מהלך המשחק (מוות, סוף לילה, Pause, מעבר בין סצנות). נקרא דרך AutopilotBridge. עורך בלבד.
public static class Stage11Flow
{
    static void Log(string s) => Debug.Log("[FLOW] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    // Watch <real seconds>: שורה בכל פעם שמשהו משתנה: busy, קלט, לילה, כיסוי מסך, Pause. נשאר גם במעבר סצנה
    static void Watch(string arg)
    {
        float end = Time.realtimeSinceStartup + F(arg);
        var go = new GameObject("Stage11Flow");
        Object.DontDestroyOnLoad(go);
        string last = "";
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Time.realtimeSinceStartup > end) { Object.Destroy(go); return; }
            string s = Describe();
            if (s == last) return;
            last = s;
            Log($"t={Time.time:0.00} {s}");
        };
    }

    static string Describe()
    {
        var nm = NightManager.Instance;
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (nm == null) return scene;
        var flash = nm.Transition == null ? Color.clear : Flash.color;
        string cover = flash.a <= 0.001f ? "clear" : (flash.r > 0.5f ? "white" : "black") + (flash.a >= 0.99f ? "" : "~");
        float d = nm.Level != null ? Vector3.Distance(nm.Player.position, nm.Level.spawnPoint.position) : -1f;
        return $"{scene} night {nm.CurrentNight + 1} busy {(nm.Busy ? 1 : 0)} move {(nm.IsInputOn ? 1 : 0)} look {(nm.IsLookOn ? 1 : 0)} screen {cover} " +
               $"atStart {(d >= 0f && d < 0.6f ? 1 : 0)} pause {(PauseMenu.IsPaused ? 1 : 0)} mode {(nm.Mode ? nm.Mode.GetType().Name : "-")} cursor {Cursor.lockState}";
    }

    static Image Flash => (Image)typeof(TransitionEffect).GetField("flash", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(NightManager.Instance.Transition);

    static void Now() => Log(Describe() + (NightManager.Instance ? $" pos {NightManager.Instance.Player.position}" : "") + $" save {SaveSystem.HasSave}/{SaveSystem.SavedNight}");

    // Click <חלק משם הכפתור>
    static void Click(string name)
    {
        var all = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        var b = all.FirstOrDefault(x => x.name.ToLower().Contains(name.ToLower()));
        if (b == null || !b.interactable) { Log($"no button {name}; have " + string.Join(", ", all.Select(x => x.name))); return; }
        Log("click " + b.name);
        b.onClick.Invoke();
    }

    static NightProfile[] Nights => (NightProfile[])typeof(NightManager).GetField("nights", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(NightManager.Instance);

    // Holes "<לילה> <כמות>": עותק של הלילה בזיכרון עם בורות (הנכס לא משתנה). אחר כך Stage11Checks.LoadNight
    static void Holes(string arg)
    {
        var p = arg.Split(' '); int i = int.Parse(p[0]);
        var copy = Object.Instantiate(Nights[i]);
        copy.name = Nights[i].name; copy.generator.holes = int.Parse(p[1]);
        Nights[i] = copy;
    }

    // מציב את השחקן ליד הבור הראשון, עם הפנים אליו. אחר כך keys W
    static void AtHole(string dist)
    {
        foreach (var h in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None)) h.gameObject.SetActive(false);
        var nm = NightManager.Instance;
        var hole = Object.FindObjectsByType<KillZone>(FindObjectsSortMode.None).First(k => k.name == "Hole").transform.position; hole.y = 0f;
        var from = nm.Level.route.OrderBy(r => Vector3.Distance(r, hole)).First();
        Place(hole + (from - hole).normalized * F(dist), hole - from);
        Log($"hole {hole} from {from}");
    }

    internal static void Place(Vector3 pos, Vector3 look)
    {
        var nm = NightManager.Instance; var cc = nm.Player.GetComponent<CharacterController>();
        cc.enabled = false; nm.Player.SetPositionAndRotation(pos, Quaternion.LookRotation(look)); cc.enabled = true;
        nm.PlayerCamera.SnapBehind(nm.Player);
    }

    // שתי סכנות באותו פריים
    static void KillTwice() => Log($"kill {NightManager.Instance.Kill(DeathCause.Hit)} {NightManager.Instance.Kill(DeathCause.Hole)} goal {NightManager.Instance.CompleteNight()}");

    // Seeds <n>: כמה seeds מצליחים בכל לילה, עם 0 ועם 2 בורות. מחוץ ל-Play
    static void Seeds(string arg)
    {
        int n = int.Parse(arg);
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:NightProfile"))
        {
            var night = UnityEditor.AssetDatabase.LoadAssetAtPath<NightProfile>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            if (night.tileKit == null) continue;
            string line = night.name;
            foreach (int holes in new[] { 0, 2 })
            {
                var g = JsonUtility.FromJson<GeneratorParams>(JsonUtility.ToJson(night.generator)); g.holes = holes;
                int ok = 0, max = 0, bad = 0; float sum = 0f;
                for (int s = 0; s < n; s++)
                {
                    var l = LevelGenerator.Generate(s, g, out int a);
                    if (l == null) continue;
                    ok++; sum += a; max = Mathf.Max(max, a);
                    var route = LevelGenerator.Bfs(l, null);
                    if (l.holes.Count != holes || route == null || route.Any(c => l.holes.Contains(c)) || l.path.Any(c => l.holes.Contains(c))) bad++;
                }
                line += $" | holes {holes}: valid {ok}/{n}, bad {bad}, attempts avg {sum / Mathf.Max(1, ok):0.0} max {max}";
            }
            Log(line);
        }
    }

    static void Outside(string x) => Place(new Vector3(F(x), 1f, -5f), Vector3.right);

    // מיד אחרי חזרה: פגיעה נחסמת, ובלילה בלי מוות גם בור רק מחזיר להתחלה
    static void Grace() => Log($"in grace: hit {NightManager.Instance.Kill(DeathCause.Hit)}");
    static void NoDeath()
    {
        var nm = NightManager.Instance; var copy = Object.Instantiate(nm.Profile); copy.noDeath = true; copy.name = nm.Profile.name;
        Nights[nm.CurrentNight] = copy;
    }

    // מודד מתי הידיים על הראש אחרי היעד: מרחק כל יד ממרכז הראש, ומתי הלבן מתחיל
    static void EndPose()
    {
        var nm = NightManager.Instance; var a = nm.Controller.Animator; float t0 = Time.time, white = -1f, next = 0f; var sb = new System.Text.StringBuilder();
        Log($"complete {nm.CompleteNight()}");
        var go = new GameObject("Stage11End");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            float t = Time.time - t0;
            if (a == null || t > 1.3f) { Log($"night {nm.CurrentNight + 1} first white {white:0.00} | t:left/right hand to head centre, cm{sb}"); Object.Destroy(go); return; }
            if (white < 0f && Flash.color.a > 0.01f) white = t;
            if (t < next) return; next += 0.1f;
            var head = a.GetBoneTransform(HumanBodyBones.Head);
            Vector3 c = head.position + Vector3.up * 0.06f * nm.Profile.characterHeight * head.localScale.x;
            float D(HumanBodyBones b) => Vector3.Distance(a.GetBoneTransform(b).position, c) * 100f;
            sb.Append($" {t:0.0}:{D(HumanBodyBones.LeftMiddleProximal):0}/{D(HumanBodyBones.RightMiddleProximal):0}");
        };
    }

    // Shadow <שניות> [שם תמונה]: כל שינוי מצב של הצל. צילום מלא ותקריב בפעם הראשונה שהוא מציץ מול המצלמה
    static void Shadow(string arg)
    {
        var p = arg.Split(' '); float end = Time.time + F(p[0]);
        var nm = NightManager.Instance; var sh = nm.Shadow; var last = sh.Now; float since = Time.time; int inside = 0; float minRoute = 99f;
        Log($"night {nm.CurrentNight + 1} cover {nm.Level.cover.Count} ({string.Join(", ", nm.Level.cover.GroupBy(c => c.kind).Select(g => g.Key + " " + g.Count()))}) colliders {sh.GetComponentsInChildren<Collider>().Length}");
        var spots = new System.Collections.Generic.HashSet<string>(); int shots = 0; bool pending = false;
        var go = new GameObject("Stage11Shadow");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (sh == null || Time.time > end) { Log($"shadow peeks {(sh ? sh.Peeks : -1)}, different spots {spots.Count}, frames within 0.4 m of the player {inside}"); Object.Destroy(go); return; }
            Vector3 v = sh.transform.position - nm.Player.position; v.y = 0f;
            if (sh.Now != ShadowFigure.State.Waiting && v.magnitude < 0.4f) inside++;
            float ang = Vector3.Angle(nm.PlayerCamera.transform.forward, sh.transform.position + Vector3.up * 1.4f - nm.PlayerCamera.transform.position);
            if (sh.Now != last)
            {
                Log($"t={Time.time:0.0} {last}>{sh.Now} after {Time.time - since:0.00}s at {sh.transform.position.x:0.0},{sh.transform.position.z:0.0} dist {v.magnitude:0.0} angle {ang:0}");
                last = sh.Now; since = Time.time;
                if (last == ShadowFigure.State.Watching) { spots.Add($"{sh.transform.position.x:0}/{sh.transform.position.z:0}"); pending = true; }
            }
            if (p.Length > 1 && pending && last == ShadowFigure.State.Watching && ang < 28f && shots < 3 && Time.time - since > 0.15f)
            {
                pending = false; shots++;
                ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[1]}{shots}.png");
            }
        };
    }

    // מפנה את המצלמה אל הצל, כדי לבדוק שהוא מתחבא אחרי שמסתכלים עליו
    static void LookAtShadow()
    {
        var nm = NightManager.Instance; Vector3 d = nm.Shadow.transform.position - nm.PlayerCamera.transform.position;
        typeof(ThirdPersonCamera).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(nm.PlayerCamera, Quaternion.LookRotation(d).eulerAngles.y);
    }

    // Clarity <שם>: הצל בכל 7 הבהירויות, גוף ופנים, לפני המצלמה של הלילה הנוכחי
    static void Clarity(string name)
    {
        var nm = NightManager.Instance; var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var prefab = (GameObject)typeof(NightManager).GetField("shadowPrefab", f).GetValue(nm); var mat = (Material)typeof(NightManager).GetField("shadowMaterial", f).GetValue(nm);
        var ctrl = (RuntimeAnimatorController)typeof(NightManager).GetField("locomotion", f).GetValue(nm);
        const int W = 200; int H1 = 380, H2 = 200; var tex = new Texture2D(W * 7, H1 + H2, TextureFormat.RGB24, false);
        var go = new GameObject("c"); var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.1f; cam.backgroundColor = RenderSettings.fogColor;
        var clones = new GameObject[7]; Vector3 at = nm.Player.position; Quaternion q = nm.Player.rotation;
        for (int i = 0; i < 7; i++)
        {
            clones[i] = CharacterFactory.Spawn(prefab, nm.LevelRoot, 1.8f, ctrl, out _);
            clones[i].transform.SetPositionAndRotation(at + q * new Vector3(0, 0, 3.4f), q * Quaternion.Euler(0, 180, 0));
            clones[i].AddComponent<ShadowSkin>().Dress(mat, Nights[i].shadowClarity);
            clones[i].GetComponent<ShadowSkin>().Alpha = 0f;
        }
        int frame = 0;
        var s = new GameObject("Stage11Clarity");
        s.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (++frame < 5) return;
            for (int i = 0; i < 7; i++)
            {
                clones[i].GetComponent<ShadowSkin>().Alpha = 1f;
                Vector3 foot = clones[i].transform.position;
                cam.fieldOfView = 38f; go.transform.position = foot - q * Vector3.forward * 3f + Vector3.up * 1.2f; go.transform.LookAt(foot + Vector3.up * 0.92f);
                Stage11Checks.Render(cam, tex, W, H1, i * W, H2);
                cam.fieldOfView = 26f; go.transform.position = foot - q * Vector3.forward * 1f + Vector3.up * 1.7f; go.transform.LookAt(foot + Vector3.up * 1.7f);
                Stage11Checks.Render(cam, tex, W, H2, i * W, 0);
                Object.Destroy(clones[i]); clones[i].SetActive(false);
            }
            tex.Apply(); System.IO.File.WriteAllBytes($"Logs/autopilot/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex); Object.Destroy(go); Object.Destroy(s); Log("clarity " + name);
        };
    }

    // ShadowZoom <שם>: כשהצל מציץ, תקריב מהמקום של המצלמה (עם אפקטים, בלי ממשק)
    static void ShadowZoom(string name)
    {
        var nm = NightManager.Instance; float since = 0f;
        var go = new GameObject("Stage11Zoom");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (nm.Shadow == null) { Object.Destroy(go); return; }
            since = nm.Shadow.Now == ShadowFigure.State.Watching ? since + Time.deltaTime : 0f;
            if (since < 0.2f) return;
            var main = nm.PlayerCamera.GetComponent<Camera>(); float fov = main.fieldOfView; Quaternion rot = main.transform.rotation;
            Vector3 at = nm.Shadow.transform.position + Vector3.up * 1.1f;
            main.transform.LookAt(at); main.fieldOfView = 2f * Mathf.Atan(1.5f / Vector3.Distance(main.transform.position, at)) * Mathf.Rad2Deg;
            var tex = new Texture2D(480, 360, TextureFormat.RGB24, false);
            Stage11Checks.Render(main, tex, 480, 360, 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes($"Logs/autopilot/{name}.png", tex.EncodeToPNG());
            main.fieldOfView = fov; main.transform.rotation = rot; Object.Destroy(tex); Object.Destroy(go);
            Log("zoom " + name);
        };
    }

    // AutoWalk <שניות אמיתיות>: משחק באמת, עם מקשים, בלי Teleport: הולך לפי המסלול, מחכה שהסכנה תעבור, וממשיך מלילה ללילה עד התפריט
    static void AutoWalk(string arg)
    {
        float end = Time.realtimeSinceStartup + F(arg); int night = -1, k = 0, deaths = 0; float t0 = 0f, still = 0f; Vector3 last = Vector3.zero; bool wasBusy = true; var held = new System.Collections.Generic.List<Key>();
        var yaw = typeof(ThirdPersonCamera).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var go = new GameObject("Stage11AutoWalk"); Object.DontDestroyOnLoad(go);
        void Keys(params Key[] keys)
        {
            if (keys.SequenceEqual(held)) return;
            held = keys.ToList(); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        }
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            var nm = NightManager.Instance;
            if (Time.realtimeSinceStartup > end) { Keys(); Log($"autowalk ended at night {night + 1}"); Object.Destroy(go); return; }
            if (nm == null) { Keys(); if (night >= 0) { Log($"AUTO back in {Describe()} save {SaveSystem.HasSave}"); Object.Destroy(go); } return; }
            if (nm.Level == null) { Keys(); return; }
            if (nm.CurrentNight != night) { night = nm.CurrentNight; k = 0; deaths = 0; wasBusy = true; }
            if (nm.Busy || !nm.IsInputOn)
            {
                if (!wasBusy) Log($"AUTO night {night + 1} {(Vector3.Distance(nm.Player.position, nm.Level.route.Count > 0 ? nm.Level.route[^1] : nm.Player.position) < 3f ? "GOAL" : "stopped (death or sequence)")} after {Time.time - t0:0.0}s at {nm.Player.position} near {string.Join(" ", Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None).Select(h => h.transform.position).Where(h => Vector3.Distance(h, nm.Player.position) < 3f))} waypoint {k}, shadow peeks {(nm.Shadow ? nm.Shadow.Peeks : 0)}");
                wasBusy = true; Keys(); return;
            }
            if (wasBusy) { wasBusy = false; k = 0; t0 = Time.time; still = 0f; last = nm.Player.position; }
            if (nm.Mode is ILaneRun lane) { Stage11Lanes.Step(lane); return; }
            var r = SafeRoute(nm.Level.route); Vector3 me = nm.Player.position;
            if (r.Count < 2) { Keys(Key.W, Key.LeftShift); return; }
            Vector3 d = r[Mathf.Min(k, r.Count - 1)] - me; d.y = 0f;
            bool slow = nm.Riding || Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None).Any(h => Vector3.Distance(h.transform.position, me) < 7f);
            if (d.magnitude < (slow && !nm.Riding ? 1.1f : 0.5f) && k < r.Count - 1) { k++; return; }
            yaw.SetValue(nm.PlayerCamera, Mathf.MoveTowardsAngle((float)yaw.GetValue(nm.PlayerCamera), Quaternion.LookRotation(d).eulerAngles.y, 360f * Time.deltaTime));
            if (Danger(r, k, me, slow ? nm.Profile.moveSpeed : nm.Profile.sprintSpeed)) { Keys(); still = 0f; return; }
            still = (me - last).magnitude < 0.2f * Time.deltaTime ? still + Time.deltaTime : 0f; last = me;
            if (still > 4f) { Log($"AUTO STUCK night {night + 1} at {me} waypoint {k}"); still = 0f; k = Mathf.Max(0, k - 1); }
            if (slow) Keys(Key.W); else Keys(Key.W, Key.LeftShift);
        };
    }

    // המסלול עובר לפעמים לאורך קו הסיור: הולכים לידו (1.1 מ'), בצד שממנו באים
    static System.Collections.Generic.List<Vector3> SafeRoute(System.Collections.Generic.List<Vector3> route)
    {
        var r = route.ToList();
        foreach (var h in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
        {
            Vector3 dir = (h.b - h.a).normalized, n = Vector3.Cross(Vector3.up, dir); float side = 0f;
            for (int i = 0; i < route.Count; i++)
            {
                float off = Vector3.Dot(route[i] - h.a, n), along = Vector3.Dot(route[i] - h.a, dir);
                bool on = Mathf.Abs(off) < 0.5f && along > -0.5f && along < Vector3.Distance(h.a, h.b) + 0.5f;
                if (!on) { side = Mathf.Abs(off) > 0.5f ? Mathf.Sign(off) : 0f; continue; }
                if (side == 0f) for (int j = i; j < route.Count && side == 0f; j++) { float o = Vector3.Dot(route[j] - h.a, n); if (Mathf.Abs(o) > 0.5f) side = Mathf.Sign(o); }
                r[i] += n * side * 1.1f;
            }
        }
        return r;
    }

    // האם מי שממשיך עכשיו במסלול ייפגש עם סכנה בשניות הקרובות
    static bool Danger(System.Collections.Generic.List<Vector3> r, int k, Vector3 me, float speed)
    {
        var tf = typeof(Hazard).GetField("t", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var h in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
        {
            float t = (float)tf.GetValue(h), len = Vector3.Distance(h.a, h.b); Vector3 p = me; int i = k;
            for (float s = 0f; s < 2f; s += 0.04f)
            {
                Vector3 to = r[Mathf.Min(i, r.Count - 1)] - p; to.y = 0f;
                if (to.magnitude < 0.3f && i < r.Count - 1) { i++; continue; }
                p += to.normalized * speed * Mathf.Clamp01(0.3f + s * 2f) * 0.04f;
                Vector3 at = Vector3.Lerp(h.a, h.b, Mathf.PingPong(t + s * h.speed / len, 1f)) - p; at.y = 0f;
                if (at.magnitude < 0.98f) return true;
            }
        }
        return false;
    }

    static void Dump()
    {
        var nm = NightManager.Instance;
        Log($"player {nm.Player.position} route " + string.Join(" ", nm.Level.route.Select(r => $"{r.x:0},{r.z:0}")) + " hazards " +
            string.Join(" ", Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None).Select(h => $"[{h.a.x:0},{h.a.z:0}>{h.b.x:0},{h.b.z:0} v{h.speed} now {h.transform.position} r {h.GetComponent<Collider>().bounds.extents.x:0.0}]")));
    }

    // מפעיל Pause, בודק שהזמן עומד, וממשיך. בכל לילה: Restart מתוך Pause וחזרה לאותו לילה
    static void RestartAll()
    {
        int i = 0; float next = 0f; int step = 0; var go = new GameObject("Stage11Restart"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            var nm = NightManager.Instance; float now = Time.realtimeSinceStartup;
            if (nm == null || now < next) return;
            var pm = Object.FindFirstObjectByType<PauseMenu>();
            if (step == 0) { if (i > 6) { Object.Destroy(go); Log("RestartAll done"); return; } GameSession.LoadGame(i); step = 1; next = now + 6f; }
            else if (step == 1) { if (nm.Busy) return; pm.Pause(); step = 2; next = now + 0.5f; Log($"R{i + 1} paused: move {nm.IsInputOn} timeScale {Time.timeScale} t {Time.time:0.00}"); }
            else if (step == 2) { pm.Resume(); step = 3; next = now + 0.3f; Log($"R{i + 1} t {Time.time:0.00}"); }
            else if (step == 3) { Log($"R{i + 1} resumed: move {nm.IsInputOn} look {nm.IsLookOn} timeScale {Time.timeScale}"); pm.Pause(); Click("restart"); step = 4; next = now + 6f; }
            else if (step == 4) { if (nm.Busy) return; Log($"R{i + 1} restarted: night {nm.CurrentNight + 1} move {nm.IsInputOn} timeScale {Time.timeScale} save {SaveSystem.SavedNight}"); i++; step = 0; }
        };
    }

    static void Hold() { var nm = NightManager.Instance; nm.Shadow.HoldAt(nm.Player.position + nm.Player.forward * 5f, nm.Player.rotation * Quaternion.Euler(0, 180, 0)); }
    static void Release() => NightManager.Instance.Shadow.Release();

    // Seed <n>: שאר הלילות ייבנו מה-seed הזה, עד סוף ה-Play. -1 = חזרה ל-seed של הלילה
    static void Seed(string n) => NightManager.TestSeed = int.Parse(n) < 0 ? (int?)null : int.Parse(n);

    // תוצאת הבילד האחרון (ההודעה של Phase10Builder לא תמיד מגיעה ללוג של ה-Bridge)
    static void LastBuild()
    {
        var r = UnityEditor.Build.Reporting.BuildReport.GetLatestReport(); var s = r.summary;
        Log($"build {s.result}, errors {s.totalErrors}, warnings {s.totalWarnings}, {s.totalSize / 1048576f:0.0} MB, {s.totalTime.TotalSeconds:0}s, ended {s.buildEndedAt.ToLocalTime()}, {s.outputPath}");
        foreach (var m in r.steps.SelectMany(x => x.messages).Where(m => m.type != LogType.Log).Select(m => $"{m.type}: {m.content}").Distinct().Take(8)) Log(m.Length > 250 ? m.Substring(0, 250) : m);
    }
}
