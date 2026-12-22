using System;
using System.Collections.Generic;
using UnityEngine;

// שורות מכשולים על מסלול של נתיבים (ליל 2: אופניים, ליל 7: תנועה). Low = אפשר לקפוץ מעליו
public enum LaneCell { Free, Low, Blocked }

[Serializable]
public class LaneParams
{
    public int lanes = 3;
    public float length = 400f;                     // מטרים מההתחלה עד היעד
    public float startClear = 32f, endClear = 26f;  // בלי מכשולים בהתחלה ובסוף
    public float minGap = 13f, maxGap = 20f;        // בין שורה לשורה
    public float depth = 1.2f;                      // אורך המכשול העמוק ביותר (מכונית: 4.5)

    [Header("Proof (the fastest moment of the night)")]
    public float speed = 11f;                       // המהירות הגבוהה ביותר. מול תנועה: מהירות יחסית
    public float laneChange = 0.28f;                // שניות לנתיב אחד
    public float reaction = 0.45f;
    public float airTime = 0.62f;

    [Header("Content")]
    public bool allowLow = true;
    [Range(0f, 1f)] public float lowRate = 0.35f;   // מכשול נמוך במקום חסום
    [Range(0f, 1f)] public float gateRate = 0.12f;  // שורה מלאה, שחייבים לקפוץ מעליה
    public float warmup = 0.15f;                    // החלק הראשון של המסלול: מכשול אחד בשורה
    [Range(0f, 1f)] public float blackoutRate;      // ליל 7: עיניים נעצמות לפני השורה
    public float blackoutMin = 0.4f, blackoutMax = 0.7f;
    public int maxStraight = 3;                     // אין נתיב שפנוי יותר שורות ברצף: אי אפשר לנצח בלי לזוז. 0 = בלי
    public int maxAttempts = 500;
}

public class LaneData
{
    public readonly List<float> z = new List<float>();              // מרחק השורה מההתחלה
    public readonly List<LaneCell[]> rows = new List<LaneCell[]>();
    public readonly List<float> blackout = new List<float>();       // שניות של עיניים עצומות לפני השורה. 0 = אין
    public readonly List<int> safeLane = new List<int>();           // מסלול פתרון אחד, עם הכי מעט פעולות
    public float length;

    // השורה הראשונה שעוד לא עברנו. rows.Count = אין יותר
    public int NextRow(float at)
    {
        int i = 0;
        while (i < z.Count && z[i] < at) i++;
        return i;
    }
}

// Generate-and-test: מגרילים שורות, ומוכיחים שמכל מצב שאפשר להגיע אליו (שורה, נתיב) יש המשך חוקי עד הסוף.
// לכן בחירה מוקדמת אף פעם לא לוכדת את השחקן, גם במהירות הגבוהה ביותר.
public static class LaneGenerator
{
    public static LaneData Generate(int seed, LaneParams p, out int attempts)
    {
        var rng = new System.Random(seed);
        for (attempts = 1; attempts <= p.maxAttempts; attempts++)
        {
            var d = Roll(rng, p);
            if (Validate(d, p)) return d;
        }
        return null;
    }

    static float Range(System.Random rng, float a, float b) => a + (b - a) * (float)rng.NextDouble();

    static LaneData Roll(System.Random rng, LaneParams p)
    {
        var d = new LaneData { length = p.length };
        for (float z = p.startClear; z <= p.length - p.endClear; z += Range(rng, p.minGap, p.maxGap))
        {
            float progress = z / p.length;
            int n = progress < p.warmup ? 1 : rng.NextDouble() < 0.35f + 0.35f * progress ? p.lanes - 1 : 1;
            if (p.allowLow && progress >= p.warmup && rng.NextDouble() < p.gateRate) n = p.lanes;

            var row = new LaneCell[p.lanes];
            var order = new int[p.lanes];
            for (int i = 0; i < p.lanes; i++) order[i] = i;
            for (int i = p.lanes - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int i = 0; i < n; i++)
                row[order[i]] = p.allowLow && rng.NextDouble() < p.lowRate ? LaneCell.Low : LaneCell.Blocked;
            if (n == p.lanes) row[order[0]] = LaneCell.Low; // אף פעם לא שורה חסומה לגמרי

            d.z.Add(z);
            d.rows.Add(row);
            d.blackout.Add(rng.NextDouble() < p.blackoutRate ? Range(rng, p.blackoutMin, p.blackoutMax) : 0f);
        }
        return d;
    }

    // האם מספיקים לעבור מנתיב לנתיב בין שתי שורות. לפני מכשול נמוך צריך גם זמן לנחות מהקודם ולקפוץ
    public static bool CanMove(LaneData d, LaneParams p, int row, int from, int to)
    {
        LaneCell cell = d.rows[row][to];
        if (cell == LaneCell.Blocked) return false;
        float gap = d.z[row] - (row > 0 ? d.z[row - 1] : 0f) - p.depth;
        float need = Mathf.Abs(to - from) * p.laneChange + p.reaction + d.blackout[row];
        if (cell == LaneCell.Low) need += p.airTime;
        return need <= gap / p.speed;
    }

    static bool Validate(LaneData d, LaneParams p)
    {
        int n = d.rows.Count;
        if (n == 0) return false;

        if (p.maxStraight > 0)
            for (int lane = 0; lane < p.lanes; lane++)
                for (int i = 0, run = 0; i < n; i++)
                {
                    run = d.rows[i][lane] == LaneCell.Free ? run + 1 : 0;
                    if (run > p.maxStraight) return false;
                }

        // קדימה: כל מצב שאפשר להגיע אליו חייב המשך. באותו מעבר: הדרך הזולה ביותר מהנתיב האמצעי
        var reach = new bool[p.lanes];
        var cost = new float[p.lanes];
        var from = new int[n, p.lanes];
        for (int l = 0; l < p.lanes; l++) { reach[l] = true; cost[l] = l == p.lanes / 2 ? 0f : float.MaxValue; }
        for (int i = 0; i < n; i++)
        {
            var next = new bool[p.lanes];
            var nextCost = new float[p.lanes];
            for (int l = 0; l < p.lanes; l++) nextCost[l] = float.MaxValue;
            for (int a = 0; a < p.lanes; a++)
            {
                if (!reach[a]) continue;
                bool any = false;
                for (int b = 0; b < p.lanes; b++)
                {
                    if (!CanMove(d, p, i, a, b)) continue;
                    any = next[b] = true;
                    if (cost[a] == float.MaxValue) continue;
                    float c = cost[a] + Mathf.Abs(b - a) + (d.rows[i][b] == LaneCell.Low ? 0.6f : 0f);
                    if (c < nextCost[b]) { nextCost[b] = c; from[i, b] = a; }
                }
                if (!any) return false;
            }
            reach = next;
            cost = nextCost;
        }

        int best = 0;
        for (int l = 1; l < p.lanes; l++) if (cost[l] < cost[best]) best = l;
        if (cost[best] == float.MaxValue) return false;
        d.safeLane.Clear();
        for (int i = n - 1; i >= 0; i--) { d.safeLane.Add(best); best = from[i, best]; }
        d.safeLane.Reverse();
        return true;
    }
}
