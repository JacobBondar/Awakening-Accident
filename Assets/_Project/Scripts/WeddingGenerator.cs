using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// אולם החתונה: X לרוחב (0 = אמצע), Z לאורך (0 = הכניסה, length = קיר החופה). במטרים.
// קבוע: כניסה, חופה, שביל. לפי seed: רחבת הריקודים, הצד של הבר, שולחנות, עמודים, רוקדים, מלצרים והפריטים.
[Serializable]
public class WeddingParams
{
    public float width = 20f, length = 30f, cell = 0.5f;
    public int tables = 8, dancers = 9, waiters = 2;
    public float itemDistance = 9f;     // בין הפריטים, בקו ישר
    public float itemFromStart = 7f;
    public float minTour = 45f;         // מטרים: התחלה, שלושת הפריטים, חופה
    public int maxAttempts = 500;
}

public class WeddingData
{
    public const string Ring = "ring", Cake = "cake", Suit = "suit";
    public static readonly string[] ItemIds = { Ring, Cake, Suit };

    public bool[,] walk;
    public float cell;
    public Vector2 origin;              // תא [0,0]
    public Vector2Int start, goal;
    public Rect dance;
    public Vector2 chuppah, bar;        // bar: הנקודה על הקיר שמאחורי אמצע הבר
    public int barSide;                 // -1 שמאל, 1 ימין
    public List<Vector2> tables = new(), columns = new(), dancers = new(), clappers = new(), speakers = new(), plants = new();
    public Vector2[] items;             // לפי הסדר של ItemIds
    public List<(Vector2 a, Vector2 b)> patrols = new();
    public List<Vector2Int> route = new();
    public float tour;

    public Vector2 World(Vector2Int c) => origin + new Vector2(c.x, c.y) * cell;
    public Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.RoundToInt((p.x - origin.x) / cell), Mathf.RoundToInt((p.y - origin.y) / cell));
}

public static class WeddingGenerator
{
    public const float Clearance = 0.48f;       // רדיוס השחקן ועוד קצת
    public const float TableRadius = 1.35f;     // שולחן עם הכיסאות
    public const float ColumnRadius = 0.32f, GuestRadius = 0.28f, StandRadius = 0.35f, SpeakerHalf = 0.32f;
    public const float BarDepth = 2.6f, BarLength = 5.4f, StoolOffset = 0.45f, StoolRadius = 0.2f;
    public const float ChuppahHalf = 1.5f, AisleHalf = 1.3f, AisleLength = 7.5f;
    public const float WaiterReach = 1.7f;      // מרחק ממרכז המלצר שנחשב מסוכן

    // מייצר ובודק: אותו seed נותן תמיד אותו אולם. null = לא נמצא
    public static WeddingData Generate(int seed, WeddingParams p, out int attempts)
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

    static WeddingData Try(System.Random rng, WeddingParams p)
    {
        float hw = p.width / 2f, L = p.length;
        var d = new WeddingData { cell = p.cell, origin = new Vector2(-hw, 0f), chuppah = new Vector2(0f, L - 3f) };
        var start = new Vector2(0f, 1.5f);
        var goal = d.chuppah + Vector2.down * 1f;
        d.barSide = rng.Next(2) * 2 - 1;
        d.bar = new Vector2(d.barSide * hw, Range(rng, 8f, L - 12f));
        var barRect = BarRect(d);
        d.dance = new Rect(Range(rng, -1.5f, 1.5f) - 4f - d.barSide * 0.8f, Range(rng, L * 0.32f, L * 0.42f), 8f, 7f);
        var aisle = Rect.MinMaxRect(-AisleHalf, d.chuppah.y - ChuppahHalf - AisleLength, AisleHalf, d.chuppah.y);
        if (Dist(d.dance, new Vector2(d.bar.x - d.barSide * BarDepth, d.bar.y)) < 1.8f) return null;

        // עמודים: שלושה בכל צד
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 3; i++)
            {
                var c = new Vector2(s * (hw - 3.6f), L * (0.2f + 0.3f * i) + Range(rng, -1f, 1f));
                if (Dist(barRect, c) > 1.6f && Dist(d.dance, c) > 0.8f) d.columns.Add(c);
            }
        if (d.columns.Count < 4) return null;
        for (int s = -1; s <= 1; s += 2) d.speakers.Add(new Vector2(s < 0 ? d.dance.xMin - 0.4f : d.dance.xMax + 0.4f, d.dance.yMax + 0.4f));

        // אורחים שמוחאים כפיים לאורך השביל לחופה
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 5; i++)
                d.clappers.Add(new Vector2(s * (AisleHalf + 0.45f + Range(rng, 0f, 0.25f)), aisle.yMin + 1f + i * 1.15f + Range(rng, -0.15f, 0.15f)));

        // שולחנות
        for (int k = 0; k < 200 && d.tables.Count < p.tables; k++)
        {
            var c = new Vector2(Range(rng, -hw + 2.1f, hw - 2.1f), Range(rng, 3.5f, L - 3f));
            if (Dist(d.dance, c) < TableRadius + 0.7f || Dist(barRect, c) < TableRadius + 1.6f || Dist(aisle, c) < TableRadius + 1.7f) continue;
            if ((c - start).magnitude < 4f || Mathf.Abs(c.x) < 2f && c.y < d.dance.yMin) continue; // רואים את הרחבה מהכניסה
            if (d.tables.Any(t => (t - c).magnitude < TableRadius * 2f + 1.1f)) continue;
            if (d.columns.Any(t => (t - c).magnitude < TableRadius + 1.1f) || d.speakers.Any(t => (t - c).magnitude < TableRadius + 1.1f)) continue;
            d.tables.Add(c);
        }
        if (d.tables.Count < p.tables - 1) return null;

        // רוקדים, עם מקום לעבור ביניהם
        for (int k = 0; k < 200 && d.dancers.Count < p.dancers; k++)
        {
            var c = new Vector2(Range(rng, d.dance.xMin + 0.6f, d.dance.xMax - 0.6f), Range(rng, d.dance.yMin + 0.6f, d.dance.yMax - 0.6f));
            if (d.dancers.All(t => (t - c).magnitude > 1.75f)) d.dancers.Add(c);
        }
        if (d.dancers.Count < p.dancers - 2) return null;

        // עציצים בפינות
        d.plants.AddRange(new[] { new Vector2(-hw + 0.6f, 0.6f), new Vector2(hw - 0.6f, 0.6f), new Vector2(-hw + 0.6f, L - 0.6f), new Vector2(hw - 0.6f, L - 0.6f) });

        d.walk = Grid(d, p);
        d.start = d.Cell(start);
        d.goal = d.Cell(goal);
        var open = GridPath.Reachable(d.walk, d.start);
        if (!open.Contains(d.goal)) return null;

        // פריטים: מקום פנוי מכל הצדדים, רחוקים זה מזה, מההתחלה ומהחופה, ולא באמצע הרחבה
        var spots = open.Select(d.World).Where(c => (c - start).magnitude > p.itemFromStart && (c - d.chuppah).magnitude > 5f && Dist(aisle, c) > 2.4f
            && Dist(d.dance, c) > 0.9f && Mathf.Abs(c.x) < hw - 0.9f && c.y < L - 0.9f && Free(d, c, StandRadius + 0.75f)).OrderBy(c => c.x * 100f + c.y).ToList();
        var items = new List<Vector2>();
        for (int k = 0; k < 120 && items.Count < 3 && spots.Count > 0; k++)
        {
            var c = spots[rng.Next(spots.Count)];
            if (items.All(t => (t - c).magnitude > p.itemDistance)) items.Add(c);
        }
        if (items.Count < 3) return null;
        d.items = items.ToArray();
        d.walk = Grid(d, p);

        // מלצרים: קו ישר פנוי של 5-9 מ', לא ליד פריט, התחלה או חופה
        for (int k = 0; k < 300 && d.patrols.Count < p.waiters; k++)
        {
            var a = d.World(new Vector2Int(rng.Next(d.walk.GetLength(0)), rng.Next(d.walk.GetLength(1))));
            var b = a + (rng.Next(2) == 0 ? Vector2.right : Vector2.up) * Range(rng, 5f, 9f);
            if (!LineFree(d, a, b) || Mathf.Abs(a.x + b.x) / 2f > hw - 3f) continue;       // לא צמוד לקיר: שם אף אחד לא פוגש אותם
            if (Segment(start, a, b) < 4.5f || Segment(d.chuppah, a, b) < 5f || d.items.Any(i => Segment(i, a, b) < 3.2f)) continue;
            if (d.patrols.Any(o => Segment(a, o.a, o.b) < 2.5f || Segment(b, o.a, o.b) < 2.5f || Segment(o.a, a, b) < 2.5f || Segment(o.b, a, b) < 2.5f)) continue;
            if (Segment((a + b) / 2f, new Vector2(0f, aisle.yMin), new Vector2(0f, L)) < 2f) continue;
            d.patrols.Add((a, b));
        }
        return d.patrols.Count < p.waiters ? null : d;
    }

    // ההוכחה: גם כשכל מקום שמלצר יכול להגיע אליו חסום, יש דרך לכל פריט ומשם לחופה
    static bool Valid(WeddingData d, WeddingParams p)
    {
        var open = GridPath.Reachable(d.walk, d.start);
        for (int x = 0; x < d.walk.GetLength(0); x++)
            for (int y = 0; y < d.walk.GetLength(1); y++)
                if (!open.Contains(new Vector2Int(x, y))) d.walk[x, y] = false;     // כיסים סגורים
        if (!open.Contains(d.goal)) return false;

        var danger = Danger(d);
        var safe = GridPath.Reachable(d.walk, d.start, danger);
        if (!safe.Contains(d.goal) || !d.items.All(i => Around(d, i).Any(safe.Contains))) return false;

        d.route = GridPath.Bfs(d.walk, d.start, d.goal);
        d.tour = Tour(d);
        return d.tour >= p.minTour;
    }

    public static HashSet<Vector2Int> Danger(WeddingData d)
    {
        var set = new HashSet<Vector2Int>();
        for (int x = 0; x < d.walk.GetLength(0); x++)
            for (int y = 0; y < d.walk.GetLength(1); y++)
            {
                var c = new Vector2Int(x, y);
                if (d.patrols.Any(o => Segment(d.World(c), o.a, o.b) < WaiterReach)) set.Add(c);
            }
        return set;
    }

    // תאים שמהם נוגעים בפריט
    public static IEnumerable<Vector2Int> Around(WeddingData d, Vector2 item)
    {
        var c = d.Cell(item);
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
            {
                var n = c + new Vector2Int(x, y);
                if (GridPath.Inside(d.walk, n) && d.walk[n.x, n.y] && (d.World(n) - item).magnitude < 1.05f) yield return n;
            }
    }

    // הסיבוב הקצר ביותר: שלושת הפריטים בכל סדר, ואז החופה
    static float Tour(WeddingData d)
    {
        var at = d.items.Select(i => Around(d, i).OrderBy(c => (d.World(c) - i).sqrMagnitude).ThenBy(c => c.x).First()).ToArray();
        float Len(Vector2Int a, Vector2Int b) => (GridPath.Bfs(d.walk, a, b).Count - 1) * d.cell;
        float best = float.MaxValue;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                if (i == j) continue;
                int k = 3 - i - j;
                best = Mathf.Min(best, Len(d.start, at[i]) + Len(at[i], at[j]) + Len(at[j], at[k]) + Len(at[k], d.goal));
            }
        return best;
    }

    // ---------- גאומטריה ----------

    public static Rect BarRect(WeddingData d)
    {
        float inner = d.bar.x - d.barSide * BarDepth;
        return Rect.MinMaxRect(Mathf.Min(inner, d.bar.x), d.bar.y - BarLength / 2f, Mathf.Max(inner, d.bar.x), d.bar.y + BarLength / 2f);
    }

    static bool[,] Grid(WeddingData d, WeddingParams p)
    {
        int w = Mathf.RoundToInt(p.width / p.cell) + 1, l = Mathf.RoundToInt(p.length / p.cell) + 1;
        var walk = new bool[w, l];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < l; y++)
            {
                var c = d.origin + new Vector2(x, y) * p.cell;
                walk[x, y] = Mathf.Abs(c.x) <= p.width / 2f - Clearance && c.y >= Clearance && c.y <= p.length - Clearance && Free(d, c, Clearance);
            }
        return walk;
    }

    // אין מכשול במרחק gap מהנקודה
    static bool Free(WeddingData d, Vector2 c, float gap)
    {
        if (Dist(BarRect(d), c) < gap) return false;
        for (int i = -1; i <= 1; i++) if ((Stool(d, i) - c).magnitude < StoolRadius + gap) return false;
        for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2)
            if ((d.chuppah + new Vector2(x, y) * ChuppahHalf - c).magnitude < 0.1f + gap) return false;
        if ((d.chuppah + Vector2.up * 0.6f - c).magnitude < 0.5f + gap) return false; // הכלה
        bool Near(List<Vector2> list, float r) { foreach (var o in list) if ((o - c).sqrMagnitude < (r + gap) * (r + gap)) return true; return false; }
        if (Near(d.tables, TableRadius) || Near(d.columns, ColumnRadius) || Near(d.dancers, GuestRadius) || Near(d.clappers, GuestRadius) || Near(d.plants, 0.35f)) return false;
        foreach (var s in d.speakers) if (Dist(new Rect(s.x - SpeakerHalf, s.y - SpeakerHalf, SpeakerHalf * 2f, SpeakerHalf * 2f), c) < gap) return false;
        if (d.items != null) foreach (var o in d.items) if ((o - c).magnitude < StandRadius + gap) return false;
        return true;
    }

    public static Vector2 Stool(WeddingData d, int i) => new Vector2(d.bar.x - d.barSide * (BarDepth + StoolOffset), d.bar.y + i * 1.5f);

    static bool LineFree(WeddingData d, Vector2 a, Vector2 b)
    {
        int n = Mathf.CeilToInt((b - a).magnitude / 0.25f);
        for (int i = 0; i <= n; i++)
        {
            var c = d.Cell(Vector2.Lerp(a, b, i / (float)n));
            if (!GridPath.Inside(d.walk, c) || !d.walk[c.x, c.y]) return false;
        }
        return true;
    }

    public static float Dist(Rect r, Vector2 p) => new Vector2(Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax)).magnitude;

    public static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return (p - a - ab * t).magnitude;
    }
}
