using System.Collections.Generic;
using UnityEngine;

public enum Tile { Blocked, Floor, Hole }

public class LevelData
{
    public int width, height;
    public Tile[,] grid; // [x, y]
    public Vector2Int start, goal;
    public List<Vector2Int> path;
    public List<List<Vector2Int>> hazards;
    public List<Vector2Int> holes = new List<Vector2Int>();
}

public static class LevelGenerator
{
    static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    // Generate-and-test: בונים מועמד, בודקים, ואם נכשל מנסים שוב עם אותו RNG
    public static LevelData Generate(int seed, GeneratorParams p, out int attempts)
    {
        var rng = new System.Random(seed);
        for (attempts = 1; attempts <= p.maxAttempts; attempts++)
        {
            var lvl = GenerateOnce(rng, p);
            if (lvl != null && Validate(lvl, p)) return lvl;
        }
        return null;
    }

    static LevelData GenerateOnce(System.Random rng, GeneratorParams p)
    {
        var lvl = new LevelData
        {
            width = p.width, height = p.height,
            grid = new Tile[p.width, p.height], // ברירת מחדל: Blocked
            start = new Vector2Int(0, rng.Next(p.height)),
            goal = new Vector2Int(p.width - 1, rng.Next(p.height)),
            hazards = new List<List<Vector2Int>>()
        };

        // 1) golden path
        lvl.path = GoldenPath(rng, p, lvl.start, lvl.goal);
        if (lvl.path == null) return null;
        foreach (var c in lvl.path) lvl.grid[c.x, c.y] = Tile.Floor;

        // 2) שטחים פתוחים
        for (int x = 0; x < p.width; x++)
            for (int y = 0; y < p.height; y++)
                if (lvl.grid[x, y] == Tile.Blocked && rng.NextDouble() < p.openRate)
                    lvl.grid[x, y] = Tile.Floor;

        // 3) סכנות: סיור של 3 משבצות לרוחב המסלול
        var idxs = new List<int>();
        for (int i = 3; i < lvl.path.Count - 3; i++) idxs.Add(i);
        Shuffle(rng, idxs);
        var taken = new List<int>();
        foreach (int i in idxs)
        {
            if (lvl.hazards.Count == p.hazards) break;
            if (taken.Exists(t => Mathf.Abs(i - t) < 4)) continue;

            Vector2Int a = lvl.path[i - 1], b = lvl.path[i];
            var perp = new Vector2Int(-(b.y - a.y), b.x - a.x);
            var patrol = new List<Vector2Int>();
            for (int k = -1; k <= 1; k++)
            {
                var c = b + perp * k;
                if (InBounds(p.width, p.height, c)) patrol.Add(c);
            }
            if (patrol.Count < 2) continue;

            foreach (var c in patrol) lvl.grid[c.x, c.y] = Tile.Floor;
            lvl.hazards.Add(patrol);
            taken.Add(i);
        }
        if (lvl.hazards.Count != p.hazards) return null;

        // 4) בורות: ליד המסלול ולא עליו. בלי בורות אין קריאות ל-rng, כך שה-seeds הקיימים לא משתנים
        return p.holes <= 0 || PlaceHoles(rng, p, lvl) ? lvl : null;
    }

    static bool PlaceHoles(System.Random rng, GeneratorParams p, LevelData lvl)
    {
        var keep = new HashSet<Vector2Int>(lvl.path) { lvl.start, lvl.goal };
        foreach (var h in lvl.hazards) keep.UnionWith(h);
        foreach (var n in Neighbors(p.width, p.height, lvl.start)) keep.Add(n);

        var options = new List<Vector2Int>();
        foreach (var c in lvl.path)
            foreach (var n in Neighbors(p.width, p.height, c))
                if (!keep.Contains(n) && !options.Contains(n)) options.Add(n);
        if (options.Count < p.holes) return false;
        Shuffle(rng, options);
        for (int i = 0; i < p.holes; i++)
        {
            lvl.grid[options[i].x, options[i].y] = Tile.Hole;
            lvl.holes.Add(options[i]);
        }
        return true;
    }

    // הליכה אקראית שלא נוגעת בעצמה, עם הטיה לכיוון היעד
    static List<Vector2Int> GoldenPath(System.Random rng, GeneratorParams p, Vector2Int start, Vector2Int goal)
    {
        for (int tryNo = 0; tryNo < 100; tryNo++)
        {
            var path = new List<Vector2Int> { start };
            var seen = new HashSet<Vector2Int> { start };
            var cur = start;
            while (cur != goal)
            {
                var opts = new List<Vector2Int>();
                var weights = new List<double>();
                foreach (var n in Neighbors(p.width, p.height, cur))
                {
                    if (seen.Contains(n)) continue;
                    bool touches = false;
                    foreach (var m in Neighbors(p.width, p.height, n))
                        if (m != cur && seen.Contains(m)) { touches = true; break; }
                    if (touches) continue;
                    opts.Add(n);
                    weights.Add(Manhattan(n, goal) < Manhattan(cur, goal) ? 3.0 : 1.0);
                }
                if (opts.Count == 0) break;
                cur = opts[WeightedIndex(rng, weights)];
                path.Add(cur);
                seen.Add(cur);
            }
            if (cur == goal) return path;
        }
        return null;
    }

    static bool Validate(LevelData lvl, GeneratorParams p)
    {
        var route = Bfs(lvl, null);
        if (route == null || route.Count - 1 < p.minPathLength) return false;
        // כל סכנה חוסמת כל מסלול, כך שהשחקן חייב להתמודד איתה (גם אם יעבור על שפת בור)
        foreach (var h in lvl.hazards)
            if (Bfs(lvl, new HashSet<Vector2Int>(h), true) != null) return false;
        return true;
    }

    // בור הוא לא רצפה: מסלול שנמצא כאן אפשר ללכת בלי לגעת בבור. overHoles = גם מעל בורות
    public static List<Vector2Int> Bfs(LevelData lvl, HashSet<Vector2Int> blocked, bool overHoles = false)
    {
        var prev = new Dictionary<Vector2Int, Vector2Int> { [lvl.start] = lvl.start };
        var q = new Queue<Vector2Int>();
        q.Enqueue(lvl.start);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            if (c == lvl.goal)
            {
                var route = new List<Vector2Int> { c };
                while (c != lvl.start) { c = prev[c]; route.Add(c); }
                route.Reverse();
                return route;
            }
            foreach (var n in Neighbors(lvl.width, lvl.height, c))
                if (!prev.ContainsKey(n) && (lvl.grid[n.x, n.y] == Tile.Floor || overHoles && lvl.grid[n.x, n.y] == Tile.Hole) &&
                    (blocked == null || !blocked.Contains(n)))
                {
                    prev[n] = c;
                    q.Enqueue(n);
                }
        }
        return null;
    }

    static IEnumerable<Vector2Int> Neighbors(int w, int h, Vector2Int c)
    {
        foreach (var d in Dirs)
            if (InBounds(w, h, c + d)) yield return c + d;
    }

    static bool InBounds(int w, int h, Vector2Int c) => c.x >= 0 && c.x < w && c.y >= 0 && c.y < h;
    static int Manhattan(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    static int WeightedIndex(System.Random rng, List<double> w)
    {
        double total = 0;
        foreach (var x in w) total += x;
        double r = rng.NextDouble() * total;
        for (int i = 0; i < w.Count; i++) { r -= w[i]; if (r < 0) return i; }
        return w.Count - 1;
    }

    static void Shuffle<T>(System.Random rng, List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
