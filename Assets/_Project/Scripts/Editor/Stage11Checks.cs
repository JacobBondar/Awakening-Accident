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
            if (Mathf.Abs(dist - lastDist) > 0.3f && label == "hug") evt.Add($"{lastDist:0.0}>{dist:0.0}@{Player.position.x:0.0},{Player.position.z:0.0}y{cam.transform.eulerAngles.y:0}");
            maxD = Mathf.Max(maxD, Mathf.Abs(dist - lastDist)); lastDist = dist;
            minDist = Mathf.Min(minDist, dist); maxDist = Mathf.Max(maxDist, dist);
            maxCam = Mathf.Max(maxCam, ((cam.transform.position - lastCam) - (Player.position - lastPl)).magnitude);
            lastCam = cam.transform.position; lastPl = Player.position;
            if (Physics.CheckSphere(cam.transform.position, 0.05f, ~((1 << 2) | (1 << LayerMask.NameToLayer("LevelProps"))), QueryTriggerInteraction.Ignore)) inside++;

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

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Kits()
    {
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:TileKit"))
        {
            var kit = UnityEditor.AssetDatabase.LoadAssetAtPath<TileKit>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            Log($"{kit.name} cell {kit.cellSize}: " + string.Join(", ", kit.blockers.Select(b =>
            {
                var go = Object.Instantiate(b); var s = BoundsOf(go);
                string t = $"{b.name} {s.size.x:0.0}x{s.size.y:0.0}x{s.size.z:0.0} c({s.center.x:0.0},{s.center.z:0.0}) col{go.GetComponentsInChildren<Collider>().Length}";
                Object.DestroyImmediate(go); return t;
            })));
        }
    }

    const int VisLayer = 31;

    // מוסיף זמנית MeshCollider לכל מה שנראה בשלב (שכבה 31), כדי למדוד מרחק מהמשטח הנראה
    static List<GameObject> VisibleColliders(Transform level)
    {
        var list = new List<GameObject>();
        foreach (var mf in level.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.name == "Ground" || mf.name == "Ceiling" || mf.GetComponentInParent<Hazard>() || mf.GetComponentInParent<GoalTrigger>()) continue;
            var go = new GameObject("vis") { layer = VisLayer };
            go.transform.SetParent(mf.transform, false);
            go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            list.Add(go);
        }
        for (int l = 0; l < 31; l++) Physics.IgnoreLayerCollision(VisLayer, l, true);
        Physics.SyncTransforms();
        return list;
    }

    // הולך עם הקפסולה האמיתית אל כל דופן של משבצת רצפה, ומודד כמה אוויר נשאר עד המשטח הנראה
    static void Approach(string arg)
    {
        var night = Night; var info = Object.FindFirstObjectByType<LevelInfo>();
        var lvl = LevelGenerator.Generate(night.seed, night.generator, out _);
        float s = night.tileKit.cellSize;
        var cc = Player.GetComponent<CharacterController>();
        foreach (var hz in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None)) hz.gameObject.SetActive(false);
        var vis = VisibleColliders(info.transform);
        var gaps = new List<float>(); int open = 0; string worst = "";
        Vector3 home = Player.position; Quaternion homeRot = Player.rotation;
        for (int x = 0; x < lvl.width; x++)
        for (int y = 0; y < lvl.height; y++)
        {
            if (lvl.grid[x, y] != Tile.Floor) continue;
            foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
            {
                int nx = x + d.x, ny = y + d.y;
                bool inside = nx >= 0 && ny >= 0 && nx < lvl.width && ny < lvl.height;
                if (inside && lvl.grid[nx, ny] == Tile.Floor) continue;
                Vector3 dir = new Vector3(d.x, 0, d.y), side = new Vector3(d.y, 0, d.x);
                foreach (float o in new[] { -0.25f, 0f, 0.25f })
                {
                    cc.enabled = false;
                    Player.position = info.transform.TransformPoint(new Vector3(x * s, 0, y * s)) + side * o * s;
                    cc.enabled = true;
                    Vector3 last = Player.position;
                    for (int k = 0; k < 400; k++)
                    {
                        cc.Move(dir * 0.05f + Vector3.down * 0.02f);
                        if (Vector3.Dot(Player.position - last, dir) < 0.002f) break;
                        last = Player.position;
                    }
                    float gap = 9f;
                    for (float hy = 0.1f; hy < 1f; hy += 0.1f)
                        foreach (float w in new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f })
                        {
                            Vector3 from = Player.position + Vector3.up * hy * cc.height + side * w * cc.radius;
                            float reach = cc.radius * Mathf.Sqrt(1f - w * w);
                            if (Physics.Raycast(from, dir, out var hit, 9f, 1 << VisLayer)) gap = Mathf.Min(gap, hit.distance - reach);
                        }
                    if (gap > 8.9f) open++;
                    gaps.Add(gap);
                    if (gap > 0.35f && gap < 8.9f) { worst += $" {gap:0.00}@{nx},{ny}<{x},{y}:{o * s:0.0} at {Player.position.x:0.0},{Player.position.z:0.0} by " +
                        string.Join("+", Physics.OverlapCapsule(Player.position + Vector3.up * (cc.radius + 0.05f) + dir * 0.1f, Player.position + Vector3.up * cc.height + dir * 0.1f, cc.radius, ~((1 << VisLayer) | (1 << Player.gameObject.layer)) | 1).Where(k => k != cc).Select(k => k.name)); }
                }
            }
        }
        foreach (var v in vis) Object.DestroyImmediate(v);
        cc.enabled = false; Player.SetPositionAndRotation(home, homeRot); cc.enabled = true;
        gaps.Sort();
        Log($"approach night {Nm.CurrentNight + 1}: {gaps.Count} walks, air gap median {gaps[gaps.Count / 2]:0.00} p90 {gaps[gaps.Count * 9 / 10]:0.00} max {gaps.Last():0.00} m, >0.1: {gaps.Count(g => g > 0.1f)}, >0.5: {gaps.Count(g => g > 0.5f)}, nothing visible: {open}, worst {worst}");
    }

    // מילוי שטח עם הקפסולה האמיתית: לאן אפשר להגיע, והאם אפשר לעקוף סכנה
    static void Flood()
    {
        var night = Night; var info = Object.FindFirstObjectByType<LevelInfo>();
        var lvl = LevelGenerator.Generate(night.seed, night.generator, out _);
        float s = night.tileKit.cellSize; const float R = 0.2f;
        var cc = Player.GetComponent<CharacterController>();
        int mask = ~((1 << 2) | (1 << Player.gameObject.layer) | (1 << VisLayer)) | 1;
        int W = Mathf.CeilToInt((lvl.width + 4) * s / R), H = Mathf.CeilToInt((lvl.height + 4) * s / R);
        cc.enabled = false;
        var free = new bool[W, H];
        Vector3 P(int i, int j) => new Vector3(i * R - 2.5f * s, 0, j * R - 2.5f * s);
        Vector2Int CellOf(Vector3 v) => new Vector2Int(Mathf.RoundToInt(v.x / s), Mathf.RoundToInt(v.z / s));
        for (int i = 0; i < W; i++) for (int j = 0; j < H; j++)
        {
            Vector3 w = info.transform.TransformPoint(P(i, j));
            free[i, j] = !Physics.CheckCapsule(w + Vector3.up * (cc.radius + 0.06f), w + Vector3.up * (cc.height - cc.radius), cc.radius, mask, QueryTriggerInteraction.Ignore);
        }
        cc.enabled = true;
        (int floor, int niche, int outside, bool goal) Run(HashSet<Vector2Int> blocked)
        {
            var seen = new bool[W, H]; var q = new Queue<Vector2Int>();
            var st = new Vector2Int(Mathf.RoundToInt((lvl.start.x + 2.5f) * s / R), Mathf.RoundToInt((lvl.start.y + 2.5f) * s / R));
            q.Enqueue(st); seen[st.x, st.y] = true; int f = 0, n = 0, o = 0; bool g = false;
            while (q.Count > 0)
            {
                var c = q.Dequeue(); var cell = CellOf(P(c.x, c.y));
                bool inside = cell.x >= 0 && cell.y >= 0 && cell.x < lvl.width && cell.y < lvl.height;
                if (!inside) o++; else if (lvl.grid[cell.x, cell.y] == Tile.Floor) f++; else n++;
                if (cell == lvl.goal) g = true;
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var m = c + d;
                    if (m.x < 0 || m.y < 0 || m.x >= W || m.y >= H || seen[m.x, m.y] || !free[m.x, m.y]) continue;
                    if (blocked != null && blocked.Contains(CellOf(P(m.x, m.y)))) continue;
                    seen[m.x, m.y] = true; q.Enqueue(m);
                }
            }
            return (f, n, o, g);
        }
        var all = Run(null);
        int bypass = lvl.hazards.Count(hz => Run(new HashSet<Vector2Int>(hz)).goal);
        float a = R * R;
        Log($"flood night {Nm.CurrentNight + 1}: floor {all.floor * a:0} m2, niches {all.niche * a:0} m2, outside grid {all.outside * a:0.0} m2, goal reachable {all.goal}, hazards that can be bypassed {bypass}/{lvl.hazards.Count}");
    }

    // Hug <seconds>: מסובב את המצלמה כך ש-W מוביל לאורך המסלול, צמוד לצד (0.8 מ' מהדופן). להריץ עם keys W
    static void Hug(string arg)
    {
        float end = Time.time + F(arg);
        foreach (var hz in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None)) hz.gameObject.SetActive(false);
        var info = Object.FindFirstObjectByType<LevelInfo>();
        foreach (var g in Object.FindObjectsByType<GoalTrigger>(FindObjectsSortMode.None)) g.GetComponent<Collider>().enabled = false;
        float s = Night.tileKit.cellSize;
        var pts = new List<Vector3>();
        // הלוך בצד ימין וחזור
        for (int pass = 0; pass < 2; pass++)
        {
            var r = info.route.ToList(); if (pass == 1) r.Reverse();
            for (int i = 0; i < r.Count - 1; i++)
            {
                Vector3 d = (r[i + 1] - r[i]).normalized;
                pts.Add(Vector3.Lerp(r[i], r[i + 1], 0.5f) + Vector3.Cross(Vector3.up, d) * (s / 2f - 0.5f));
            }
        }
        Teleport(pts[0], pts[1] - pts[0]);
        int k = 1; float stuck = 0f; Vector3 last = Player.position;
        var yawF = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);
        var go = new GameObject("Stage11Hug");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Time.time >= end) { Log($"hug reached {k} of {pts.Count}"); Object.Destroy(go); return; }
            Vector3 d = pts[k % pts.Count] - Player.position; d.y = 0f;
            stuck = (Player.position - last).magnitude < 0.3f * Time.deltaTime ? stuck + Time.deltaTime : 0f; last = Player.position;
            if (d.magnitude < 0.6f || stuck > 1f) { k++; stuck = 0f; return; }
            float want = Quaternion.LookRotation(d).eulerAngles.y;
            yawF.SetValue(Nm.PlayerCamera, Mathf.MoveTowardsAngle((float)yawF.GetValue(Nm.PlayerCamera), want, 200f * Time.deltaTime));
        };
    }

    // מחפש משולשים של מודלים שונים באותו מישור, באותו כיוון, שחופפים זה את זה (z-fighting). סובלנות 2 מ"מ
    static void Coplanar()
    {
        var info = Object.FindFirstObjectByType<LevelInfo>();
        var buckets = new Dictionary<(int, int, int, int, int, int, int), List<(Vector3[] t, Vector3 n, Transform o)>>();
        foreach (var mf in info.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.GetComponentInParent<Hazard>()) continue;
            var v = mf.sharedMesh.vertices; var tr = mf.sharedMesh.triangles; var m = mf.transform.localToWorldMatrix;
            bool flip = m.determinant < 0f;
            for (int k = 0; k < tr.Length; k += 3)
            {
                var t = new[] { m.MultiplyPoint3x4(v[tr[k]]), m.MultiplyPoint3x4(v[tr[k + 1]]), m.MultiplyPoint3x4(v[tr[k + 2]]) };
                Vector3 n = Vector3.Cross(t[1] - t[0], t[2] - t[0]);
                if (n.magnitude < 1e-5f) continue;
                n = flip ? -n.normalized : n.normalized;
                if (n.y < -0.5f) continue; // תחתית של מודל, לא נראית
                var b = new Bounds(t[0], Vector3.zero); b.Encapsulate(t[1]); b.Encapsulate(t[2]);
                int d = Mathf.RoundToInt(Vector3.Dot(n, t[0]) * 500f);
                for (int x = Mathf.FloorToInt(b.min.x); x <= Mathf.FloorToInt(b.max.x); x++)
                for (int y = Mathf.FloorToInt(b.min.y); y <= Mathf.FloorToInt(b.max.y); y++)
                for (int z = Mathf.FloorToInt(b.min.z); z <= Mathf.FloorToInt(b.max.z); z++)
                {
                    var key = (Mathf.RoundToInt(n.x * 50), Mathf.RoundToInt(n.y * 50), Mathf.RoundToInt(n.z * 50), d, x, y, z);
                    if (!buckets.TryGetValue(key, out var l)) buckets[key] = l = new List<(Vector3[], Vector3, Transform)>();
                    l.Add((t, n, mf.transform));
                }
            }
        }
        float area = 0f; int pairs = 0; var names = new Dictionary<string, float>(); var done = new HashSet<(Vector3[], Vector3[])>();
        foreach (var l in buckets.Values)
            for (int a = 0; a < l.Count; a++) for (int b = a + 1; b < l.Count; b++)
            {
                if (l[a].o == l[b].o || !done.Add((l[a].t, l[b].t))) continue;
                float ov = Overlap(l[a].t, l[b].t, l[a].n);
                if (ov < 1e-4f) continue;
                pairs++; area += ov;
                string nm = $"{l[a].o.name}/{l[b].o.name}"; names.TryGetValue(nm, out float w); names[nm] = w + ov;
            }
        Log($"coplanar night {Nm.CurrentNight + 1}: {pairs} overlapping pairs, {area:0.000} m2. " + string.Join(", ", names.OrderByDescending(x => x.Value).Take(5).Select(x => $"{x.Key} {x.Value:0.00}")));
    }

    static float Overlap(Vector3[] a, Vector3[] b, Vector3 n)
    {
        Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, w = Vector3.Cross(n, u);
        List<Vector2> P(Vector3[] t)
        {
            var l = t.Select(p => new Vector2(Vector3.Dot(p - a[0], u), Vector3.Dot(p - a[0], w))).ToList();
            if (Cross(l[1] - l[0], l[2] - l[0]) < 0f) l.Reverse();
            return l;
        }
        var poly = P(a); var clip = P(b);
        for (int i = 0; i < 3 && poly.Count > 0; i++)
        {
            Vector2 p = clip[i], e = clip[(i + 1) % 3] - p; var next = new List<Vector2>();
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 c = poly[k], d = poly[(k + 1) % poly.Count];
                float fc = Cross(e, c - p), fd = Cross(e, d - p);
                if (fc >= 0f) next.Add(c);
                if (fc * fd < 0f) next.Add(Vector2.Lerp(c, d, fc / (fc - fd)));
            }
            poly = next;
        }
        float s = 0f;
        for (int k = 1; k + 1 < poly.Count; k++) s += Cross(poly[k] - poly[0], poly[k + 1] - poly[0]) / 2f;
        return Mathf.Abs(s);
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    // Lineup <name> <path:height> <path:height> ...  : כל הדמויות בשורה בגובה אמיתי, ומתחתן תקריב פנים וידיים. מחוץ ל-Play
    static void Lineup(string arg)
    {
        foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) // שאריות מהרצה שנכשלה
            if (g != null && g.hideFlags == HideFlags.HideAndDontSave && !UnityEditor.EditorUtility.IsPersistent(g) && g.transform.parent == null
                && (g.name == "l" || g.name == "c" || g.name.EndsWith("(Clone)"))) Object.DestroyImmediate(g);
        var p = arg.Split(' '); int n = p.Length - 1;
        const int W = 260; int H1 = 480, H2 = 300;
        var tex = new Texture2D(W * n, H1 + H2 * 2, TextureFormat.RGB24, false);
        var origin = new Vector3(0, -300, 0);
        var lightGo = new GameObject("l") { hideFlags = HideFlags.HideAndDontSave };
        var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 0.9f;
        lightGo.transform.rotation = Quaternion.Euler(35, 160, 0);
        var camGo = new GameObject("c") { hideFlags = HideFlags.HideAndDontSave };
        var cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f; bool fog = RenderSettings.fog; RenderSettings.fog = false;
        var idle = Stage11AnimBuilder.Clip("Idle");
        for (int i = 0; i < n; i++)
        {
            var q = p[i + 1].Split(':'); float h = F(q[1]);
            var go = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/" + q[0]));
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.position = origin;
            go.transform.localScale *= h / BoundsOf(go).size.y;
            idle.SampleAnimation(go.GetComponentInChildren<Animator>().gameObject, 0.5f);
            go.transform.SetPositionAndRotation(origin, Quaternion.identity);
            foreach (var prop in go.GetComponentsInChildren<BodyProportions>()) prop.Apply();
            var a = go.GetComponentInChildren<Animator>();
            void Shot(Vector3 look, float dist, float fov, int hh, int y)
            {
                cam.fieldOfView = fov; cam.aspect = (float)W / hh;
                camGo.transform.position = look + Quaternion.Euler(0, 15, 0) * Vector3.forward * dist;
                camGo.transform.LookAt(look);
                Render(cam, tex, W, hh, i * W, y);
            }
            Shot(origin + Vector3.up * 0.95f, 5f, 23f, H1, H2 * 2);
            Vector3 head = a.GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * h * 0.05f;
            Shot(head, h * 0.9f, 22f, H2, H2);
            Shot(a.GetBoneTransform(HumanBodyBones.RightLowerArm).position, h * 0.9f, 32f, H2, 0);
            Object.DestroyImmediate(go);
        }
        RenderSettings.fog = fog;
        tex.Apply();
        System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo);
        Log("lineup " + p[0]);
    }

    static void Parts(string path)
    {
        var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/" + path);
        Log(path + ": " + string.Join(", ", go.GetComponentsInChildren<Renderer>().Select(r => $"{r.name}[{string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "none"))}]")));
    }

    // Bike <seconds>: מרחק אגן-אוכף, ידיים-כידון וכריות הרגליים-דוושות, לאורך סיבובי דוושה
    static void Bike(string arg)
    {
        float end = Time.time + F(arg); var anim = Tpc.Animator; var rig = Player.GetComponentInChildren<BikeRig>();
        float hipXZ = 0, hipY0 = 9, hipY1 = -9, hand = 0, foot = 0, turn = 0, knee = 0; float lastA = rig.crank.localEulerAngles.x; Quaternion lastQ = rig.crank.localRotation;
        var go = new GameObject("Stage11Bike");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            Vector3 B(HumanBodyBones b) => anim.GetBoneTransform(b).position;
            Vector3 d = B(HumanBodyBones.Hips) - rig.seat.position;
            hipXZ = Mathf.Max(hipXZ, new Vector2(d.x, d.z).magnitude); hipY0 = Mathf.Min(hipY0, d.y); hipY1 = Mathf.Max(hipY1, d.y);
            float H(HumanBodyBones w, HumanBodyBones m, Transform g) => Seg(g.position, B(w), B(m));
            hand = Mathf.Max(hand, H(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, rig.gripL), H(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, rig.gripR));
            foot = Mathf.Max(foot, Vector3.Distance(B(HumanBodyBones.LeftToes), rig.pedalL.position), Vector3.Distance(B(HumanBodyBones.RightToes), rig.pedalR.position));
            knee = Mathf.Max(knee, Mathf.Abs(Vector3.Dot(B(HumanBodyBones.LeftLowerLeg) - B(HumanBodyBones.LeftUpperLeg), Player.right)));
            turn += Quaternion.Angle(lastQ, rig.crank.localRotation); lastQ = rig.crank.localRotation;
            if (Time.time < end) return;
            Log($"bike: crank turned {turn:0} deg | hips to seat sideways max {hipXZ * 100:0.0} cm, above {hipY0 * 100:0.0}-{hipY1 * 100:0.0} cm | hand to grip max {hand * 100:0.0} cm | ball of foot to pedal max {foot * 100:0.0} cm | knee sideways {knee * 100:0.0} cm");
            Object.Destroy(go);
        };
    }

    static float Seg(Vector3 p, Vector3 a, Vector3 b)
    {
        float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        return Vector3.Distance(p, a + (b - a) * t);
    }

    // ClipStrip <name> <clip> <hero prefab> <t,t,t...> [yaw]: פוזות מהקליפ זו ליד זו, מחוץ ל-Play
    static void ClipStrip(string arg)
    {
        var p = arg.Split(' '); var times = p[3].Split(',').Select(F).ToArray(); float yaw = p.Length > 4 ? F(p[4]) : 70f;
        const int W = 200, H = 220;
        var clip = Stage11AnimBuilder.Clip(p[1]);
        var tex = new Texture2D(W * times.Length, H, TextureFormat.RGB24, false);
        var origin = new Vector3(0, -300, 0);
        var lightGo = new GameObject("l") { hideFlags = HideFlags.HideAndDontSave };
        lightGo.AddComponent<Light>().type = LightType.Directional; lightGo.transform.rotation = Quaternion.Euler(35, 160, 0);
        var camGo = new GameObject("c") { hideFlags = HideFlags.HideAndDontSave };
        var cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f); cam.fieldOfView = 30f;
        bool fog = RenderSettings.fog; RenderSettings.fog = false;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < times.Length; i++)
        {
            var go = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Hero/{p[2]}.prefab"));
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.localScale *= 1.8f / BoundsOf(go).size.y;
            clip.SampleAnimation(go, times[i]);
            var a = go.GetComponent<Animator>();
            sb.Append($" {times[i]:0.0}:root{go.transform.position.y:0.00} hips{a.GetBoneTransform(HumanBodyBones.Hips).position.y:0.00} head{a.GetBoneTransform(HumanBodyBones.Head).position.y:0.00}");
            go.transform.SetPositionAndRotation(origin, Quaternion.identity);
            foreach (var prop in go.GetComponentsInChildren<BodyProportions>()) prop.Apply();
            camGo.transform.position = origin + Vector3.up * 1.1f + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 4.6f;
            camGo.transform.LookAt(origin + Vector3.up * 0.85f);
            Render(cam, tex, W, H, i * W, 0);
            Object.DestroyImmediate(go);
        }
        RenderSettings.fog = fog; tex.Apply();
        System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo);
        Log($"{p[1]} len {clip.length:0.00} human {clip.isHumanMotion}{sb}");
    }
}
