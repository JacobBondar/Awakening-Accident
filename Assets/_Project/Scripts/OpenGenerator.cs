using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// שטח פתוח: רוב המשבצות פנויות, ומכשולים פזורים. לילות 1 (פארק), 3 (גיוס), 4 (חתונה).
// X = רוחב, Y = אורך (ההתקדמות: מתחילים ב-y נמוך, היעד ב-y גבוה)
[Serializable]
public class OpenParams
{
    public int width = 12, length = 16;
    [Range(0f, 0.5f)] public float obstacleRate = 0.2f;
    public int pois = 6;            // נקודות עניין: תחנות של סכנה, או פריטים לאיסוף
    public int minPoiDistance = 3;  // משבצות, בין נקודות ומההתחלה
    public int holes = 3;
    public int patrols;             // קווי סיור ישרים (Hazard)
    public int wallRows;            // שורות קיר לרוחב, עם 1-2 פתחים
    public int minPath = 18;        // אורך המסלול הקצר מההתחלה ליעד
    public int maxAttempts = 500;
}

[Flags]
public enum OpenRule
{
    None = 0,
    AllDangersBlocked = 1,  // היעד וכל הנקודות נגישים גם כשכל משבצות הסיור חסומות
    AnyOneSpotBlocked = 2   // בכל מקום שבו סכנה אחת תעמוד (3x3 משבצות), יש דרך שעוקפת אותה
}

public struct WallRun { public int y, x0, x1; } // משבצות x0..x1 בשורה y הן קיר

public class OpenData
{
    public bool[,] walk;            // false = מכשול, קיר או בור
    public Vector2Int start, goal;
    public List<Vector2Int> pois = new(), holes = new(), route = new();
    public List<List<Vector2Int>> patrols = new();
    public List<WallRun> walls = new();
    public bool IsWall(Vector2Int c) => walls.Any(w => w.y == c.y && c.x >= w.x0 && c.x <= w.x1);
}

public static class OpenGenerator
{
    // מייצר ובודק: אותו seed נותן תמיד אותו שלב. null = לא נמצא שלב תקין
    public static OpenData Generate(int seed, OpenParams p, OpenRule rule, out int attempts)
    {
        var rng = new System.Random(seed);
        for (attempts = 1; attempts <= p.maxAttempts; attempts++)
        {
            var d = Try(rng, p);
            if (d != null && Valid(d, p, rule)) return d;
        }
        return null;
    }

    static int Cheb(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

    static OpenData Try(System.Random rng, OpenParams p)
    {
        var d = new OpenData { walk = new bool[p.width, p.length] };
        d.start = new Vector2Int(rng.Next(1, p.width - 1), 0);
        d.goal = new Vector2Int(rng.Next(1, p.width - 1), p.length - 1);
        bool Clear(Vector2Int c) => Cheb(c, d.start) <= 1 || Cheb(c, d.goal) <= 1;

        // שורות קיר: מחלקות את האורך לחלקים שווים בערך
        for (int i = 0; i < p.wallRows; i++)
        {
            int y = Mathf.RoundToInt((i + 1) * (p.length - 1f) / (p.wallRows + 1)) + rng.Next(-1, 2);
            var gaps = new HashSet<int>();
            for (int g = rng.Next(1, 3); g > 0; g--) { int x = rng.Next(0, p.width - 1); gaps.Add(x); gaps.Add(x + 1); } // פתח ברוחב 2
            for (int x = 0; x < p.width; x++)
            {
                if (gaps.Contains(x)) continue;
                int x0 = x;
                while (x + 1 < p.width && !gaps.Contains(x + 1)) x++;
                d.walls.Add(new WallRun { y = y, x0 = x0, x1 = x });
            }
        }

        for (int x = 0; x < p.width; x++)
            for (int y = 0; y < p.length; y++)
            {
                var c = new Vector2Int(x, y);
                bool nearWall = d.walls.Any(w => Mathf.Abs(w.y - y) == 1); // לא סותמים את הפתחים
                d.walk[x, y] = !d.IsWall(c) && (Clear(c) || rng.NextDouble() >= p.obstacleRate * (nearWall ? 0.3f : 1f));
            }

        var route = GridPath.Bfs(d.walk, d.start, d.goal);
        if (route == null) return null;

        // כיסים סגורים מתמלאים במכשולים
        var open = GridPath.Reachable(d.walk, d.start);
        for (int x = 0; x < p.width; x++)
            for (int y = 0; y < p.length; y++)
                if (!open.Contains(new Vector2Int(x, y))) d.walk[x, y] = false;

        // בורות: קרוב לדרך הישרה, כדי שהם ישנו משהו. אחר כך בודקים מחדש שיש דרך
        var spots = Shuffle(open.Where(c => Cheb(c, d.start) > 2 && Cheb(c, d.goal) > 2 && !d.IsWall(c) && !d.walls.Any(w => Mathf.Abs(w.y - c.y) <= 1)
            && route.Any(r => Cheb(r, c) <= 1)), rng);
        foreach (var c in spots)
        {
            if (d.holes.Count >= p.holes) break;
            if (d.holes.Any(h => Cheb(h, c) <= 3)) continue;
            d.holes.Add(c);
            d.walk[c.x, c.y] = false;
        }
        if (d.holes.Count < p.holes) return null;
        d.route = GridPath.Bfs(d.walk, d.start, d.goal);
        if (d.route == null) return null;

        // סיורים: קו ישר של 3-5 משבצות פנויות
        foreach (var c in Shuffle(open, rng))
        {
            if (d.patrols.Count >= p.patrols) break;
            var dir = rng.Next(2) == 0 ? Vector2Int.right : Vector2Int.up;
            var line = new List<Vector2Int>();
            for (int k = 0; k < 5; k++)
            {
                var n = c + dir * k;
                if (!GridPath.Inside(d.walk, n) || !d.walk[n.x, n.y] || Cheb(n, d.start) <= 3 || Cheb(n, d.goal) <= 2) break;
                line.Add(n);
            }
            if (line.Count < 3 || d.patrols.Any(o => o.Any(a => line.Any(b => Cheb(a, b) <= 1)))) continue;
            d.patrols.Add(line);
        }
        if (d.patrols.Count < p.patrols) return null;

        // נקודות עניין: פנויות, ליד מכשול, רחוקות זו מזו, מההתחלה ומהיעד
        foreach (var c in Shuffle(open, rng))
        {
            if (d.pois.Count >= p.pois) break;
            if (!d.walk[c.x, c.y] || Cheb(c, d.start) <= Mathf.Max(3, p.minPoiDistance) || Cheb(c, d.goal) <= 2) continue;
            if (d.pois.Any(o => Cheb(o, c) < p.minPoiDistance) || d.patrols.Any(o => o.Contains(c))) continue;
            if (!GridPath.Dirs.Any(k => GridPath.Inside(d.walk, c + k) && !d.walk[c.x + k.x, c.y + k.y] && !d.holes.Contains(c + k))) continue;
            d.pois.Add(c);
        }
        return d.pois.Count < p.pois ? null : d;
    }

    // ההוכחה שאפשר לסיים. מכשולים ובורות הם קירות
    static bool Valid(OpenData d, OpenParams p, OpenRule rule)
    {
        if (d.route.Count - 1 < p.minPath) return false;
        var open = GridPath.Reachable(d.walk, d.start);
        if (!d.pois.All(open.Contains)) return false;

        if ((rule & OpenRule.AllDangersBlocked) != 0)
        {
            var safe = GridPath.Reachable(d.walk, d.start, new HashSet<Vector2Int>(d.patrols.SelectMany(x => x)));
            if (!safe.Contains(d.goal) || !d.pois.All(safe.Contains)) return false;
        }
        if ((rule & OpenRule.AnyOneSpotBlocked) != 0)
            foreach (var c in open)
            {
                if (Cheb(c, d.start) <= 2 || Cheb(c, d.goal) <= 2) continue;
                var around = new HashSet<Vector2Int>();
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) around.Add(c + new Vector2Int(x, y));
                if (GridPath.Bfs(d.walk, d.start, d.goal, around) == null) return false;
            }
        return true;
    }

    static List<T> Shuffle<T>(IEnumerable<T> items, System.Random rng)
    {
        var list = items.ToList();
        for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        return list;
    }
}
