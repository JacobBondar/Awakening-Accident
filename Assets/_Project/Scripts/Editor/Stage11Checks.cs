using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// בדיקות מספריות לשלב 11, נקראות דרך AutopilotBridge ("call Stage11Checks.X arg"). עורך בלבד.
public static class Stage11Checks
{
    static void Log(string s) => Debug.Log("[CHECK] " + s);
    static NightManager Nm => NightManager.Instance;
    static Transform Player => Nm.Player;
    static ThirdPersonController Tpc => Player.GetComponent<ThirdPersonController>();
    static void Done(string token) => Debug.Log(token);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static object Get(object o, string field) =>
        o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
    static NightProfile[] Nights => (NightProfile[])Get(Nm, "nights");
    static NightProfile Night => Nights[Nm.CurrentNight];

    // טוען לילה לפי אינדקס באמצע Play
    static void LoadNight(string i)
    {
        Nm.StopAllCoroutines();
        var m = typeof(NightManager).GetMethod("LoadNight", BindingFlags.Instance | BindingFlags.NonPublic);
        Nm.StartCoroutine((IEnumerator)m.Invoke(Nm, new object[] { int.Parse(i) }));
    }

    static void Teleport(Vector3 pos, Vector3 look)
    {
        var cc = Player.GetComponent<CharacterController>();
        cc.enabled = false;
        look.y = 0f;
        Player.SetPositionAndRotation(pos, look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : Player.rotation);
        cc.enabled = true;
        Nm.PlayerCamera.SnapBehind(Player);
    }

    // מעמיד את השחקן בתחילת הקטע הישר הארוך ביותר במסלול, ומרחיק את הסכנות
    static void Straight()
    {
        foreach (var h in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None)) h.gameObject.SetActive(false);
        var info = Object.FindFirstObjectByType<LevelInfo>();
        if (info == null || info.route.Count < 2) return;
        int best = 0, bestLen = 0;
        for (int i = 0; i < info.route.Count - 2; i++)
        {
            int n = 0;
            Vector3 d = info.route[i + 1] - info.route[i];
            while (i + n + 1 < info.route.Count - 1 && (info.route[i + n + 1] - info.route[i + n] - d).sqrMagnitude < 0.01f) n++;
            if (n > bestLen) { bestLen = n; best = i; }
        }
        Teleport(info.route[best], info.route[best + 1] - info.route[best]);
        Log($"straight of {bestLen} cells");
    }

    // yaw pitch
    static void Look(string arg)
    {
        var p = arg.Split(' ');
        var cam = Nm.PlayerCamera;
        typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(cam, Player.eulerAngles.y + F(p[0]));
        if (p.Length > 1) typeof(ThirdPersonCamera).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(cam, F(p[1]));
    }

    static readonly Mesh baked = new Mesh();
    static readonly List<Vector3> verts = new List<Vector3>();

    // גובה הקודקוד הנמוך ביותר של הדמות בעולם
    static float Lowest(Animator anim)
    {
        float min = float.MaxValue;
        foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.BakeMesh(baked, true);
            baked.GetVertices(verts);
            var m = r.transform.localToWorldMatrix;
            foreach (var v in verts)
            {
                float y = m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13;
                if (y < min) min = y;
            }
        }
        return min;
    }

    static float GroundY()
    {
        int mask = ~(1 << 2);
        return Physics.Raycast(Player.position + Vector3.up * 0.5f, Vector3.down, out var h, 20f, mask, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    }

    // Track <label> <seconds>: שורת סיכום אחת - רגליים, קפיצה, מצלמה
    static void Track(string arg)
    {
        var p = arg.Split(' ');
        string label = p[0];
        float end = Time.time + F(p[1]);
        var tpc = Tpc; var anim = tpc.Animator; var cam = Nm.PlayerCamera;
        var cc = Player.GetComponent<CharacterController>();
        var distField = typeof(ThirdPersonCamera).GetField("currentDistance", BindingFlags.Instance | BindingFlags.NonPublic);
        float h = Night.characterHeight;
        var soles = new List<float>(); var roots = new List<float>();
        float side = 0f, yaw = 0f, sideSum = 0f; int n = 0;
        float lastDist = (float)distField.GetValue(cam), maxD = 0f, minDist = 99f, maxDist = 0f; int inside = 0;
        Vector3 lastCam = cam.transform.position, lastPl = Player.position; float maxCam = 0f;
        int entries = 0, takeoffs = 0; bool wasJump = false, wasAir = false;
        float tTake = -1f, tLand = -1f; var evt = new List<string>(); int groundedJumpFrames = 0, takeFrame = 0;
        Vector3 startPos = Player.position;

        var go = new GameObject("Stage11Sampler");
        var s = go.AddComponent<Stage11Sampler>();
        s.Sample = () =>
        {
            if (anim == null || Time.time >= end)
            {
                soles.Sort();
                string S(int pct) => soles.Count == 0 ? "-" : (soles[Mathf.Clamp(soles.Count * pct / 100, 0, soles.Count - 1)] * 100f).ToString("0.0");
                Log($"{label} night {Nm.CurrentNight + 1} frames {n} moved {Vector3.Distance(startPos, Player.position):0.0}m | rootGap {roots.Average() * 100f:0.0}cm | " +
                    $"sole cm min {S(0)} p10 {S(10)} med {S(50)} max {S(100)} | ankleSide/h max {side:0.000} avg {sideSum / Mathf.Max(1, n):0.000} footYaw {yaw:0} | " +
                    $"cam dist {minDist:0.00}-{maxDist:0.00} maxDelta {maxD:0.000} camMove-playerMove {maxCam:0.000} inside {inside} | " +
                    $"jumps {takeoffs} entries {entries} groundedInJump {groundedJumpFrames} {string.Join(" ", evt.Take(24))}");
                Object.Destroy(go);
                return;
            }
            n++;
            float ground = GroundY();
            bool air = Player.position.y - ground > 0.12f;
            roots.Add(Player.position.y - ground);
            soles.Add(Lowest(anim) - Player.position.y + (air ? 0f : Player.position.y - ground));

            if (label.StartsWith("arc") && tpc.Airborne && takeoffs < 2 && n % 4 == 0)
                evt.Add($"[{(Player.position.y - ground) * 100f:0}:{(Lowest(anim) - Player.position.y) * 100f:0}:{(anim.GetBoneTransform(HumanBodyBones.Hips).position.y - Player.position.y) * 100f:0}]");
            if (anim.isHuman)
                foreach (var (hip, foot, toe) in new[] {
                    (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes),
                    (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes) })
                {
                    Transform a = anim.GetBoneTransform(hip), b = anim.GetBoneTransform(foot), c = anim.GetBoneTransform(toe);
                    if (a == null || b == null) continue;
                    float off = Mathf.Abs(Vector3.Dot(b.position - a.position, Player.right)) / h;
                    side = Mathf.Max(side, off); sideSum += off / 2f;
                    if (c == null) continue;
                    Vector3 d = c.position - b.position; float len = d.magnitude; d.y = 0f;
                    // רק רגל קרובה לקרקע: ברגל שמונפת אחורה האצבעות פונות אחורה באופן טבעי
                    if (d.magnitude > len * 0.6f && b.position.y - Player.position.y < 0.12f * h) yaw = Mathf.Max(yaw, Vector3.Angle(d, Player.forward));
                }

            float dist = (float)distField.GetValue(cam);
            maxD = Mathf.Max(maxD, Mathf.Abs(dist - lastDist)); lastDist = dist;
            minDist = Mathf.Min(minDist, dist); maxDist = Mathf.Max(maxDist, dist);
            maxCam = Mathf.Max(maxCam, ((cam.transform.position - lastCam) - (Player.position - lastPl)).magnitude);
            lastCam = cam.transform.position; lastPl = Player.position;
            if (Physics.CheckSphere(cam.transform.position, 0.05f, ~(1 << 2), QueryTriggerInteraction.Ignore)) inside++;

            var st = anim.GetCurrentAnimatorStateInfo(0);
            bool inTr = anim.IsInTransition(0);
            bool jump = inTr ? anim.GetNextAnimatorStateInfo(0).IsName("Jump") : st.IsName("Jump");
            if (air && !wasAir) { takeoffs++; tTake = Time.time; takeFrame = Time.frameCount; }
            if (!air && wasAir) { tLand = Time.time; evt.Add($"air{tLand - tTake:0.00}"); }
            if (jump && !wasJump) { entries++; evt.Add($"in@{(air ? Time.time - tTake : -1f):0.00}"); }
            if (!jump && wasJump) evt.Add($"out@{(air ? "AIR" : (Time.time - tLand).ToString("0.00"))}");
            if (jump && !air && tLand > 0f && Time.time - tLand > 0.15f) groundedJumpFrames++;
            wasJump = jump; wasAir = air;
        };
    }

    // Strip <name> <frames> <interval> <yaw,yaw..> [zoom]: רצועת תמונות של השחקן מכמה כיוונים, בקובץ אחד
    static void Strip(string arg)
    {
        var p = arg.Split(' ');
        int count = int.Parse(p[1]); float interval = F(p[2]);
        float[] yaws = p[3].Split(',').Select(F).ToArray();
        float zoom = p.Length > 4 ? F(p[4]) : 1f;
        const int W = 240, H = 320;
        var tex = new Texture2D(W * count, H * yaws.Length, TextureFormat.RGB24, false);
        float h = Night.characterHeight, next = Time.time; int k = 0;
        var go = new GameObject("Stage11Strip");
        var cam = go.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 25f / zoom;
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Time.time < next) return;
            next = Time.time + interval;
            for (int v = 0; v < yaws.Length; v++)
            {
                Vector3 dir = Quaternion.Euler(0, Player.eulerAngles.y + yaws[v], 0) * Vector3.forward;
                float d = h * 3f;
                Vector3 mid = Player.position + Vector3.up * h * 0.52f;
                cam.nearClipPlane = d - h * 0.9f;
                go.transform.SetPositionAndRotation(mid - dir * d + Vector3.up * h * 0.15f, Quaternion.LookRotation(dir * d - Vector3.up * h * 0.15f));
                Render(cam, tex, W, H, k * W, (yaws.Length - 1 - v) * H);
            }
            if (++k < count) return;
            tex.Apply();
            System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG());
            Object.Destroy(tex); Object.Destroy(go);
            Log("strip " + p[0]);
        };
    }

    internal static void Render(Camera cam, Texture2D into, int w, int h, int x, int y)
    {
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        var active = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        RenderTexture.active = rt;
        into.ReadPixels(new Rect(0, 0, w, h), x, y);
        RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
    }

    // מודד בקליפ הקפיצה את גובה האגן וכפות הרגליים לאורך הזמן (מחוץ ל-Play)
    static void JumpClip(string step)
    {
        var clip = Stage11AnimBuilder.Clip("Jump");
        var go = (GameObject)Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Mixamo/Characters/Kid_Timmy.fbx"));
        var a = go.GetComponent<Animator>();
        var sb = new System.Text.StringBuilder($"fps {clip.frameRate} len {clip.length:0.00} ");
        for (int f = 0; f <= Mathf.RoundToInt(clip.length * clip.frameRate); f += int.Parse(step))
        {
            clip.SampleAnimation(go, f / clip.frameRate);
            float l = a.GetBoneTransform(HumanBodyBones.LeftToes).position.y, r = a.GetBoneTransform(HumanBodyBones.RightToes).position.y;
            sb.Append($"{f}:{a.GetBoneTransform(HumanBodyBones.Hips).position.y:0.00}/{l:0.00}/{r:0.00} ");
        }
        Object.DestroyImmediate(go);
        Log(sb.ToString());
    }
}
