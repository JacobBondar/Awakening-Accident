using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// לילה 1: תינוק זוחל בפארק. עכביש שמשוטט, ליצן שעוקב, שביל ופנסים שמובילים להורים.
public class CrawlMode : OpenMode
{
    [Header("Baby")]
    [SerializeField] RuntimeAnimatorController babyController; // זחילה, בכי (Agony) ונפילה (Death)
    [SerializeField] float bodyHeight = 0.6f, bodyRadius = 0.29f, cameraHeight = 0.5f;
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip babyCry;                        // ריק = שקט. במוות ובסוף

    [Header("Others")]
    [SerializeField] SpiderBrain spiderPrefab;
    [SerializeField] GameObject clownPrefab;
    [SerializeField] RuntimeAnimatorController clownController;
    [SerializeField] float clownHeight = 2f;
    [SerializeField] AudioClip clownLaugh;                     // ריק = שקט

    [Header("Park")]
    [SerializeField] GameObject lampPrefab;                    // פנס ליד השביל
    [SerializeField] int lampEvery = 6;                        // משבצות
    [SerializeField] Material pathMaterial;                    // שביל עפר לאורך המסלול
    [SerializeField] GameObject startProp;                     // עגלה הפוכה ליד ההתחלה

    [SerializeField] float babyLight = 0.8f;                   // אור חלש מאחורי התינוק, כדי שלא ייעלם בחושך

    SpiderBrain spider;
    ClownFollower clown;

    public SpiderBrain Spider => spider;
    public ClownFollower Clown => clown;

    protected override LevelInfo Build(OpenData data, int seed, Transform parent)
    {
        var level = base.Build(data, seed, parent);
        Vector3 look = level.route[Mathf.Min(2, level.route.Count - 1)] - level.route[0];
        level.spawnPoint.rotation = Quaternion.LookRotation(look);
        BuildPath(level);
        for (int i = 3; i < level.route.Count - 2; i += lampEvery)
        {
            Vector3 along = (level.route[i + 1] - level.route[i - 1]).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, along) * (i / lampEvery % 2 == 0 ? 0.88f : -0.88f);
            Instantiate(lampPrefab, level.route[i] + right, Quaternion.LookRotation(-right), level.transform);
        }
        if (startProp != null) Instantiate(startProp, level.spawnPoint.position + level.spawnPoint.rotation * new Vector3(-0.85f, 0f, -0.35f), level.spawnPoint.rotation * Quaternion.Euler(0f, 35f, 0f), level.transform);
        Physics.SyncTransforms();
        return level;
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        Nm.SetBody(bodyHeight, bodyRadius, cameraHeight);
        Nm.Controller.Animator.runtimeAnimatorController = babyController;

        var fill = new GameObject("BabyLight").AddComponent<Light>();
        fill.transform.SetParent(transform, false);
        fill.type = LightType.Point; fill.range = 1.7f; fill.intensity = babyLight; fill.color = new Color(1f, 0.93f, 0.85f); fill.shadows = LightShadows.None;
        babyFill = fill.transform;

        var grid = level.grids[0];
        var forbidden = new HashSet<Vector2Int>();
        for (int x = 0; x < open.width; x++)
            for (int y = 0; y < open.length; y++)
            {
                var c = new Vector2Int(x, y);
                if (Cheb(c, Data.start) <= 2 || Cheb(c, Data.goal) <= 1) forbidden.Add(c);
            }
        spider = Instantiate(spiderPrefab, level.transform);
        // רק נקודות ליד השביל, כדי שהסכנה תהיה בדרך ולא בפינה. מתחיל בזו שקרובה לאמצע המסלול
        float half = level.RouteLength * 0.5f;
        var points = Data.pois.Select(grid.World).OrderBy(p => Vector3.Distance(p, level.PointAt(level.ArcAt(p)))).Take(4)
            .OrderBy(p => Mathf.Abs(level.ArcAt(p) - half)).ToList();
        spider.Init(grid, points, forbidden, Nm.Player, Nm.Seed);

        var go = CharacterFactory.Spawn(clownPrefab, level.transform, clownHeight, clownController, out Animator anim);
        clown = anim.gameObject.AddComponent<ClownFollower>();
        clown.source = source;
        clown.laugh = clownLaugh;
        clown.Init(Nm.Player);
    }

    Transform babyFill;

    void LateUpdate()
    {
        if (babyFill != null) babyFill.position = Nm.Player.position + Vector3.up * 0.8f - Nm.PlayerCamera.transform.forward * 0.6f;
    }

    static int Cheb(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

    public override void OnStarted()
    {
        if (HudUI.Instance != null) HudUI.Instance.Subtitle("W A S D  crawl     Shift  faster", 6f);
    }

    public override IEnumerator DeathPose(DeathCause cause)
    {
        Cry();
        return base.DeathPose(cause);
    }

    public override void OnRespawn()
    {
        spider.ResetTo();
        clown.ResetTo();
    }

    // מתיישב, ידיים על הראש, ובוכה
    public override IEnumerator EndPose()
    {
        Cry();
        Nm.Controller.Animator.CrossFadeInFixedTime(NightManager.AgonyState, 0.3f, 0, 0f);
        yield break;
    }

    void Cry() { if (source != null && babyCry != null) source.PlayOneShot(babyCry); }

    // רצועת עפר מעל הדשא, לאורך המסלול (מוחלק), עם שוליים לא אחידים. מתחילה בהתחלה ונגמרת אצל ההורים
    void BuildPath(LevelInfo level)
    {
        if (pathMaterial == null) return;
        var pts = level.route.Select(level.transform.InverseTransformPoint).ToList();
        for (int k = 0; k < 2; k++) // Chaikin
        {
            var s = new List<Vector3> { pts[0] };
            for (int i = 0; i < pts.Count - 1; i++) { s.Add(Vector3.Lerp(pts[i], pts[i + 1], 0.25f)); s.Add(Vector3.Lerp(pts[i], pts[i + 1], 0.75f)); }
            s.Add(pts[^1]);
            pts = s;
        }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float len = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 d = pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)];
            Vector3 n = Vector3.Cross(Vector3.up, d).normalized;
            if (i > 0) len += Vector3.Distance(pts[i], pts[i - 1]);
            float a = 0.42f + 0.1f * Mathf.PerlinNoise(len * 0.9f, 0.3f), b = 0.42f + 0.1f * Mathf.PerlinNoise(len * 0.9f, 7.7f);
            v.Add(pts[i] - n * a + Vector3.up * 0.012f); v.Add(pts[i] + n * b + Vector3.up * 0.012f);
            uv.Add(new Vector2(0f, len)); uv.Add(new Vector2(1f, len));
            if (i == 0) continue;
            int q = i * 2;
            tri.AddRange(new[] { q - 2, q, q - 1, q - 1, q, q + 1 });
        }
        var mesh = new Mesh { name = "ParkPath" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject("ParkPath", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(level.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = pathMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pathMesh = mesh;
    }

    Mesh pathMesh;
    void OnDestroy() { if (pathMesh != null) Destroy(pathMesh); }
}
