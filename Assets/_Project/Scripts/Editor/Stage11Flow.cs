using System.Linq;
using UnityEngine;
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
}
