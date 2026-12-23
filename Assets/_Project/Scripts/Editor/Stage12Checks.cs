using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// בדיקות סרט הפתיחה, דרך AutopilotBridge ("call Stage12Checks.X arg"). עורך בלבד, מקשים אמיתיים.
public static class Stage12Checks
{
    const string Dir = "Logs/autopilot/";

    static void Log(string s) => Debug.Log("[OPENING] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static NightManager Nm => NightManager.Instance;
    static OpeningSequence Op => Nm != null ? Nm.Opening : null;
    static bool InMenu => Object.FindFirstObjectByType<MainMenu>() != null;
    static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));

    static object Field(object o, string name) => o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
    static float LidScale => ((RectTransform)Field(Nm.Intro, "topLid")).localScale.y;
    static Color Flash => ((Image)Field(Nm.Transition, "flash")).color;
    static string Year => ((TMPro.TMP_Text)Field(Nm.Intro, "yearText")) is var t && t.gameObject.activeInHierarchy ? t.text : "";

    static Stage11Sampler Runner(string name, Action tick = null)
    {
        var go = new GameObject(name);
        Object.DontDestroyOnLoad(go);
        var r = go.AddComponent<Stage11Sampler>();
        r.Sample = tick;
        return r;
    }

    public static string Hello()
    {
        var s = SceneManager.GetActiveScene();
        return $"{Application.unityVersion} scene {s.path} dirty {s.isDirty} night {PlayerPrefs.GetInt("AA_LastNight", -1)} year {PlayerPrefs.GetString("AA_LastYear", "-")}";
    }

    static void Now() => Log(Op != null ? State() : Nm != null ? $"no opening, night {Nm.CurrentNight + 1} busy {Nm.Busy}" : "no game");
    static void Seek(string arg) => Op.Seek(F(arg));

    static string State()
    {
        var o = Op;
        if (o == null) return "no opening";
        var cam = Nm.PlayerCamera.transform;
        string anims = string.Join(",", o.GetComponentsInChildren<Animator>().Select(a => a.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("0.000")));
        // איפה הידיים בפועל, אחרי ה-IK
        foreach (var b in o.GetComponentsInChildren<FirstPersonBody>())
        {
            var a = b.GetComponentInChildren<Animator>();
            anims += $" hands {a.GetBoneTransform(HumanBodyBones.LeftHand).position:0.0000} {a.GetBoneTransform(HumanBodyBones.RightIndexIntermediate).position:0.0000}";
        }
        return $"clock {o.Clock:0.000} scene {o.SceneIndex + 1} cam {cam.position:0.0000} {cam.eulerAngles:0.000} lids {o.Lids:0.000} year '{Year}' caption '{o.CaptionNow}' {o.CaptionAlpha:0.000} armed {o.SkipArmed} anims [{anims}]";
    }

    // Film "<שם> <כל כמה שניות> [מ-] [עד]": צילומי מסך לפי שעון הסרט. עם "מ-" קופצים לשם
    static void Film(string arg)
    {
        var p = arg.Split(' ');
        float every = F(p[1]), from = p.Length > 2 ? F(p[2]) : 0f, to = p.Length > 3 ? F(p[3]) : 999f, next = from;
        int n = 0;
        Stage11Sampler r = null;
        r = Runner("Stage12Film", () =>
        {
            if (Op == null) { if (n > 0) { Log($"film {p[0]} done, {n} shots"); Object.Destroy(r.gameObject); } return; }
            if (Op.Clock < from - 0.5f) { Op.Seek(from - 0.5f); return; }
            if (Op.Clock > to) { Log($"film {p[0]} done, {n} shots"); Object.Destroy(r.gameObject); return; }
            if (Op.Clock < next) return;
            next += every;
            Log($"film {n:000} {State()}");
            ScreenCapture.CaptureScreenshot($"{Dir}{p[0]}_{n++:000}.png");
        });
    }

    // Stills "<שם> <שעון> <שעון> ...": קופץ לכל רגע, מחכה שהגוף יתייצב, ומצלם. מהיר יותר מ-Film
    static void Stills(string arg)
    {
        var p = arg.Split(' ');
        int i = 1, wait = -1;
        Stage11Sampler r = null;
        r = Runner("Stage12Stills", () =>
        {
            if (Op == null) return;
            if (i >= p.Length) { Log($"stills {p[0]} done"); Object.Destroy(r.gameObject); return; }
            float at = F(p[i]);
            if (Op.Clock < at - 0.15f) { Op.Seek(at - 0.15f); return; }
            if (Op.Clock < at) return;
            if (wait < 0) wait = 3;
            if (--wait > 0) return;
            wait = -1;
            Log($"still {i} {State()}");
            ScreenCapture.CaptureScreenshot($"{Dir}{p[0]}_{i++:000}.png");
        });
    }

    // Probe "<שם> <x y z> <pitch yaw fov>": צילום מנקודה אחרת, ביחס לעוגן של הסצנה, בלי עפעפיים
    static void Probe(string arg)
    {
        var p = arg.Split(' ');
        var scenes = (OpeningScene[])Field(Op, "scenes");
        var s = scenes[Op.SceneIndex];
        var root = s.frame != null ? s.frame : s.transform;
        var cam = Nm.PlayerCamera.GetComponent<Camera>();
        Vector3 pos = cam.transform.position; var rot = cam.transform.rotation; float fov = cam.fieldOfView; var target = cam.targetTexture;
        cam.transform.SetPositionAndRotation(root.TransformPoint(new Vector3(F(p[1]), F(p[2]), F(p[3]))), root.rotation * Quaternion.Euler(F(p[4]), F(p[5]), 0f));
        cam.fieldOfView = F(p[6]);
        var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = target;
        cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes($"{Dir}{p[0]}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // Grip "<x y z של הכוס ביד> <כיפוף>": כוונון חי של האחיזה בבר
    static void Grip(string arg)
    {
        var p = arg.Split(' ');
        var g = Op.GetComponentInChildren<OpeningGlass>().liquid.parent;
        g.localPosition = new Vector3(F(p[0]), F(p[1]), F(p[2]));
        Op.GetComponentInChildren<FirstPersonBody>().GetComponentInChildren<PoseIK>().curlR = F(p[3]);
    }

    // Clear: מחוץ ל-Play. לאורך כל הנסיעה, גם בעיניים עצומות: אף מכונית לא נכנסת בנו או בחברתה, ואנחנו לא במעקה
    static void Clear()
    {
        var d = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Opening/Opening.prefab").GetComponentInChildren<OpeningDrive>(true);
        const float w = 1.95f, l = 4.5f;
        float side = 99f, nose = 99f, rail = 99f, atNose = 0f; string near = "", bad2 = "";
        for (float t = 0f; t <= d.hitAt; t += 0.02f)
        {
            float x = d.X(t), z = d.Z(t);
            rail = Mathf.Min(rail, 5.8f - Mathf.Abs(x) - w * 0.5f);
            for (int i = 0; i < d.traffic.Length; i++)
            {
                var m = d.traffic[i]; float mz = m.z + m.speed * t, gx = Mathf.Abs(m.x - x) - w, gz = Mathf.Abs(mz - z) - l;
                if (gx < 0f && gz < nose && mz > z) { nose = gz; atNose = t; near = m.car.name; }
                if (gz < 0f) side = Mathf.Min(side, gx);
                if (gx < 0f && gz < 0f) bad2 += $" {m.car.name}@{t:0.0}";
                if (m.speed < 0f && t > 15.2f && mz > d.crossingZ + 14f && mz < d.crossingZ + 36f) bad2 += $" {m.car.name} in the crossing@{t:0.0}";
                for (int k = 0; k < i; k++) if (d.traffic[k].x == m.x && Mathf.Abs(d.traffic[k].z + d.traffic[k].speed * t - mz) < l) bad2 += $" {m.car.name}/{d.traffic[k].car.name}@{t:0.0}";
            }
        }
        Log($"CLEAR overlaps:{(bad2 == "" ? " none" : bad2)}; nearest ahead {nose:0.0} m ({near}, t {atNose:0.0}), nearest beside {side:0.0} m, rail {rail:0.0} m, crossing entered at {d.Z(15.4f) - d.crossingZ:0.0}, hit at {d.Z(d.hitAt) - d.crossingZ:0.0}");
    }

    // איפה הראש והידיים יצאו בפועל, ביחס לעוגן
    static void Bones()
    {
        var s = ((OpeningScene[])Field(Op, "scenes"))[Op.SceneIndex];
        var root = s.frame != null ? s.frame : s.transform;
        foreach (var b in s.GetComponentsInChildren<FirstPersonBody>())
        {
            var a = b.GetComponentInChildren<Animator>();
            string P(HumanBodyBones k) => $"{k} {root.InverseTransformPoint(a.GetBoneTransform(k).position):0.000}";
            Log($"bones {P(HumanBodyBones.Head)} {P(HumanBodyBones.Neck)} {P(HumanBodyBones.LeftHand)} {P(HumanBodyBones.RightHand)} {P(HumanBodyBones.Hips)}");
        }
    }

    // FastPlay on/off: בלי טעינת קוד מחדש בכל כניסה ל-Play. רק בזמן העבודה, ומחזירים בסוף
    static void FastPlay(string arg)
    {
        EditorSettings.enterPlayModeOptions = arg == "on" ? EnterPlayModeOptions.DisableDomainReload : EnterPlayModeOptions.None;
    }

    // ---------- צילום מצב: האם לילה 1 זהה אחרי הסרט ----------

    // Snapshot <שם>: שנייה אחרי שלילה 1 התחיל (מחכה לו)
    static void Snapshot(string name) { var r = Runner("Stage12Snap"); r.StartCoroutine(Snap(name, r.gameObject)); }

    static IEnumerator Snap(string name, GameObject kill = null)
    {
        while (Nm == null || Nm.Mode == null || Nm.Level == null || Nm.Busy) yield return null;
        yield return new WaitForSeconds(1f);
        var c = Nm.PlayerCamera.GetComponent<Camera>();
        var lines = new List<string>
        {
            $"night {Nm.CurrentNight} mode {Nm.Mode.name} input {Nm.IsInputOn} {Nm.IsLookOn} save {SaveSystem.SavedNight}/{SaveSystem.SavedYear} timeScale {Time.timeScale} paused {PauseMenu.IsPaused} cursor {Cursor.visible}",
            $"volume {Nm.GlobalVolume.sharedProfile.name}",
            "volumes " + string.Join(", ", Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Where(v => v.isActiveAndEnabled).Select(v => $"{v.name}:{v.priority}:{v.sharedProfile?.name}").OrderBy(x => x)),
            $"fog {RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogDensity} {RenderSettings.fogMode}",
            $"sun {Nm.Sun.color} {Nm.Sun.intensity} {Nm.Sun.transform.eulerAngles} {Nm.Sun.enabled}",
            $"ambient {RenderSettings.ambientMode} {RenderSettings.ambientLight} {RenderSettings.ambientIntensity} reflection {RenderSettings.reflectionIntensity} sky {(RenderSettings.skybox != null ? RenderSettings.skybox.name : "none")}",
            $"camera fov {c.fieldOfView:0.00} near {c.nearClipPlane} far {c.farClipPlane} clear {c.clearFlags} {c.backgroundColor} mask {c.cullingMask} pos {c.transform.position:0.00} rot {c.transform.eulerAngles:0.0}",
            "cameras " + string.Join(", ", Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).Select(x => x.name).OrderBy(x => x)),
            $"player {Nm.Player.position:0.00} {Nm.Player.eulerAngles:0.0} controller {Nm.Controller.enabled} followCam {Nm.PlayerCamera.enabled}",
            $"lids {LidScale:0.000} flash {Flash} year '{Year}'",
            "audio " + string.Join(", ", Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Select(a => $"{a.name}:{(a.clip ? a.clip.name : "-")}:{a.isPlaying}:{a.volume:0.00}:{a.mute}").OrderBy(x => x)) + $" listenerPause {AudioListener.pause}",
            $"canvases " + string.Join(", ", Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).Select(x => $"{x.name}:{x.sortingOrder}").OrderBy(x => x)),
        };
        File.WriteAllLines($"{Dir}snap_{name}.txt", lines);
        ScreenCapture.CaptureScreenshot($"{Dir}snap_{name}.png");
        string direct = Dir + "snap_direct.txt";
        if (name != "direct" && File.Exists(direct))
        {
            var was = File.ReadAllLines(direct);
            var diff = Enumerable.Range(0, lines.Count).Where(i => i >= was.Length || was[i] != lines[i]).Select(i => $"\n   direct: {(i < was.Length ? was[i] : "-")}\n   {name}: {lines[i]}").ToArray();
            Log($"SNAP {name}: {(diff.Length == 0 ? "same as direct" : "DIFFERENT" + string.Concat(diff))}");
        }
        else Log($"SNAP {name} saved");
        if (kill != null) Object.Destroy(kill);
    }

    // ---------- Matrix: תפריט, דילוג, Pause, Restart, Main Menu, Continue. הכול במקשים ----------

    static int bad;

    static void Check(bool ok, string what)
    {
        if (!ok) bad++;
        Log((ok ? "ok   " : "FAIL ") + what);
    }

    static IEnumerator Real(float s) { yield return new WaitForSecondsRealtime(s); }

    static IEnumerator Press(params Key[] keys)
    {
        foreach (var k in keys)
        {
            Keys(k);
            yield return Real(0.12f);
            Keys();
            yield return Real(0.2f);
        }
    }

    static IEnumerator Until(Func<bool> done, float limit, string what)
    {
        float end = Time.realtimeSinceStartup + limit;
        while (!done() && Time.realtimeSinceStartup < end) yield return null;
        if (!done()) Check(false, "timeout: " + what);
    }

    // מהתפריט, Enter על New Game
    static IEnumerator NewGame()
    {
        if (!InMenu) GameSession.LoadMainMenu();
        yield return Until(() => InMenu, 10f, "menu");
        yield return Real(0.8f);
        yield return Press(Key.Enter);
        yield return Until(() => Op != null && Op.Clock > 0f, 10f, "opening starts after New Game");
    }

    // Matrix "[סצנה ראשונה] [אחרונה]"
    static void Matrix(string arg)
    {
        var p = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var r = Runner("Stage12Matrix");
        r.StartCoroutine(RunMatrix(p.Length > 0 ? int.Parse(p[0]) : 1, p.Length > 1 ? int.Parse(p[1]) : 6, r.gameObject));
    }

    static IEnumerator RunMatrix(int first, int last, GameObject go)
    {
        bad = 0;
        Key[] second = { Key.Space, Key.Enter, Key.E, Key.Space, Key.Enter, Key.E };
        for (int i = first; i <= last; i++)
        {
            // לחיצה ראשונה, Pause מעל ההודעה, Resume עם Enter, ולחיצה שנייה
            yield return NewGame();
            float at = Op.StartOf(i - 1) + 0.9f;
            Op.Seek(at);
            yield return Until(() => Op.Clock > at + 0.15f, 5f, "seek");
            Check(Op.SceneIndex == i - 1 && Year == "", $"scene {i} is on, no year text, clock {Op.Clock:0.00}");
            yield return Press(Key.Space);
            Check(Op != null && Op.SkipArmed && !Op.Skipping, $"scene {i}: first key only shows the prompt");
            Keys(Key.Escape); yield return Real(0.12f); Keys(); yield return Real(0.1f);
            Check(PauseMenu.IsPaused, $"scene {i}: Esc pauses");
            string before = State(); float time = Time.time;
            ScreenCapture.CaptureScreenshot($"{Dir}m{i}_pause.png");
            yield return Real(1.2f);
            Check(State() == before && Time.time == time && AudioListener.pause, $"scene {i}: frozen | {before} | {State()}");
            Keys(Key.Enter); yield return Real(0.12f); Keys();
            Check(!PauseMenu.IsPaused && Op != null && !Op.Skipping && Op.Clock > 0f, $"scene {i}: Resume with Enter does not skip | {State()}");
            yield return Real(0.1f);
            Check(Op != null && Op.SkipArmed, $"scene {i}: prompt still waits after Resume");
            Keys(second[i - 1]);
            yield return Until(() => Op == null, 3f, "skip");
            Keys();
            Check(LidScale > 0.999f && Year == "1977" && !Nm.IsInputOn && !PauseMenu.IsPaused, $"scene {i}: second key ({second[i - 1]}) skips to '{Year}', lids {LidScale:0.00}");
            // מקשים בזמן השנה לא דולפים
            yield return Press(Key.E, Key.Space, Key.Enter);
            Check(!PauseMenu.IsPaused && Year == "1977", $"scene {i}: keys during the year do nothing");
            yield return Snap($"skip{i}");
        }

        // ההודעה פגה: לחיצה מאוחרת היא שוב ראשונה
        yield return NewGame();
        yield return Until(() => Op.Clock > 1f, 5f, "clock");
        yield return Press(Key.Space);
        yield return Until(() => !Op.SkipArmed, 6f, "prompt ends");
        float expired = Op.Clock;
        yield return Press(Key.Space);
        Check(Op != null && Op.SkipArmed && !Op.Skipping, $"prompt ended at {expired:0.0}, a late key shows it again");
        // Esc ומקש דילוג באותו פריים: Pause, בלי דילוג
        Keys(Key.Escape, Key.Space); yield return Real(0.12f); Keys(); yield return Real(0.1f);
        Check(PauseMenu.IsPaused && Op != null && !Op.Skipping, "Esc and Space together: paused, not skipped");

        // Restart Night
        yield return Press(Key.DownArrow, Key.Enter);
        yield return Until(() => Nm != null && Nm.Mode != null, 10f, "restart");
        Check(Op == null && Nm.CurrentNight == 0 && !PauseMenu.IsPaused, "Restart Night: Night 1 without the opening");
        yield return Snap("restart");

        // Main Menu, ואז Continue
        yield return NewGame();
        Op.Seek(12f);
        yield return Real(0.5f);
        yield return Press(Key.Escape, Key.DownArrow, Key.DownArrow, Key.Enter);
        yield return Until(() => InMenu, 10f, "main menu");
        Check(InMenu && SaveSystem.HasSave && SaveSystem.SavedNight == 0 && SaveSystem.SavedYear == "1977" && Time.timeScale == 1f && !AudioListener.pause, $"Main Menu works, save {SaveSystem.SavedNight}/{SaveSystem.SavedYear}");
        yield return Real(0.8f);
        yield return Press(Key.DownArrow, Key.Enter);
        yield return Until(() => Nm != null && Nm.Mode != null, 10f, "continue");
        Check(Op == null && Nm.CurrentNight == 0, "Continue: Night 1 without the opening");
        yield return Snap("continue");

        // Continue עם שמירה של לילה 4
        SaveSystem.Save(3, "2002");
        GameSession.LoadMainMenu();
        yield return Until(() => InMenu, 10f, "menu");
        yield return Real(0.8f);
        yield return Press(Key.DownArrow, Key.Enter);
        yield return Until(() => Nm != null && Nm.Mode != null, 10f, "continue 4");
        Check(Op == null && Nm.CurrentNight == 3, $"Continue with a save of 2002 starts night {Nm.CurrentNight + 1}");
        Log($"MATRIX finished, {bad} failed");
        Object.Destroy(go);
    }

    // Sounds: צפצופים זמניים בכל השדות (רק בעותק שרץ): מתנגנים בזמן, Pause עוצר אותם, הכתוביות נעלמות, ודילוג משתיק
    static void Sounds() { var r = Runner("Stage12Sounds"); r.StartCoroutine(RunSounds(r.gameObject)); }

    static IEnumerator RunSounds(GameObject go)
    {
        bad = 0;
        yield return NewGame();
        var all = (OpeningSequence.Sound[])Field(Op, "sounds");
        foreach (var s in all) s.clip = MusicPlayer.MakeBeepLoop(440f, 0.5f, 0.1f);
        string Playing() => string.Join(",", all.Where(s => s.source != null && s.source.isPlaying).Select(s => s.name));
        Op.Seek(3f); yield return Real(0.3f);
        Check(Playing() == "officeHum", $"clock {Op.Clock:0.0}: {Playing()}");
        Op.Seek(26.6f); yield return Real(0.2f);
        Check(Playing() == "rain,engineStart", $"clock {Op.Clock:0.0}: {Playing()}");
        Op.Seek(29f); yield return Real(0.3f);
        var rain = all.First(s => s.name == "rain").source;
        yield return Press(Key.Escape);
        int at = rain.timeSamples;
        yield return Real(0.7f);
        Check(PauseMenu.IsPaused && rain.timeSamples == at, $"Pause holds the sound at sample {at}, {rain.timeSamples}");
        yield return Press(Key.Escape);
        yield return Real(0.2f);
        Check(rain.isPlaying && rain.timeSamples != at, "Resume continues it");
        Op.Seek(47.8f); yield return Real(0.1f);
        Check(Playing() == "crash", $"clock {Op.Clock:0.0}: {Playing()}");
        Op.Seek(50.2f); yield return Real(0.2f);
        Check(Op.CaptionNow == "", $"clock {Op.Clock:0.0}: no caption when the clip is assigned, playing {Playing()}");
        all.First(s => s.name == "sirens").clip = null;
        Op.Seek(53f); yield return Real(0.1f);
        Check(Op.CaptionNow == "[sirens]", $"clock {Op.Clock:0.0}: caption is back without a clip: '{Op.CaptionNow}'");
        yield return NewGameFromPause();
        all = (OpeningSequence.Sound[])Field(Op, "sounds");
        foreach (var s in all) s.clip = MusicPlayer.MakeBeepLoop(440f, 0.5f, 0.1f);
        Op.Seek(24f); yield return Real(0.3f);
        var src = all.First(s => s.name == "rain").source;
        Check(src.isPlaying, "rain plays before the skip");
        yield return Press(Key.Space, Key.Space);
        yield return Until(() => Op == null, 3f, "skip");
        Check(src == null || !src.isPlaying, "skip stops the sounds");
        Log($"SOUNDS finished, {bad} failed");
        Object.Destroy(go);
    }

    static IEnumerator NewGameFromPause() { GameSession.LoadMainMenu(); yield return Until(() => InMenu, 10f, "menu"); yield return NewGame(); }

    // ---------- בדיקות הסיום ----------

    // Playable watched|skipped: אחרי הסרט, לילה 1 באמת משוחק: Pause ו-Resume, הליכה, ואז השחקן האוטומטי עד היעד
    static void Playable(string how) { var r = Runner("Stage12Playable"); r.StartCoroutine(RunPlayable(how, r.gameObject)); }

    static IEnumerator RunPlayable(string how, GameObject go)
    {
        bad = 0;
        yield return NewGame();
        if (how == "skipped") { Op.Seek(5f); yield return Real(0.3f); yield return Press(Key.Space, Key.Space); }
        yield return Until(() => Op == null, 80f, "the opening ends");
        yield return Until(() => Nm.Mode != null && !Nm.Busy, 12f, "Night 1 starts");
        Vector3 from = Nm.Player.position;
        Keys(Key.W); yield return Real(1f); Keys();
        Check(Vector3.Distance(from, Nm.Player.position) > 0.3f, $"{how}: W moves him {Vector3.Distance(from, Nm.Player.position):0.00} m");
        yield return Press(Key.Escape);
        Vector3 pos = Nm.Player.position, cam = Nm.PlayerCamera.transform.position; float time = Time.time;
        Keys(Key.W); yield return Real(0.8f); Keys(); yield return Real(0.1f);
        Check(PauseMenu.IsPaused && Time.time == time && Nm.Player.position == pos && Nm.PlayerCamera.transform.position == cam, $"{how}: Pause in Night 1 freezes it");
        yield return Press(Key.Escape);
        Check(!PauseMenu.IsPaused && Nm.IsInputOn && Time.timeScale == 1f, $"{how}: Resume");
        typeof(Stage11AutoPlayer).GetMethod("Play", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { "150" });
        yield return Until(() => Nm.CurrentNight == 1, 160f, "goal of Night 1");
        Check(Nm.CurrentNight == 1, $"{how}: Night 1 played to the goal, night {Nm.CurrentNight + 1} loads");
        yield return Real(1f);
        Log($"PLAYABLE {how} finished, {bad} failed");
        Object.Destroy(go);
    }

    // OldCues: מחוץ ל-Play. לולאת הרגעים של VignetteSet כמו שהייתה ב-main מול RunCues, על שלוש הסצנות של ליל 7, כל 0.05 שנ'
    static void OldCues()
    {
        bool Replaced(VignetteSet.Cue[] cues, int i, float time)
        {
            for (int j = i + 1; j < cues.Length && cues[j].at <= time; j++) if (cues[j].target == cues[i].target) return true;
            return false;
        }
        void Old(VignetteSet.Cue[] cues, float time)
        {
            for (int i = 0; i < cues.Length; i++)
            {
                var c = cues[i];
                if (time < c.at || Replaced(cues, i, time)) continue;
                if (c.act != VignetteSet.Act.Move)
                {
                    bool on = c.act == VignetteSet.Act.Show;
                    if (c.target.gameObject.activeSelf != on) c.target.gameObject.SetActive(on);
                    continue;
                }
                float m = c.seconds <= 0f ? 1f : Mathf.Clamp01((time - c.at) / c.seconds);
                if (!c.steady) m = Mathf.SmoothStep(0f, 1f, m);
                c.target.SetPositionAndRotation(Vector3.Lerp(c.from.position, c.to.position, m), Quaternion.Slerp(c.from.rotation, c.to.rotation, m));
            }
        }
        foreach (var n in new[] { "Vignette_Office", "Vignette_Bar", "Vignette_CarPark" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Drive/{n}.prefab");
            GameObject a = Object.Instantiate(prefab), b = Object.Instantiate(prefab);
            a.hideFlags = b.hideFlags = HideFlags.DontSave;
            var ca = (VignetteSet.Cue[])Field(a.GetComponent<VignetteSet>(), "cues"); var cb = (VignetteSet.Cue[])Field(b.GetComponent<VignetteSet>(), "cues");
            int steps = 0, differ = 0;
            for (float t = 0f; t <= a.GetComponent<VignetteSet>().seconds; t += 0.05f, steps++)
            {
                Old(ca, t); VignetteSet.RunCues(cb, t);
                for (int i = 0; i < ca.Length; i++)
                    if (ca[i].target.position != cb[i].target.position || ca[i].target.rotation != cb[i].target.rotation || ca[i].target.gameObject.activeSelf != cb[i].target.gameObject.activeSelf) differ++;
            }
            Log($"OLDCUES {n}: {ca.Length} moments, {steps} steps, {differ} differences");
            Object.DestroyImmediate(a); Object.DestroyImmediate(b);
        }
    }

    // Night7 <שם>: ליל 7 מההתחלה, כמו שחקן שלא מדלג, עד הסוף. צילומים ברגעים קבועים של הסצנות ובצומת
    static void Night7(string name) { var r = Runner("Stage12Night7"); r.StartCoroutine(RunNight7(name, r.gameObject)); }

    static IEnumerator RunNight7(string name, GameObject go)
    {
        GameSession.LoadGame(6);
        yield return Until(() => Nm != null && Nm.CurrentNight == 6 && Nm.Mode is DriveMode, 15f, "night 7");
        var mode = (DriveMode)Nm.Mode;
        typeof(Stage11Drive).GetMethod("Play", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { "240 drive none watch" });
        float[] at = { 2.5f, 6.3f, 10f }; int n = 0;
        for (int v = 0; v < 3; v++)
            foreach (float t in at)
            {
                yield return Until(() => mode.Now == "vignette " + v && Set(mode).Clock >= t, 40f, $"vignette {v} at {t}");
                ScreenCapture.CaptureScreenshot($"{Dir}{name}_{n++:000}.png");
            }
        yield return Until(() => mode.Now == "Drive" && mode.Mover.Z > 90f, 30f, "drive"); ScreenCapture.CaptureScreenshot($"{Dir}{name}_{n++:000}.png");
        yield return Until(() => mode.Now == "Finale", 120f, "finale");
        float f = Time.time;
        foreach (float t in new[] { 2.45f, 4.2f, 6f, 6.95f, 7.12f })
        {
            yield return Until(() => Time.time >= f + t, 20f, "finale " + t);
            ScreenCapture.CaptureScreenshot($"{Dir}{name}_{n++:000}.png");
        }
        yield return Until(() => Nm == null || Object.FindFirstObjectByType<EndingSequence>().Playing, 30f, "ending");
        Check(Object.FindFirstObjectByType<EndingSequence>().Playing, "Night 7 reached the hospital ending");
        yield return Real(9f);
        ScreenCapture.CaptureScreenshot($"{Dir}{name}_{n++:000}.png");
        yield return Real(1f);
        Log($"NIGHT7 {name} done, {n} shots");
        Object.Destroy(go);
    }

    static VignetteSet Set(DriveMode m) => ((VignetteSet[])Field(m, "sets")).First(s => s != null && s.gameObject.activeSelf);

    // Record: מהתפריט, New Game, והקלטה מהפריים הראשון של הסרט ועד 4 שניות אחרי שלילה 1 מתחיל
    static void Record() { var r = Runner("Stage12Record"); r.StartCoroutine(RunRecord(r.gameObject)); }

    static IEnumerator RunRecord(GameObject go)
    {
        var viewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var view = EditorWindow.GetWindow(viewType, false, null, false);
        var size = viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        int before = (int)size.GetValue(view);
        float capture = Time.captureDeltaTime; int target = Application.targetFrameRate;

        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Opening";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4, EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
            TargetBitRate = 80f, GopSize = 10, NumConsecutiveBFrames = 0, EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High, // High מתפרק לריבועים ברגע הפגיעה
        };
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        movie.CaptureAudio = false;
        movie.OutputFile = Path.GetFullPath("Recordings/Opening");
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 30f;
        settings.CapFrameRate = false;
        var controller = new RecorderController(settings);
        Directory.CreateDirectory("Recordings");
        File.Delete("Recordings/Opening.mp4");

        yield return NewGameAtOnce();
        while (Op.SceneIndex != 0) yield return null;       // אחרי החימום: הזמן בסרטון = שעון הסרט
        controller.PrepareRecording();
        bool ok = controller.StartRecording();
        float zero = Op.Clock; int first = Time.frameCount;
        Log($"RECORD started {ok}, clock {zero:0.000}, {Screen.width}x{Screen.height}, step {Time.captureDeltaTime:0.0000}");
        int scene = -1;
        while (Op != null)
        {
            if (Op.SceneIndex != scene) { scene = Op.SceneIndex; Log($"RECORD scene {scene + 1} at clock {Op.Clock:0.000}, video {(Time.frameCount - first) / 30f:0.00}"); }
            yield return null;
        }
        Log($"RECORD 1977 at video {(Time.frameCount - first) / 30f:0.00}");
        while (Nm.Busy) yield return null;
        Log($"RECORD Night 1 input at video {(Time.frameCount - first) / 30f:0.00}");
        yield return new WaitForSeconds(4f);
        Log($"RECORD stops at video {(Time.frameCount - first) / 30f:0.00}, frames {Time.frameCount - first}");
        controller.StopRecording();
        yield return null;
        size.SetValue(view, before);
        Time.captureDeltaTime = capture; Application.targetFrameRate = target;
        Object.DestroyImmediate(settings);
        Log($"RECORD finished, game view size index {before}, now {size.GetValue(view)}");
        Object.Destroy(go);
    }

    // כמו NewGame, אבל חוזר כבר בפריים שבו הסרט נוצר
    static IEnumerator NewGameAtOnce()
    {
        if (!InMenu) GameSession.LoadMainMenu();
        yield return Until(() => InMenu, 10f, "menu");
        yield return Real(0.8f);
        Keys(Key.Enter);
        float end = Time.realtimeSinceStartup + 10f;
        while (Op == null && Time.realtimeSinceStartup < end) yield return null;
        Keys();
    }

    // ---------- Handover: כל פריים, פיקסלים, מהכתובית האחרונה (או מהדילוג) ועד שלילה 1 מתחיל ----------

    // Handover "<שם> [דילוג בזמן]" מהתפריט. "Handover direct": לילה 1 בלי הסרט, להשוואה
    static void Handover(string arg) { var r = Runner("Stage12Handover"); r.StartCoroutine(RunHandover(arg.Split(' '), r.gameObject)); }

    static IEnumerator RunHandover(string[] p, GameObject go)
    {
        string name = p[0];
        bool direct = name == "direct";
        if (direct) GameSession.LoadGame(0);
        else
        {
            yield return NewGame();
            if (p.Length > 1)
            {
                Op.Seek(F(p[1])); yield return null; yield return null;
                yield return Press(Key.Space);
                Keys(Key.Space);
            }
            else { Op.Seek(Op.Length - 3.6f); yield return null; yield return null; }
        }
        var csv = new List<string> { "time,since_year,year,opening,max_outside_text,mean" };
        float yearAt = -1f, end = Time.realtimeSinceStartup + 30f; int lit = 0, frames = 0, shots = 0; bool skipping = false; float nextShot = 0f;
        var eof = new WaitForEndOfFrame();
        while (Time.realtimeSinceStartup < end)
        {
            yield return eof;
            if (Nm == null) continue;
            if (!skipping && !direct && p.Length > 1) { if (Op != null && !Op.Skipping) continue; Keys(); skipping = true; }
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var px = tex.GetPixels32(); int w = tex.width, h = tex.height, max = 0; double sum = 0;
            // הכתובית והשנה במרכז: בפריימים השחורים רק הן מותרות
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                {
                    var c = px[y * w + x]; int v = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); sum += v;
                    if (v > max && !(Mathf.Abs(y - h / 2) < h * 0.09f && Mathf.Abs(x - w / 2) < w * 0.25f)) max = v;
                }
            if (Year != "" && yearAt < 0f) yearAt = Time.time;
            bool dark = yearAt < 0f || Year != "";
            // בדילוג: העיניים נעצמות ברבע שנייה, ורק מהרגע שהן עצומות הכול חייב להיות שחור
            if (dark && Op != null && Op.Lids < 1f) dark = false;
            if (dark) { frames++; if (max > 0) lit++; }
            float since = yearAt < 0f ? -1f : Time.time - yearAt;
            csv.Add($"{Time.time:0.000},{since:0.000},{Year},{(Op != null ? Op.Clock.ToString("0.00") : "-")},{max},{sum / (w * h / 4):0.00}");
            if (Time.time >= nextShot) { nextShot = Time.time + 0.25f; File.WriteAllBytes($"{Dir}ho_{name}_{shots++:000}.jpg", tex.EncodeToJPG(80)); }
            Object.Destroy(tex);
            if (since > 5.5f) break;
        }
        File.WriteAllLines($"{Dir}ho_{name}.csv", csv);
        Log($"HANDOVER {name}: {csv.Count - 1} frames, {frames} that must be black, {lit} with a lit pixel outside the text");
        Object.Destroy(go);
    }

    // Watch: מהתפריט, כל הסרט בלי לגעת, וצילום מצב בלילה 1
    static void Watch(string name)
    {
        var r = Runner("Stage12Watch");
        r.StartCoroutine(RunWatch(name == "" ? "watched" : name, r.gameObject));
    }

    static void Report(List<(float ms, float at)> t, int scene)
    {
        if (t.Count == 0) return;
        var s = t.OrderBy(x => x.ms).ToArray();
        Log($"frames in scene {scene + 1}: {s.Length}, avg {s.Average(x => x.ms):0.0} ms, 95% {s[(int)(s.Length * 0.95f)].ms:0.0}, worst {string.Join(", ", s.Reverse().Take(3).Select(x => $"{x.ms:0} at {x.at:0.00}"))}");
    }

    static IEnumerator RunWatch(string name, GameObject go)
    {
        yield return NewGame();
        float began = Time.time, worst = 0f; int scene = -1, frames = 0;
        var times = new List<(float ms, float at)>();
        while (Op != null)
        {
            if (Op.SceneIndex != scene) { Report(times, scene); times.Clear(); scene = Op.SceneIndex; Log($"scene {scene + 1} at clock {Op.Clock:0.00}, game time {Time.time - began:0.00}"); }
            worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++;
            times.Add((Time.unscaledDeltaTime * 1000f, Op.Clock));
            yield return null;
        }
        Report(times, scene);
        Log($"WATCHED {Time.time - began:0.0} s, {frames} frames, worst {worst * 1000f:0} ms, year '{Year}'");
        yield return Snap(name, go);
    }

#if UNITY_EDITOR_WIN
    // Exe: מריץ את הבילד בחלון עם "-openingtest" (SmokeTest). ה-exe לוחץ New Game, מצלם ויוצא. סוגר רק את התהליך הזה
    static void Exe()
    {
        string root = Path.GetFullPath(".");
        var info = new System.Diagnostics.ProcessStartInfo(root + "/Builds/Windows/AwakeningAccident.exe",
            $"-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile \"{root}/Logs/player_opening.log\" -openingtest \"{root}/Logs/autopilot\"") { UseShellExecute = false };
        var process = System.Diagnostics.Process.Start(info); double at = EditorApplication.timeSinceStartup;
        Log($"EXE started, id {process.Id}");
        void Tick()
        {
            double t = EditorApplication.timeSinceStartup - at;
            if (!process.HasExited && t < 120) return;
            EditorApplication.update -= Tick;
            if (process.HasExited) Log($"EXE ended by itself after {t:0}s, code {process.ExitCode}");
            else { process.Kill(); Log("EXE did not end, closed"); }
            process.Dispose();
        }
        EditorApplication.update += Tick;
    }
#endif
}
