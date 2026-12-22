using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// החישובים של לילה 3 מעל OpenData, בלי GameObjects: איפה השער, איפה הפתחים, ואיזו דרך עוקפת את כל הסיורים
public static class EnlistLayout
{
    // שורת הקיר השנייה היא חומת הבסיס. לפניה רחוב, אחריה שטח הכינוס
    public static int GateRow(OpenData d)
    {
        var rows = Rows(d);
        return rows.Count > 1 ? rows[1] : rows.Count > 0 ? rows[0] : d.walk.GetLength(1) / 3;
    }

    public static List<int> Rows(OpenData d) => d.walls.Select(w => w.y).Distinct().OrderBy(y => y).ToList();

    // רצפי המשבצות שאינן קיר בשורת קיר
    public static List<(int x0, int x1)> Gaps(OpenData d, int y)
    {
        var list = new List<(int, int)>();
        int w = d.walk.GetLength(0);
        for (int x = 0; x < w; x++)
        {
            if (d.IsWall(new Vector2Int(x, y))) continue;
            int from = x;
            while (x + 1 < w && !d.IsWall(new Vector2Int(x + 1, y))) x++;
            list.Add((from, x));
        }
        return list;
    }

    // הדרך של המתגייסים שרצים לפנים: לא חוצה אף סיור. OpenRule.AllDangersBlocked מבטיח שהיא קיימת
    public static List<Vector2Int> SafeRoute(OpenData d) =>
        GridPath.Bfs(d.walk, d.start, d.goal, new HashSet<Vector2Int>(d.patrols.SelectMany(p => p))) ?? d.route;

    // אותה רשת, כשהסיורים חסומים: לקיצור המסלול לקווים ישרים
    public static bool[,] SafeWalk(OpenData d)
    {
        var walk = (bool[,])d.walk.Clone();
        foreach (var c in d.patrols.SelectMany(p => p)) walk[c.x, c.y] = false;
        return walk;
    }
}
