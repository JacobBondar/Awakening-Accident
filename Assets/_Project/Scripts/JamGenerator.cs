using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// פקק התנועה: X לרוחב (0 = אמצע הכביש), Z לאורך (0 = ההתחלה, length = המשטרה). במטרים.
// ארבעה נתיבים עם שלושה מעברים צרים ביניהם. בשניים מהמעברים עוברים אופנועים, ובשלישי יש בורות ביוב.
[Serializable]
public class JamParams
{
    public float length = 104f, cell = 0.5f;
    public float pitch = 3.5f;          // בין מרכזי נתיבים
    public float carWidth = 1.86f;      // הגוף, בלי המראות
    public float curb = 7f, wall = 10.2f; // תחילת המדרכה והבתים
    [Range(0f, 1f)] public float tightRate = 0.4f, emptyRate = 0.16f; // פגוש לפגוש (אי אפשר לעבור, רק מעל), מקום ריק
    public int manholes = 4;
    public float fenceMin = 11f, fenceMax = 19f; // מרווח בין מחסומים על המדרכה
    public float refuge = 8f;           // מטרים לכל היותר בין מפלטים לאורך מעבר של אופנועים
    public float minExposure = 8f;      // מטרים לפחות שחייבים לעבור במעברים של אופנועים
    public int maxAttempts = 500;
}

public struct JamCar { public int lane, type; public float z, length; }
public struct JamFence { public int side; public float z; public int kind; }  // 0 = גדר, 1 = פיגום, 2 = פח גדול
public struct JamCarType { public string name; public float length; public bool tall; public float weight; }

public class JamData
{
    public bool[,] walk;
    public float cell;
    public Vector2 origin;
    public Vector2Int start, goal, sushiCell;
    public Vector2 sushi;               // מרכז הדוכן, צמוד לבתים
    public int sushiSide, freeGap;      // freeGap: המעבר בלי אופנועים (0-2)
    public List<int> bikeGaps = new();
    public List<JamCar> cars = new();
    public List<JamFence> fences = new();
    public List<Vector2> manholes = new();
    public List<Vector2Int> route = new();  // התחלה, סושי, משטרה
    public float worstRefuge, exposure;

    public Vector2 World(Vector2Int c) => origin + new Vector2(c.x, c.y) * cell;
    public Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.RoundToInt((p.x - origin.x) / cell), Mathf.RoundToInt((p.y - origin.y) / cell));
}

public static class JamGenerator
{
    public const float Clearance = 0.48f;       // רדיוס השחקן ועוד קצת
    public const float HoleRadius = 0.5f, HoleGap = 0.35f; // המרחק שבו עוד עומדים בטוח על השפה
    public const float PoliceZ = 8f;            // הניידת, אחרי length
    public const float FirstCar = 3.5f;

    public static readonly JamCarType[] Types =
    {
        new JamCarType { name = "sedan", length = 4.3f, weight = 3f },
        new JamCarType { name = "taxi", length = 4.4f, weight = 2f },
        new JamCarType { name = "hatchback-sports", length = 4.1f, weight = 2f },
        new JamCarType { name = "sedan-sports", length = 4.3f, weight = 1.5f },
        new JamCarType { name = "suv", length = 4.5f, weight = 1.5f },
        new JamCarType { name = "suv-luxury", length = 4.7f, weight = 1f },
        new JamCarType { name = "van", length = 4.8f, tall = true, weight = 1f },
        new JamCarType { name = "delivery", length = 5.8f, tall = true, weight = 0.8f },
        new JamCarType { name = "garbage-truck", length = 6.6f, tall = true, weight = 0.4f },
    };

    public static float LaneX(JamParams p, int lane) => (lane - 1.5f) * p.pitch;
    public static float GapX(JamParams p, int gap) => (gap - 1) * p.pitch;
    public static float FenceDepth(int kind) => kind == 1 ? 3f : kind == 2 ? 1.4f : 0.4f;

    // מייצר ובודק: אותו seed נותן תמיד אותו רחוב. null = לא נמצא
    public static JamData Generate(int seed, JamParams p, out int attempts)
    {
        var rng = new System.Random(seed);
        for (attempts = 1; attempts <= p.maxAttempts; attempts++)
        {
            var d = Try(rng, p);
            if (d != null && Valid(d, p)) return d;
        }
        return null;
    }

    static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

    static int PickType(System.Random rng, bool afterTall)
    {
        float r = Range(rng, 0f, Types.Sum(t => afterTall && t.tall ? 0f : t.weight));
        for (int i = 0; i < Types.Length; i++)
        {
            if (afterTall && Types[i].tall) continue;
            r -= Types[i].weight;
            if (r <= 0f) return i;
        }
        return 0;
    }

    static JamData Try(System.Random rng, JamParams p)
    {
        var d = new JamData { cell = p.cell, origin = new Vector2(-Mathf.Round(p.wall / p.cell) * p.cell, 0f), freeGap = rng.Next(3), sushiSide = rng.Next(2) * 2 - 1 };
        for (int g = 0; g < 3; g++) if (g != d.freeGap) d.bikeGaps.Add(g);

        // מכוניות: מרווח צפוף (רק מעל), מרווח שעוברים בו, או מקום ריק
        for (int lane = 0; lane < 4; lane++)
        {
            float z = FirstCar + Range(rng, 0f, 2.5f);
            bool tall = false, tight = false;
            while (true)
            {
                int type = PickType(rng, tall);
                float len = Types[type].length;
                if (z + len > p.length - 1.5f) break;
                tall = Types[type].tall;
                d.cars.Add(new JamCar { lane = lane, type = type, z = z + len / 2f, length = len });
                double r = rng.NextDouble();
                tight = !tight && r < p.tightRate;  // לא שניים צמודים ברצף, אחרת אין לאן לברוח מאופנוע
                z += len + (tight ? Range(rng, 0.4f, 0.65f) : r > 1f - p.emptyRate ? Range(rng, 4.5f, 7f) : Range(rng, 1.6f, 2.5f));
            }
        }

        // דוכן הסושי, על המדרכה, 35-60% מהדרך
        d.sushi = new Vector2(d.sushiSide * (p.wall - 0.75f), Range(rng, 0.35f, 0.6f) * p.length);
        d.sushiCell = d.Cell(new Vector2(d.sushiSide * 8f, d.sushi.y));

        // מחסומים שסוגרים את כל המדרכה, כדי שיצטרכו לעבור בין המכוניות
        for (int s = -1; s <= 1; s += 2)
            for (float z = Range(rng, 8f, 14f); z < p.length - 5f; z += Range(rng, p.fenceMin, p.fenceMax))
                if (s != d.sushiSide || Mathf.Abs(z - d.sushi.y) > 5f)
                    d.fences.Add(new JamFence { side = s, z = z, kind = rng.Next(3) });

        // בורות: רובם במעבר בלי האופנועים, אחד במקום ריק בנתיב
        for (int k = 0; k < 200 && d.manholes.Count < p.manholes; k++)
        {
            bool inGap = d.manholes.Count < p.manholes - 1;
            float z = Range(rng, 10f, p.length - 8f);
            Vector2 c;
            if (inGap) c = new Vector2(GapX(p, d.freeGap), z);
            else
            {
                int lane = rng.Next(4);
                c = new Vector2(LaneX(p, lane), z);
                if (d.cars.Any(o => o.lane == lane && Mathf.Abs(o.z - z) < o.length / 2f + 1.6f)) continue; // רק במקום ריק באמת
            }
            c = new Vector2(c.x, Mathf.Round(c.y / p.cell) * p.cell);
            if (d.manholes.All(o => (o - c).magnitude > 12f)) d.manholes.Add(c);
        }
        if (d.manholes.Count < p.manholes) return null;

        d.walk = Grid(d, p);
        d.start = d.Cell(new Vector2(GapX(p, d.freeGap), 1f));
        d.goal = d.Cell(new Vector2(0f, p.length + PoliceZ - 3.5f));
        return d;
    }

    static bool[,] Grid(JamData d, JamParams p)
    {
        int w = Mathf.RoundToInt(-d.origin.x * 2f / p.cell) + 1, l = Mathf.RoundToInt((p.length + PoliceZ + 3f) / p.cell) + 1;
        var walk = new bool[w, l];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < l; y++)
                walk[x, y] = Free(d, p, d.World(new Vector2Int(x, y)));
        return walk;
    }

    static bool Free(JamData d, JamParams p, Vector2 c)
    {
        if (Mathf.Abs(c.x) > p.wall - Clearance || c.y < 0f) return false;
        bool Near(float x, float z, float halfX, float halfZ) => new Vector2(Mathf.Max(0f, Mathf.Abs(c.x - x) - halfX), Mathf.Max(0f, Mathf.Abs(c.y - z) - halfZ)).magnitude < Clearance;
        foreach (var o in d.cars) if (Mathf.Abs(o.z - c.y) < 5f && Near(LaneX(p, o.lane), o.z, p.carWidth / 2f, o.length / 2f)) return false;
        float mid = (p.wall + p.curb - 0.6f) / 2f, half = (p.wall - p.curb + 0.6f) / 2f;
        foreach (var o in d.fences) if (Near(o.side * mid, o.z, half, FenceDepth(o.kind) / 2f)) return false;
        if (Near(d.sushi.x, d.sushi.y, 0.75f, 1.3f)) return false;
        foreach (var o in d.manholes) if ((o - c).magnitude < HoleRadius + HoleGap) return false;
        // הניידות והשוטר בקצה
        foreach (var o in Police(p)) if (Near(o.x, o.y, 1.1f, 2.4f)) return false;
        return !Near(OfficerX, p.length + PoliceZ - 2f, 0.3f, 0.3f);
    }

    public const float OfficerX = 2.2f;
    public static Vector2[] Police(JamParams p) => new[] { new Vector2(0f, p.length + PoliceZ), new Vector2(-5.2f, p.length + PoliceZ + 0.6f), new Vector2(5.6f, p.length + PoliceZ + 0.6f) };

    // ---------- ההוכחה: רק הליכה, בלי קפיצות ----------

    static bool Valid(JamData d, JamParams p)
    {
        if (!d.walk[d.start.x, d.start.y] || !d.walk[d.goal.x, d.goal.y] || !d.walk[d.sushiCell.x, d.sushiCell.y]) return false;
        var open = GridPath.Reachable(d.walk, d.start);
        if (!open.Contains(d.sushiCell) || !open.Contains(d.goal)) return false;
        for (int x = 0; x < d.walk.GetLength(0); x++)
            for (int y = 0; y < d.walk.GetLength(1); y++)
                if (!open.Contains(new Vector2Int(x, y))) d.walk[x, y] = false;

        d.worstRefuge = 0f;
        foreach (int g in d.bikeGaps) d.worstRefuge = Mathf.Max(d.worstRefuge, WorstRefuge(d, p, g));
        if (d.worstRefuge > p.refuge) return false;

        var a = Safest(d, p, d.start, d.sushiCell, out float e1);
        var b = Safest(d, p, d.sushiCell, d.goal, out float e2);
        d.exposure = e1 + e2;
        if (d.exposure < p.minExposure) return false;
        d.route = a;
        d.route.AddRange(b.Skip(1));
        return true;
    }

    // המרחק הגדול ביותר לאורך המעבר בין שורות שאפשר לצאת בהן הצידה, 1 מ' ממרכז המעבר (האופנוע לא מגיע לשם)
    static float WorstRefuge(JamData d, JamParams p, int gap)
    {
        int cx = d.Cell(new Vector2(GapX(p, gap), 0f)).x, side = Mathf.RoundToInt(1f / p.cell), rows = Mathf.RoundToInt(p.length / p.cell);
        float worst = 0f; int last = 0;
        for (int y = 0; y <= rows; y++)
        {
            bool ok = false;
            for (int s = -1; s <= 1; s += 2)
            {
                bool clear = true;
                for (int k = 0; k <= side; k++) clear &= d.walk[cx + s * k, y];
                ok |= clear;
            }
            if (!ok) continue;
            worst = Mathf.Max(worst, (y - last) * p.cell);
            last = y;
        }
        return Mathf.Max(worst, (rows - last) * p.cell);
    }

    public static bool InBikeGap(JamData d, JamParams p, Vector2 c) => c.y < p.length && d.bikeGaps.Any(g => Mathf.Abs(c.x - GapX(p, g)) < 0.9f);

    // הדרך עם הכי מעט מטרים במעברים של האופנועים (ואחר כך הקצרה). exposure = כמה מטרים כאלה אי אפשר לחסוך
    static List<Vector2Int> Safest(JamData d, JamParams p, Vector2Int a, Vector2Int b, out float exposure)
    {
        int w = d.walk.GetLength(0), l = d.walk.GetLength(1);
        var cost = new int[w, l]; var from = new Vector2Int[w, l];
        for (int x = 0; x < w; x++) for (int y = 0; y < l; y++) cost[x, y] = int.MaxValue;
        const int Danger = 1000;    // כל תא מסוכן שווה יותר מכל עיקוף
        var buckets = new SortedDictionary<int, Queue<Vector2Int>>();
        void Push(Vector2Int c, int k) { if (!buckets.TryGetValue(k, out var q)) buckets[k] = q = new Queue<Vector2Int>(); q.Enqueue(c); }
        cost[a.x, a.y] = 0;
        Push(a, 0);
        while (buckets.Count > 0)
        {
            int k = buckets.Keys.First();
            var q = buckets[k];
            var c = q.Dequeue();
            if (q.Count == 0) buckets.Remove(k);
            if (cost[c.x, c.y] != k) continue;
            if (c == b) break;
            foreach (var dir in GridPath.Dirs)
            {
                var n = c + dir;
                if (!GridPath.Inside(d.walk, n) || !d.walk[n.x, n.y]) continue;
                int e = k + 1 + (InBikeGap(d, p, d.World(n)) ? Danger : 0);
                if (e >= cost[n.x, n.y]) continue;
                cost[n.x, n.y] = e;
                from[n.x, n.y] = c;
                Push(n, e);
            }
        }
        exposure = cost[b.x, b.y] / Danger * p.cell;
        var path = new List<Vector2Int> { b };
        while (path[^1] != a) path.Add(from[path[^1].x, path[^1].y]);
        path.Reverse();
        return path;
    }
}
