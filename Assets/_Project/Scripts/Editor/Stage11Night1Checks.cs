using System.Linq;
using System.Reflection;
using UnityEngine;

// בדיקות של לילה 1. נקרא דרך AutopilotBridge ב-Play. עורך בלבד.
public static class Stage11Night1Checks
{
    static void Log(string s) => Debug.Log("[N1] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static NightManager Nm => NightManager.Instance;
    static CrawlMode Mode => (CrawlMode)Nm.Mode;
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    static void Sample(string name, System.Func<bool> tick)
    {
        var go = new GameObject(name);
        go.AddComponent<Stage11Sampler>().Sample = () => { if (Nm == null || !tick()) Object.Destroy(go); };
    }

    // Contact <שניות>: הנקודה הנמוכה של כל יד, ברך וכף רגל בזמן זחילה (ס"מ), וכמה זמן כל אחת ליד הקרקע
    static void Contact(string arg)
    {
        float end = Time.time + F(arg); var anim = Nm.Controller.Animator;
        var smr = anim.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
        var bones = smr.bones; var w = smr.sharedMesh.boneWeights;
        string[] parts = { "Hand.L", "Hand.R", "LowerLeg.L", "LowerLeg.R" };
        var ids = parts.Select(p => Enumerable.Range(0, w.Length).Where(i => bones[w[i].boneIndex0].name == p).ToArray()).ToArray();
        float[] lo = { 9, 9, 9, 9 }; int[] near = new int[4]; int n = 0, none = 0; float all = 9f; var mesh = new Mesh();
        Sample("N1Contact", () =>
        {
            smr.BakeMesh(mesh, true); var v = mesh.vertices; var m = smr.transform.localToWorldMatrix; float g = Nm.Player.position.y; bool any = false;
            for (int k = 0; k < 4; k++)
            {
                float y = ids[k].Min(i => m.MultiplyPoint3x4(v[i]).y) - g; lo[k] = Mathf.Min(lo[k], y);
                if (Mathf.Abs(y) < 0.04f) { near[k]++; any = true; }
            }
            all = Mathf.Min(all, v.Min(p => m.MultiplyPoint3x4(p).y) - g); if (!any) none++;
            n++;
            if (Time.time < end) return true;
            Log($"contact over {n} frames, speed {Nm.PlayerSpeed:0.00}: lowest cm / share of time within 4 cm: " + string.Join(", ", parts.Select((p, k) => $"{p} {lo[k] * 100:0.0}/{near[k] * 100 / n}%")) + $", whole body lowest {all * 100:0.0}, frames with no contact {none}");
            return false;
        });
    }

    static void Info()
    {
        var a = Nm.Controller.Animator;
        Log($"visual {a.transform.parent.name} active {a.gameObject.activeInHierarchy} scale {a.transform.localScale} pos {a.transform.position} human {a.isHuman} scale {a.humanScale} ctrl {a.runtimeAnimatorController}; " + string.Join(" | ", a.GetComponentsInChildren<Renderer>().Select(r => $"{r.name} en {r.enabled} off {r.forceRenderingOff} {r.bounds} mat {r.sharedMaterial.name}")));
        Log("hips " + a.GetBoneTransform(HumanBodyBones.Hips).position + " head " + a.GetBoneTransform(HumanBodyBones.Head).position + " player " + Nm.Player.position);
        foreach (var g in Object.FindFirstObjectByType<GoalTrigger>().GetComponentsInChildren<Animator>()) if (!g.isHuman) Log($"{g.name} NOT HUMAN scale {g.transform.localScale} at {g.transform.localPosition} avatar {g.avatar}"); else Log($"{g.name} scale {g.transform.localScale} at {g.transform.localPosition} hips {g.GetBoneTransform(HumanBodyBones.Hips).position.y:0.00} feet {g.GetBoneTransform(HumanBodyBones.LeftFoot).position.y:0.00} head {g.GetBoneTransform(HumanBodyBones.Head).position.y:0.00}");
    }

    // Look3 <שם>: התינוק מאחור, מהצד ומלפנים, באור של המשחק
    static void Look3(string name)
    {
        var main = Nm.PlayerCamera.GetComponent<Camera>(); var p = Nm.Player; Vector3 pos = main.transform.position; Quaternion rot = main.transform.rotation; float fov = main.fieldOfView;
        var tex = new Texture2D(1500, 420, TextureFormat.RGB24, false); int i = 0;
        foreach (float yaw in new[] { 180f, 90f, 25f })
        {
            Vector3 at = p.position + p.forward * 0.08f + Vector3.up * 0.22f;
            main.transform.position = at + p.rotation * Quaternion.Euler(-14f, yaw, 0f) * Vector3.forward * 1.15f; main.transform.LookAt(at); main.fieldOfView = 42f;
            Stage11Checks.Render(main, tex, 500, 420, 500 * i++, 0);
        }
        main.transform.SetPositionAndRotation(pos, rot); main.fieldOfView = fov;
        tex.Apply(); System.IO.File.WriteAllBytes($"Logs/autopilot/{name}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        Log("look3 " + name);
    }

    // Watch <שניות>: שינויי מצב של העכביש, והמרווח של הליצן כשעומדים וכשזזים
    static void Watch(string arg)
    {
        float end = Time.time + F(arg), next = 0f; var s = Mode.Spider; var last = s.Now; float since = Time.time, minD = 99f, chase = 0f, longest = 0f, minClown = 99f;
        Sample("N1Watch", () =>
        {
            if (!(Nm.Mode is CrawlMode) || s == null) return false;
            float d = Flat(s.transform.position - Nm.Player.position).magnitude; minD = Mathf.Min(minD, d);
            if (Mode.Clown.Visible) minClown = Mathf.Min(minClown, Flat(Mode.Clown.transform.position - Nm.Player.position).magnitude);
            chase = s.Now == SpiderBrain.State.GoToLastSeen ? chase + Time.deltaTime : 0f; longest = Mathf.Max(longest, chase);
            if (s.Now != last) { if (last != SpiderBrain.State.Idle && last != SpiderBrain.State.Travel || s.Now == SpiderBrain.State.Alert) Log($"t={Time.time:0.0} spider {last}>{s.Now} after {Time.time - since:0.0}s, {d:0.0} m from the baby"); last = s.Now; since = Time.time; }
            if (Time.time > next) { next = Time.time + 2.5f; Log($"t={Time.time:0.0} baby speed {Nm.PlayerSpeed:0.00} clown gap {Mode.Clown.Gap:0.0} visible {Mode.Clown.Visible} distance {Flat(Mode.Clown.transform.position - Nm.Player.position).magnitude:0.0}"); }
            if (Time.time < end) return true;
            Log($"spider spotted {s.Spotted} gave up {s.GaveUp}, longest chase {longest:0.0}s, closest {minD:0.0} m; clown closest {minClown:0.00} m, colliders {Mode.Clown.GetComponentsInChildren<Collider>().Length}");
            return false;
        });
    }

    // Moments <קידומת> <שניות>: מצלם את המסך פעם אחת כשרואים היטב את העכביש, הצל, בור וההורים
    static void Moments(string arg)
    {
        var p = arg.Split(' '); float end = Time.time + F(p[1]); var done = new System.Collections.Generic.HashSet<string>(); float last = -9f;
        var cam = Nm.PlayerCamera.GetComponent<Camera>(); int mask = ~((1 << LayerMask.NameToLayer("Ignore Raycast")) | (1 << Nm.Player.gameObject.layer));
        bool Sees(Vector3 at, float max) { Vector3 v = cam.WorldToViewportPoint(at); return v.z > 0.5f && v.z < max && v.x > 0.12f && v.x < 0.88f && v.y > 0.1f && v.y < 0.95f && !Physics.Linecast(cam.transform.position, at, mask, QueryTriggerInteraction.Ignore); }
        Sample("N1Moments", () =>
        {
            if (Time.time > end || !(Nm.Mode is CrawlMode)) return false;
            if (Nm.Busy || Time.time - last < 0.5f) return true;
            void Try(string n, bool ok) { if (!ok || Time.time - last < 0.5f || !done.Add(n)) return; last = Time.time; ScreenCapture.CaptureScreenshot($"Logs/autopilot/{p[0]}_{n}.png"); Log("moment " + n); }
            Try("spiderNear", Sees(Mode.Spider.transform.position + Vector3.up * 0.4f, 5f));
            Try("spiderFar", Sees(Mode.Spider.transform.position + Vector3.up * 0.4f, 9f));
            if (Nm.Shadow != null && Nm.Shadow.Now == ShadowFigure.State.Watching) Try("shadow", Sees(Nm.Shadow.transform.position + Vector3.up * 1.5f, 8.5f));
            foreach (var k in Object.FindObjectsByType<KillZone>(FindObjectsSortMode.None)) if (k.name == "Hole") Try("hole", Sees(Flat(k.transform.position) + Vector3.up * 0.1f, 4.5f));
            Try("clown", Mode.Clown.Visible && Sees(Mode.Clown.transform.position + Vector3.up * 1.4f, 9f));
            Vector3 goal = Object.FindFirstObjectByType<GoalTrigger>().transform.position;
            Try("parentsFar", Sees(goal + Vector3.up * 1.4f, 11f)); Try("parentsNear", Sees(goal + Vector3.up * 1.4f, 4.6f));
            return true;
        });
    }

    // EndShot <שם>: צילום של כל שלב בסוף הלילה הבא (0.3, 0.6 שנ' אחרי היעד) ובמוות הבא
    static void EndShot(string name)
    {
        float t0 = -1f; int k = 0;
        Sample("N1End", () =>
        {
            if (!(Nm.Mode is CrawlMode)) return false;
            if (!Nm.Busy) { t0 = -1f; return true; }
            if (t0 < 0f) t0 = Time.time;
            if (k < 2 && Time.time - t0 > 0.35f + k * 0.3f) { ScreenCapture.CaptureScreenshot($"Logs/autopilot/{name}{k}.png"); k++; }
            return k < 2;
        });
    }

    static readonly FieldInfo Yaw = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);
    // LookAt spider|clown|goal: מסובב את המצלמה אליו (כמו עכבר)
    static void LookAt(string who)
    {
        Vector3 at = who == "spider" ? Mode.Spider.transform.position : who == "clown" ? Mode.Clown.transform.position : Object.FindFirstObjectByType<GoalTrigger>().transform.position;
        Yaw.SetValue(Nm.PlayerCamera, Quaternion.LookRotation(Flat(at - Nm.Player.position)).eulerAngles.y);
    }

    // מפה מלמעלה: רק לבדיקה של הפריסה
    static void Top(string name)
    {
        var main = Nm.PlayerCamera.GetComponent<Camera>(); Vector3 pos = main.transform.position; Quaternion rot = main.transform.rotation; float fov = main.fieldOfView; float fog = RenderSettings.fogDensity; RenderSettings.fogDensity = 0f;
        var g = Nm.Level.grids[0]; Vector3 c = g.World(new Vector2Int(g.walk.GetLength(0) / 2, g.walk.GetLength(1) / 2));
        main.transform.position = c + Vector3.up * 42f; main.transform.rotation = Quaternion.Euler(90f, 90f, 0f); main.fieldOfView = 40f;
        var tex = new Texture2D(700, 520, TextureFormat.RGB24, false); Stage11Checks.Render(main, tex, 700, 520, 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes($"Logs/autopilot/{name}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        main.transform.SetPositionAndRotation(pos, rot); main.fieldOfView = fov; RenderSettings.fogDensity = fog;
        Log($"path cells {Nm.Level.route.Count - 1}, cover {Nm.Level.cover.Count}, lights {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length}, renderers {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}, fps {1f / Time.smoothDeltaTime:0}");
    }
}
