using System.Collections.Generic;
using UnityEngine;

// רשת הליכה בעולם: תא [x,y] במרכז origin + (x, 0, y) * cell
public class WalkGrid
{
    public bool[,] walk;
    public Vector3 origin;
    public float cell;

    public Vector3 World(Vector2Int c) => origin + new Vector3(c.x, 0f, c.y) * cell;

    public Vector2Int Cell(Vector3 p) => new Vector2Int(
        Mathf.Clamp(Mathf.RoundToInt((p.x - origin.x) / cell), 0, walk.GetLength(0) - 1),
        Mathf.Clamp(Mathf.RoundToInt((p.z - origin.z) / cell), 0, walk.GetLength(1) - 1));

    // המשבצת הפנויה הקרובה ביותר
    public Vector2Int Nearest(Vector3 p)
    {
        Vector2Int c = Cell(p), best = c;
        if (walk[c.x, c.y]) return c;
        float d = float.MaxValue;
        for (int x = 0; x < walk.GetLength(0); x++)
            for (int y = 0; y < walk.GetLength(1); y++)
            {
                if (!walk[x, y]) continue;
                float e = (World(new Vector2Int(x, y)) - p).sqrMagnitude;
                if (e < d) { d = e; best = new Vector2Int(x, y); }
            }
        return best;
    }
}

public static class GridPath
{
    public static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.left, Vector2Int.down };

    public static bool Inside(bool[,] walk, Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < walk.GetLength(0) && c.y < walk.GetLength(1);

    // המסלול הקצר מ-a ל-b, כולל שניהם, בארבעה כיוונים. null = אין
    public static List<Vector2Int> Bfs(bool[,] walk, Vector2Int a, Vector2Int b, HashSet<Vector2Int> blocked = null)
    {
        var from = Flood(walk, a, b, blocked);
        if (!from.ContainsKey(b)) return null;
        var path = new List<Vector2Int> { b };
        while (path[^1] != a) path.Add(from[path[^1]]);
        path.Reverse();
        return path;
    }

    // מקצר מסלול לקווים ישרים: מדלג לנקודה הרחוקה ביותר שהדרך אליה פנויה (רצועה ברוחב 2*radius מטרים)
    public static List<Vector3> Smooth(WalkGrid g, List<Vector2Int> path, float radius)
    {
        var r = new List<Vector3>();
        for (int i = 0; i < path.Count - 1;)
        {
            int j = path.Count - 1;
            while (j > i + 1 && !Clear(g, g.World(path[i]), g.World(path[j]), radius)) j--;
            r.Add(g.World(path[j]));
            i = j;
        }
        return r;
    }

    public static bool Clear(WalkGrid g, Vector3 a, Vector3 b, float radius)
    {
        Vector3 d = b - a, n = Vector3.Cross(Vector3.up, d).normalized * radius;
        int steps = Mathf.CeilToInt(d.magnitude / 0.25f);
        for (int i = 0; i <= steps; i++)
            for (int s = -1; s <= 1; s++)
            {
                var c = g.Cell(a + d * i / Mathf.Max(1, steps) + n * s);
                if (!g.walk[c.x, c.y]) return false;
            }
        return true;
    }

    public static HashSet<Vector2Int> Reachable(bool[,] walk, Vector2Int from, HashSet<Vector2Int> blocked = null) =>
        new HashSet<Vector2Int>(Flood(walk, from, null, blocked).Keys);

    static Dictionary<Vector2Int, Vector2Int> Flood(bool[,] walk, Vector2Int a, Vector2Int? stop, HashSet<Vector2Int> blocked)
    {
        var from = new Dictionary<Vector2Int, Vector2Int>();
        if (!Inside(walk, a) || !walk[a.x, a.y] || (blocked != null && blocked.Contains(a))) return from;
        var q = new Queue<Vector2Int>();
        from[a] = a;
        q.Enqueue(a);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            if (stop.HasValue && c == stop.Value) break;
            foreach (var d in Dirs)
            {
                var n = c + d;
                if (!Inside(walk, n) || !walk[n.x, n.y] || from.ContainsKey(n) || (blocked != null && blocked.Contains(n))) continue;
                from[n] = c;
                q.Enqueue(n);
            }
        }
        return from;
    }
}

// כל דבר שהורג במגע וזז. השחקן האוטומטי של הבדיקות מתרחק ממנו
public interface IDanger
{
    Vector3 DangerPoint { get; }
    float DangerRadius { get; }   // מטרים שבהם המגע כבר אפשרי
}
