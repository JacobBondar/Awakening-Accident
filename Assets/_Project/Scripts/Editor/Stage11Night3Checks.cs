using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// בדיקות של לילה 3. נקרא דרך AutopilotBridge ב-Play. עורך בלבד.
public static class Stage11Night3Checks
{
    static void Log(string s) => Debug.Log("[N3] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static NightManager Nm => NightManager.Instance;

    static void Sample(string name, System.Func<bool> tick)
    {
        var go = new GameObject(name);
        Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () => { if (Nm == null || !tick()) Object.Destroy(go); };
    }

    // Views <שם> <x,y,z,yaw,pitch[,fov]> ...: מצלמה במקומות קבועים (יחסית לשער אם מתחיל ב-g, ליעד אם ב-b, לדלת), 4 בשורה
    static void Views(string arg)
    {
        var p = arg.Split(' '); int n = p.Length - 1, cols = Mathf.Min(3, n), rows = (n + cols - 1) / cols; const int W = 640, H = 360;
        var main = Nm.PlayerCamera.GetComponent<Camera>(); Vector3 pos = main.transform.position; Quaternion rot = main.transform.rotation; float fov = main.fieldOfView;
        Vector3 goal = Object.FindFirstObjectByType<GoalTrigger>().transform.position, gate = GameObject.Find("Enlist_GateSign(Clone)").transform.position;
        var tex = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++)
        {
            string s = p[i + 1]; Vector3 o = s[0] == 'g' ? gate : s[0] == 'b' ? goal : Vector3.zero; if (char.IsLetter(s[0])) s = s.Substring(1);
            var v = s.Split(',').Select(F).ToArray();
            main.transform.SetPositionAndRotation(o + new Vector3(v[0], v[1], v[2]), Quaternion.Euler(v[4], v[3], 0f)); main.fieldOfView = v.Length > 5 ? v[5] : 60f;
            Stage11Checks.Render(main, tex, W, H, (i % cols) * W, (rows - 1 - i / cols) * H);
        }
        main.transform.SetPositionAndRotation(pos, rot); main.fieldOfView = fov;
        tex.Apply(); System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        Log($"views {p[0]}; renderers {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}, animators {Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Length}, lights {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length}, fps {1f / Time.smoothDeltaTime:0}, cover {Nm.Level.cover.Count}");
    }

    // Moments <קידומת> <שניות>: צילומי משחק מלאים בנקודות לאורך הדרך, ליד סיור, כשהצל מציץ, ליד האוטובוס ובסוף
    static void Moments(string arg)
    {
        var p = arg.Split(' '); float end = Time.time + F(p[1]), last = -9f, goalAt = -1f; int marks = 0;
        var done = new HashSet<string>(); var cam = Nm.PlayerCamera.GetComponent<Camera>();
        int mask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << Nm.Player.gameObject.layer));
        bool Sees(Vector3 at, float max) { Vector3 v = cam.WorldToViewportPoint(at); return v.z > 0.5f && v.z < max && v.x > 0.1f && v.x < 0.9f && v.y > 0.05f && v.y < 0.95f && !Physics.Linecast(cam.transform.position, at, mask, QueryTriggerInteraction.Ignore); }
        void Shot(string n) { last = Time.time; ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}_{n}.png"); Log($"moment {n} arc {Nm.Level.ArcAt(Nm.Player.position):0}/{Nm.Level.RouteLength:0}"); }
        Sample("N3Moments", () =>
        {
            if (Time.time > end) return false;
            if (!(Nm.Mode is EnlistMode)) { if (done.Add("next") && goalAt > 0f) Log("next night loaded after " + (Time.time - goalAt).ToString("0.0")); return false; }
            if (Nm.Level == null) return true;
            if (Nm.Busy)
            {
                if (done.Contains("bus") && goalAt < 0f) goalAt = Time.time;
                if (goalAt > 0f && Time.time - goalAt > 0.4f && done.Add("pain")) Shot("pain");
                return true;
            }
            if (Time.time - last < 0.4f) return true;
            float k = Nm.Level.ArcAt(Nm.Player.position) / Nm.Level.RouteLength;
            if (k >= marks * 0.12f + 0.01f) { Shot("m" + marks); marks++; return true; }
            if (Nm.Shadow != null && Nm.Shadow.Now == ShadowFigure.State.Watching && !done.Contains("shadow") && Sees(Nm.Shadow.transform.position + Vector3.up * 1.6f, 15f)) { done.Add("shadow"); Shot("shadow"); return true; }
            foreach (var s in SoldierPatrol.All)
                if (!done.Contains("patrol") && Sees(s.transform.position + Vector3.up, 7f)) { done.Add("patrol"); Shot("patrol"); return true; }
            var b = Object.FindFirstObjectByType<ArmyBus>();
            if (b != null && !done.Contains("bus") && Vector3.Distance(b.transform.position, Nm.Player.position) < 6.5f) { done.Add("bus"); Shot("bus"); }
            return true;
        });
    }

    // Feet: גובה כף הרגל הנמוכה של כל דמות ברקע מעל הקרקע (ס"מ), ומי לא Humanoid
    static void Feet()
    {
        var mesh = new Mesh();
        foreach (var g in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Where(a => a != Nm.Controller.Animator && a.GetComponentInParent<ShadowFigure>() == null).GroupBy(a => a.name))
        {
            float lo = 99f, hi = -99f;
            foreach (var a in g)
            {
                float y = 99f;
                foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    r.BakeMesh(mesh, true); var m = r.transform.localToWorldMatrix;
                    foreach (var v in mesh.vertices) y = Mathf.Min(y, m.MultiplyPoint3x4(v).y);
                }
                lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
            }
            Log($"feet {g.Key} x{g.Count()} human {g.All(a => a.isHuman)}: {lo * 100:0.0} to {hi * 100:0.0} cm");
        }
        Object.Destroy(mesh);
    }

    // Camera <שניות>: כמה המצלמה קפצה פנימה בין פריימים
    static void Camera(string sec)
    {
        float end = Time.time + F(sec), last = -1f, worst = 0f, min = 99f; int n = 0; Vector3 at = Vector3.zero;
        Sample("N3Camera", () =>
        {
            if (Nm.Busy || !Nm.IsInputOn) { last = -1f; return Time.time < end; }
            float d = Vector3.Distance(Nm.PlayerCamera.transform.position, Nm.Player.position + Vector3.up * 1.5f);
            if (last > 0f && Mathf.Abs(d - last) > worst) { worst = Mathf.Abs(d - last); at = Nm.Player.position; }
            min = Mathf.Min(min, d); last = d; n++;
            if (Time.time < end) return true;
            Log($"camera {n} frames: biggest change in one frame {worst:0.00} m at {at}, closest {min:0.00} m");
            return false;
        });
    }

    // State: מה שצריך לעמוד ב-Pause ולהתאפס ב-Restart
    static void State() => Log($"night {Nm.CurrentNight + 1} busy {Nm.Busy} paused {Time.timeScale == 0f} t {Time.time:0.00} player {Nm.Player.position} patrols {string.Join(" ", SoldierPatrol.All.Select(s => s.transform.position.ToString("0.00")))} recruits {string.Join(" ", Object.FindObjectsByType<Recruit>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).Select(r => r.Gone ? "gone" : r.Moving ? "moving" : "waiting"))} sun {Nm.Sun.transform.eulerAngles} fps {1f / Time.smoothDeltaTime:0}");
}
