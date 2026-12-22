using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// מה ש-JamMode צריך מהרחוב אחרי שנבנה
public class JamRefs
{
    public PoliceCar police;
    public Transform gateL, gateR;                  // המחסום שנפתח לפני הניידת
    public List<(JamBike bike, List<Vector3> path, float laneFrom, List<GameObject> marks)> bikes = new();
}

// בונה את הרחוב מתוך JamData. ה-Colliders של המכוניות ב-prefabs שלהן, כמו מה שרואים.
// z < 0: שורת משאיות ואוטובוסים לרוחב. אחרי length: סמטה (משם באים האופנועים), ניידות ומחסום, ואז רחוב פנוי.
public static class JamStreet
{
    const float Alley = 4f, AlleyDepth = 8f, Behind = 14f, Beyond = 70f, BikeEntry = 2f, BikeExit = -9.8f, Turn = 1.9f;
    public const float PavementTop = 0.12f;

    static Transform root;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static LevelInfo Build(JamData d, JamParams p, JamKit kit, int seed, Transform parent, out JamRefs refs)
    {
        root = new GameObject("Level_Jam").transform;
        root.SetParent(parent, false);
        var rng = new System.Random(seed);
        refs = new JamRefs();
        float end = p.length, far = end + Beyond;

        // ---------- כביש, מדרכות, סימונים ----------
        var tiles = d.manholes.Select(h => new Rect(h.x - JamKit.HoleTile / 2f, h.y - JamKit.HoleTile / 2f, JamKit.HoleTile, JamKit.HoleTile)).ToList();
        Road(Rect.MinMaxRect(-p.curb, -Behind, p.curb, far), tiles, kit.road);
        foreach (var h in d.manholes) LevelBuilder.Spawn(kit.manhole, root, V(h.x, 0f, h.y), rng.Next(2) * 180f);
        LevelBuilder.AddFallZone(root, V(0f, -7f, far / 2f), new Vector2(60f, far + 60f));
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (var (z0, z1) in new[] { (-Behind, end), (end + Alley, far) })
            {
                Slab(kit.pavement, s * (p.curb + 0.15f + (p.wall + 0.3f - p.curb) / 2f), PavementTop, (z0 + z1) / 2f, p.wall + 0.3f - p.curb, z1 - z0, 0.32f);
                Slab(kit.curb, s * (p.curb + 0.08f), PavementTop + 0.01f, (z0 + z1) / 2f, 0.16f, z1 - z0, 0.33f);
            }
            Slab(kit.road, s * (p.curb + p.wall + AlleyDepth) / 2f, 0f, end + Alley / 2f, p.wall + AlleyDepth - p.curb, Alley, LevelBuilder.SlabThickness);
        }
        float dashX = JamGenerator.GapX(p, d.freeGap);
        for (float z = 2f; z < end; z += 5f)
            if (d.manholes.All(h => Mathf.Abs(h.x - dashX) > 1f || Mathf.Abs(h.y - z) > 2f)) Line(kit.line, dashX, z, 0.12f, 2.4f);
        for (float z = end + 6f; z < far; z += 5f) for (int g = 0; g < 3; g++) Line(kit.line, JamGenerator.GapX(p, g), z, 0.12f, 2.4f);
        Line(kit.line, 0f, end - 0.4f, p.curb * 2f - 0.6f, 0.35f);

        // ---------- בתים ----------
        int b = rng.Next(kit.buildings.Length);
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (var (z0, z1) in new[] { (end - 120f, end), (end + Alley, end + Alley + 70f) })
                for (float z = z0 + 5f; z < z1; z += 10f)
                {
                    if (z < -Behind - 5f) continue;
                    LevelBuilder.Spawn(kit.buildings[b++ % kit.buildings.Length], root, V(s * p.wall, 0f, z), -s * 90f);
                    if (kit.signs.Length > 0 && rng.Next(3) > 0) LevelBuilder.Spawn(kit.signs[rng.Next(kit.signs.Length)], root, V(s * p.wall, 3.4f + (float)rng.NextDouble() * 0.8f, z + rng.Next(-2, 3)), -s * 90f);
                    if (Mathf.RoundToInt((z - z0) / 10f) % 2 == 0) LevelBuilder.Spawn(kit.lamp, root, V(s * p.wall, 0f, z + 4.9f), -s * 90f);
                }
            Wall(V(s * (p.wall + 3f), 6f, (end - Behind) / 2f), V(6f, 12f, end + Behind));
            Wall(V(s * (p.wall + 3f), 6f, (end + Alley + far) / 2f), V(6f, 12f, far - end - Alley));
            // סוף הסמטה: קיר של בית
            LevelBuilder.Spawn(kit.buildings[b++ % kit.buildings.Length], root, V(s * (p.wall + AlleyDepth), 0f, end + Alley / 2f), -s * 90f);
            Wall(V(s * (p.wall + AlleyDepth + 1f), 6f, end + Alley / 2f), V(2f, 12f, Alley + 1f));
        }

        // ---------- מאחורי ההתחלה ----------
        for (int lane = 0; lane < 4; lane++) LevelBuilder.Spawn(kit.truck, root, V(JamGenerator.LaneX(p, lane), 0f, -4.6f), lane < 2 ? 180f : 0f);
        for (int s = -1; s <= 1; s += 2) LevelBuilder.Spawn(kit.bus, root, V(s * 5.15f, 0f, -Behind + 1.1f), 90f);

        // ---------- מכוניות, מחסומים, דוכן ----------
        foreach (var c in d.cars)
        {
            var set = kit.cars[c.type].prefabs;
            var car = LevelBuilder.Spawn(set[rng.Next(set.Length)], root, V(JamGenerator.LaneX(p, c.lane), 0f, c.z), c.lane < 2 ? 180f : 0f);
            car.name = "Car";
        }
        float mid = (p.wall + p.curb - 0.6f) / 2f;
        foreach (var f in d.fences) LevelBuilder.Spawn(kit.fences[f.kind], root, V(f.side * mid, 0f, f.z), 180f);
        LevelBuilder.Spawn(kit.sushiStand, root, V(d.sushi.x, PavementTop, d.sushi.y), -d.sushiSide * 90f);

        // ---------- המשטרה ----------
        var spots = JamGenerator.Police(p);
        for (int i = 0; i < spots.Length; i++)
        {
            var car = Object.Instantiate(kit.police, root);
            car.transform.localPosition = V(spots[i].x, 0f, spots[i].y);
            car.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 0f : i == 1 ? 6f : -8f, 0f);
            if (i == 0) refs.police = car;
            else foreach (var l in car.GetComponentsInChildren<Light>()) l.gameObject.SetActive(false); // אור אמיתי רק באחת
        }
        LevelBuilder.Spawn(kit.officer, root, V(JamGenerator.OfficerX, 0f, end + JamGenerator.PoliceZ - 2f), 200f);
        LevelBuilder.Spawn(kit.goal, root, V(0f, 0f, end + JamGenerator.PoliceZ - 3.5f), 0f);
        float row = end + JamGenerator.PoliceZ + 4.6f;
        for (int i = -5; i < 5; i++)
        {
            var part = LevelBuilder.Spawn(kit.barrier, root, V(i * 2f + 1f, 0f, row), 180f).transform;
            if (i == -1) refs.gateL = part;
            if (i == 0) refs.gateR = part;
        }
        // מעל המחסום אי אפשר לעבור גם מגג של ניידת
        var stop = new GameObject("SafetyWall");
        stop.transform.SetParent(root, false);
        stop.transform.localPosition = V(0f, 4f, row + 0.4f);
        stop.AddComponent<BoxCollider>().size = V(p.wall * 2f + 1f, 8f, 0.3f);
        LevelBuilder.SetLayer(stop, "LevelProps");

        // ---------- אופנועים ----------
        foreach (int g in d.bikeGaps)
        {
            var path = BikePath(p, g, g == 0 ? -1 : g == 2 ? 1 : d.freeGap == 0 ? -1 : 1, out float laneFrom);
            var marks = new List<GameObject>();
            for (float z = 1.5f; z < end - 1f; z += 3f) marks.Add(LevelBuilder.Spawn(kit.bikeMark, root, V(JamGenerator.GapX(p, g), 0.012f, z), 180f));
            refs.bikes.Add((Object.Instantiate(kit.bike, root), path.Select(root.TransformPoint).ToList(), laneFrom, marks));
        }

        // ---------- LevelInfo ----------
        var info = root.gameObject.AddComponent<LevelInfo>();
        Vector2 start = d.World(d.start);
        info.spawnPoint = new GameObject("SpawnPoint").transform;
        info.spawnPoint.SetParent(root, false);
        info.spawnPoint.localPosition = V(start.x, 0f, start.y);
        info.grids.Add(new WalkGrid { walk = d.walk, origin = root.TransformPoint(V(d.origin.x, 0f, d.origin.y)), cell = d.cell });
        foreach (var c in d.route) { var w = d.World(c); info.route.Add(root.TransformPoint(V(w.x, 0f, w.y))); }
        Physics.SyncTransforms();
        return info;
    }

    // מהסמטה אל המעבר, לכל אורכו, ופנייה אל מאחורי המשאיות
    static List<Vector3> BikePath(JamParams p, int gap, int side, out float laneFrom)
    {
        float x = JamGenerator.GapX(p, gap), z0 = p.length + BikeEntry, z1 = BikeExit;
        var pts = new List<Vector3>();
        void To(Vector3 q) { if (pts.Count > 0) { Vector3 a = pts[^1]; int n = Mathf.CeilToInt((q - a).magnitude / 0.5f); for (int i = 1; i < n; i++) pts.Add(Vector3.Lerp(a, q, i / (float)n)); } pts.Add(q); }
        void Arc(Vector3 a, Vector3 corner, Vector3 b) { for (int i = 0; i <= 8; i++) { float t = i / 8f; pts.Add(Vector3.Lerp(Vector3.Lerp(a, corner, t), Vector3.Lerp(corner, b, t), t)); } }
        To(V(side * (p.wall + 5.5f), 0f, z0));
        To(V(x + side * (Turn + 0.05f), 0f, z0));
        Arc(V(x + side * Turn, 0f, z0), V(x, 0f, z0), V(x, 0f, z0 - Turn));
        laneFrom = 0f;
        for (int i = 1; i < pts.Count; i++) laneFrom += Vector3.Distance(pts[i - 1], pts[i]);
        To(V(x, 0f, z1 + Turn + 0.05f));
        Arc(V(x, 0f, z1 + Turn), V(x, 0f, z1), V(x + side * Turn, 0f, z1));
        To(V(x + side * (Turn + 0.6f), 0f, z1));
        return pts;
    }

    // לוח כביש עם חורים מרובעים
    static void Road(Rect r, List<Rect> holes, Material m)
    {
        if (r.width < 0.01f || r.height < 0.01f) return;
        int k = holes.FindIndex(h => h.xMin < r.xMax - 0.001f && h.xMax > r.xMin + 0.001f && h.yMin < r.yMax - 0.001f && h.yMax > r.yMin + 0.001f);
        if (k < 0)
        {
            LevelBuilder.Slab(root, "Ground", m, V(r.center.x, -LevelBuilder.SlabThickness / 2f, r.center.y), V(r.width, LevelBuilder.SlabThickness, r.height));
            return;
        }
        var c = holes[k];
        Road(Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, c.yMin), holes, m);
        Road(Rect.MinMaxRect(r.xMin, c.yMax, r.xMax, r.yMax), holes, m);
        Road(Rect.MinMaxRect(r.xMin, c.yMin, c.xMin, c.yMax), holes, m);
        Road(Rect.MinMaxRect(c.xMax, c.yMin, r.xMax, c.yMax), holes, m);
    }

    static void Slab(Material m, float x, float top, float z, float w, float l, float h) =>
        LevelBuilder.Slab(root, "Ground", m, V(x, top - h / 2f, z), V(w, h, l));

    static void Line(Material m, float x, float z, float w, float l)
    {
        var go = LevelBuilder.Slab(root, "Line", m, V(x, 0.004f, z), V(w, 0.012f, l));
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.Destroy(go.GetComponent<Collider>());
    }

    static void Wall(Vector3 pos, Vector3 size)
    {
        var go = new GameObject("HouseWall");
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.AddComponent<BoxCollider>().size = size;
        LevelBuilder.SetLayer(go, "LevelWalls");
    }
}
