using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// בדיקות הסיום (סעיף 9 במפרט), דרך AutopilotBridge ("call Stage11Finish.X arg"). עורך בלבד. הכול במקשים אמיתיים.
public static class Stage11Finish
{
    static void Log(string s) => Debug.Log("[FINISH] " + s);
    static NightManager Nm => NightManager.Instance;
    static void Call(System.Type t, string name, string arg) => t.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { arg });
    static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
    static bool Alive(string name) => GameObject.Find(name) != null;

    static GameObject Runner(string name, System.Action tick)
    {
        var go = new GameObject(name); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = tick;
        return go;
    }

    // Full <מהירות ללילות 2-6>: מהתפריט, Enter על New Game, כל הלילות, הסוף, וחזרה לתפריט. לילות 1 ו-7 והסוף במהירות רגילה
    static void Full(string arg)
    {
        float fast = float.Parse(arg), began = Time.realtimeSinceStartup, at = began, t0 = 0f; int night = -1, step = 0; bool started = false; GameObject go = null;
        Log($"FULL from {SceneManager.GetActiveScene().name}, selected {UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name}");
        go = Runner("Stage11Full", () =>
        {
            float now = Time.realtimeSinceStartup;
            if (now - began > 1500f) { Log("FULL TIMEOUT"); Object.Destroy(go); return; }
            if (step == 0) { if (now - at > 1f) { Keys(Key.Enter); step = 1; at = now; } return; }
            if (step == 1) { if (now - at > 0.15f) { Keys(); step = 2; } return; }
            if (Nm == null)
            {
                if (night < 0) return;
                Log($"FULL DONE: back in {SceneManager.GetActiveScene().name} after {now - began:0}s, save {SaveSystem.HasSave}"); Object.Destroy(go); return;
            }
            if (Nm.CurrentNight != night)
            {
                if (night >= 0) Log($"FULL night {night + 1} finished, {Time.time - t0:0.0} game s with the intro");
                night = Nm.CurrentNight; started = false; t0 = Time.time;
            }
            if (Time.timeScale > 0f) Time.timeScale = night == 0 || night == 6 ? 1f : fast;
            if (started) return;
            if (night == 6) { if (Nm.Mode is DriveMode) { started = true; Call(typeof(Stage11Drive), "Play", "400 drive none watch"); } return; }
            if (Nm.Busy) return;
            started = true; Call(typeof(Stage11AutoPlayer), "Play", "200");
        });
    }

    // Drives "<seed ראשון> <כמה> <מהירות>": ליל 7 עד הסוף, כמה seeds ברצף
    static void Drives(string arg)
    {
        var p = arg.Split(' '); int seed = int.Parse(p[0]), left = int.Parse(p[1]); float speed = float.Parse(p[2]), at = 0f; bool ran = false, sent = false; GameObject go = null;
        go = Runner("Stage11Drives", () =>
        {
            if (Time.timeScale > 0f && ran) Time.timeScale = speed;
            float now = Time.realtimeSinceStartup;
            if (now < at) return;
            if (ran && !sent) { if (Nm != null && Nm.Mode is DriveMode) { sent = true; Call(typeof(Stage11Drive), "Play", "150 drive none"); } return; }
            if (ran && Alive("Stage11Drive")) return;
            if (ran && left == 0) { NightManager.TestSeed = null; Time.timeScale = 1f; Log("DRIVES finished"); Object.Destroy(go); return; }
            ran = true; sent = false; left--; Log($"drive seed {seed}"); NightManager.TestSeed = seed++; GameSession.LoadGame(6); at = now + 2f;
        });
    }

    // Menus <לילה ראשון> <אחרון>: בכל לילה: Esc, Main Menu, Continue, Pause (קפוא?), Resume, Restart Night. בחיצים וב-Enter
    static void Menus(string arg)
    {
        var p = arg.Split(' '); int night = int.Parse(p[0]), last = int.Parse(p[1]), step = 0; float at = 0f, frozen = 0f; string line = ""; GameObject go = null;
        var press = new Queue<Key>(); float keyAt = 0f; bool down = false; Vector3 pos = Vector3.zero;
        void Press(params Key[] keys) { foreach (var k in keys) press.Enqueue(k); }
        bool Ready() => Nm != null && Nm.Level != null && Nm.CurrentNight == night && (!Nm.Busy || Nm.Mode is DriveMode d && d.Now.StartsWith("vignette"));
        go = Runner("Stage11Menus", () =>
        {
            float now = Time.realtimeSinceStartup;
            if (down) { if (now - keyAt > 0.12f) { Keys(); down = false; keyAt = now; } return; }
            if (press.Count > 0) { if (now - keyAt > 0.3f) { Keys(press.Dequeue()); down = true; keyAt = now; } return; }
            if (now - at < 0.6f) return;
            if (step > 0 && now - at > 40f) { Log($"MENUS STUCK night {night + 1} step {step} {line}"); Object.Destroy(go); return; }
            void Next(int s) { step = s; at = now; }
            switch (step)
            {
                case 0: if (night > last) { Log("MENUS finished"); Object.Destroy(go); return; } line = $"night {night + 1}:"; Call(typeof(Stage11Checks), "LoadNight", night.ToString()); Next(1); break;
                case 1: if (!Ready()) return; Press(Key.Escape, Key.DownArrow, Key.DownArrow, Key.Enter); Next(2); break;
                case 2: if (Nm != null) return; line += $" menu, saved {SaveSystem.SavedNight}/{SaveSystem.SavedYear}, selected {UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name};"; Press(Key.DownArrow, Key.Enter); Next(3); break;
                case 3: if (!Ready()) return; line += $" Continue starts night {Nm.CurrentNight + 1};"; Press(Key.Escape); Next(4); break;
                case 4: frozen = Time.time; pos = Nm.PlayerCamera.transform.position; line += PauseMenu.IsPaused ? " paused" : " NOT PAUSED"; Next(5); break;
                case 5: if (now - at < 1.2f) return; line += Time.time == frozen && pos == Nm.PlayerCamera.transform.position ? " and frozen," : " BUT MOVING,"; Press(Key.Escape); Next(6); break;
                case 6: line += !PauseMenu.IsPaused && Time.time > frozen && (Nm.IsInputOn || night == 6) ? " resumed;" : " NOT RESUMED;"; Press(Key.Escape, Key.DownArrow, Key.Enter); Next(7); break;
                case 7: if (PauseMenu.IsPaused || !Ready() || Time.timeSinceLevelLoad > now - at + 1f) return; line += $" Restart starts night {Nm.CurrentNight + 1}, collected {(Nm.Mode is CollectMode c ? c.Collected : 0)}, timeScale {Time.timeScale}"; Log("MENUS " + line); night++; Next(0); break;
            }
        });
    }

    // Prefs: איפה שומרים, גם בעורך וגם ב-exe, ומה יש שם עכשיו
    static void Prefs()
    {
#if UNITY_EDITOR_WIN
        foreach (var path in new[] { $@"Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}", $@"Software\{PlayerSettings.companyName}\{PlayerSettings.productName}" })
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(path);
            string s = "";
            if (key != null) foreach (var n in key.GetValueNames()) if (n.StartsWith("AA_")) { var v = key.GetValue(n); s += $" {n}={(v is byte[] b ? System.Text.Encoding.UTF8.GetString(b).TrimEnd('\0') : v)}"; }
            Log($"PREFS HKCU\\{path}:{(key == null ? " (no key)" : s == "" ? " (no save)" : s)}");
        }
#endif
        Log($"PREFS in this editor: {SaveSystem.HasSave} {SaveSystem.SavedNight} {SaveSystem.SavedYear}");
    }

    static void Reload() => EditorUtility.RequestScriptReload(); // אחרי מחיקת Logs/autopilot/enabled: מכבה את ה-Bridge

    // Save "<לילה 0-6> <שנה>": השמירה של העורך
    static void Save(string arg) { var p = arg.Split(' '); SaveSystem.Save(int.Parse(p[0]), p[1]); Prefs(); }

#if UNITY_EDITOR_WIN
    static string PlayerKey => $@"Software\{PlayerSettings.companyName}\{PlayerSettings.productName}";
    static string Hashed(string name) { uint h = 5381; foreach (char c in name) h = h * 33 ^ c; return $"{name}_h{h}"; } // השם שיוניטי נותן לערך ב-registry

    // PlayerSave "<לילה 0-6> <שנה>" או "clear": השמירה של ה-exe (מפתח אחר משל העורך)
    static void PlayerSave(string arg)
    {
        using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(PlayerKey))
        {
            if (arg == "clear") { key.DeleteValue(Hashed("AA_LastNight"), false); key.DeleteValue(Hashed("AA_LastYear"), false); }
            else
            {
                int i = arg.IndexOf(' ');
                key.SetValue(Hashed("AA_LastNight"), int.Parse(arg.Substring(0, i)), Microsoft.Win32.RegistryValueKind.DWord);
                key.SetValue(Hashed("AA_LastYear"), System.Text.Encoding.UTF8.GetBytes(arg.Substring(i + 1) + "\0"), Microsoft.Win32.RegistryValueKind.Binary);
            }
        }
        Prefs();
    }

    // Exe <שם> [normal]: מריץ את הבילד בחלון קטן. עם normal: בדיוק כמו שחקן, ונסגר אחרי 25 שנ'. סוגר רק את התהליך הזה
    static void Exe(string arg)
    {
        var p = arg.Split(' '); string root = System.IO.Path.GetFullPath("."), log = $"{root}/Logs/player_{p[0]}.log", png = $"{root}/Logs/autopilot/exe_{p[0]}.png";
        var info = new System.Diagnostics.ProcessStartInfo(root + "/Builds/Windows/AwakeningAccident.exe", $"-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile \"{log}\"" + (p.Length > 1 ? "" : $" -smoketest 20 \"{png}\"")) { UseShellExecute = false };
        var process = System.Diagnostics.Process.Start(info); double at = EditorApplication.timeSinceStartup;
        Log($"EXE {p[0]} started, id {process.Id}");
        void Tick()
        {
            double t = EditorApplication.timeSinceStartup - at;
            if (!process.HasExited && t < (p.Length > 1 ? 25 : 60)) return;
            EditorApplication.update -= Tick;
            if (process.HasExited) Log($"EXE {p[0]} ended by itself after {t:0}s, code {process.ExitCode}");
            else { process.CloseMainWindow(); if (!process.WaitForExit(4000)) process.Kill(); Log($"EXE {p[0]} still running after {t:0}s, closed by handle"); }
            process.Dispose();
        }
        EditorApplication.update += Tick;
    }
#endif
}
