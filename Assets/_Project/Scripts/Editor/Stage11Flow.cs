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
}
