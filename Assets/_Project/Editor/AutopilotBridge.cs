using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Editor-only test driver: runs commands from Logs/autopilot/cmd.txt so the game can be tested
// while Unity is in the background. Does nothing unless the file Logs/autopilot/enabled exists.
// Never included in a build (Editor folder).
[InitializeOnLoad]
public static class AutopilotBridge
{
    const string Dir = "Logs/autopilot";
    const string Cmd = Dir + "/cmd.txt", Queue = Dir + "/queue.txt", Out = Dir + "/out.log";
    const string WaitKey = "Autopilot.WaitUntil", KeysKey = "Autopilot.Keys", KeysEndKey = "Autopilot.KeysEnd";

    static bool Enabled => File.Exists(Dir + "/enabled");

    static AutopilotBridge()
    {
        if (!Enabled || AssetDatabase.IsAssetImportWorkerProcess()) return;
        Application.logMessageReceived += OnLog;
        CompilationPipeline.assemblyCompilationFinished += (asm, msgs) =>
        {
            foreach (var m in msgs.Where(m => m.type == CompilerMessageType.Error)) Write("COMPILE-ERROR " + m.message);
        };
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += s =>
        {
            Write("PLAYMODE " + s);
            // leaving Play drops the log hook: subscribe again, never twice
            if (s == PlayModeStateChange.EnteredEditMode || s == PlayModeStateChange.EnteredPlayMode)
            {
                Application.logMessageReceived -= OnLog;
                Application.logMessageReceived += OnLog;
            }
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                Application.runInBackground = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            }
        };
        Write("LOADED");
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        bool bad = type != LogType.Log && type != LogType.Warning;
        Write($"[{type}] {msg}{(bad ? "\n" + stack : "")}");
    }

    static void Write(string s)
    {
        try { File.AppendAllText(Out, $"{DateTime.Now:HH:mm:ss} {s}\n"); } catch (IOException) { }
    }

    static void Tick()
    {
        if (EditorApplication.isPlaying) HoldKeys();
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        try
        {
            if (File.Exists(Cmd))
            {
                File.AppendAllText(Queue, File.ReadAllText(Cmd).TrimEnd() + "\n");
                File.Delete(Cmd);
            }
            if (!File.Exists(Queue)) return;
            if (EditorApplication.timeSinceStartup < SessionState.GetFloat(WaitKey, 0f)) return;
            var lines = File.ReadAllLines(Queue);
            if (lines.Length == 0) { File.Delete(Queue); return; }
            File.WriteAllLines(Queue, lines.Skip(1));
            Run(lines[0].Trim());
        }
        catch (IOException) { }
        catch (Exception e) { Write("CMD-FAILED " + e); }
    }

    static void HoldKeys()
    {
        string keys = SessionState.GetString(KeysKey, "");
        if (keys == "" || Keyboard.current == null) return;
        if (Time.time >= SessionState.GetFloat(KeysEndKey, 0f))
        {
            SessionState.SetString(KeysKey, "");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            return;
        }
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(
            keys.Split('+').Select(k => (Key)Enum.Parse(typeof(Key), k, true)).ToArray()));
    }

    static void Run(string line)
    {
        if (line == "" || line.StartsWith("#")) return;
        Write("> " + line);
        int i = line.IndexOf(' ');
        string op = i < 0 ? line : line.Substring(0, i), arg = i < 0 ? "" : line.Substring(i + 1).Trim();
        switch (op)
        {
            case "refresh": AssetDatabase.Refresh(); break;
            case "play": EditorApplication.isPlaying = true; break;
            case "stop": EditorApplication.isPlaying = false; break;
            case "open": EditorSceneManager.OpenScene(arg); break;
            case "savecopy": EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), arg, true); break;
            case "menu": Write("menu " + EditorApplication.ExecuteMenuItem(arg)); break;
            case "wait": SessionState.SetFloat(WaitKey, (float)(EditorApplication.timeSinceStartup + F(arg))); break;
            case "timescale": Time.timeScale = F(arg); break;
            case "keys": // keys W+LeftShift 2.5  (game seconds)
                var p = arg.Split(' ');
                SessionState.SetFloat(KeysEndKey, Time.time + (p.Length > 1 ? F(p[1]) : 0.1f));
                SessionState.SetString(KeysKey, p[0]);
                break;
            case "shot": ScreenCapture.CaptureScreenshot($"{Dir}/{arg}.png"); break;
            case "camshot": CamShot(arg); break;
            case "call": Call(arg); break;
            case "state":
                Write($"playing {EditorApplication.isPlaying} scene {SceneManager.GetActiveScene().path} dirty {SceneManager.GetActiveScene().isDirty} time {Time.time:0.0} frame {Time.frameCount}");
                break;
            default: Write("UNKNOWN " + op); break;
        }
    }

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    // call Type.Method [single string argument] - static methods of this project's own assemblies only
    static void Call(string arg)
    {
        var p = arg.Split(new[] { ' ' }, 2);
        int dot = p[0].LastIndexOf('.');
        var type = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("Assembly-CSharp"))
            .Select(a => a.GetType(p[0].Substring(0, dot))).FirstOrDefault(t => t != null);
        var m = type?.GetMethod(p[0].Substring(dot + 1), BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (m == null) { Write("NO-METHOD " + p[0]); return; }
        var r = m.Invoke(null, m.GetParameters().Length == 0 ? null : new object[] { p.Length > 1 ? p[1] : "" });
        Write("returned " + r);
    }

    // Renders the main camera to a file (no overlay UI). Works even when the Game view is not repainting.
    static void CamShot(string name)
    {
        var cam = Camera.main;
        if (cam == null) { Write("no camera"); return; }
        var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var old = cam.targetTexture; var active = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        Write("saved " + name);
    }
}
