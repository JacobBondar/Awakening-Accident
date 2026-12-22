using UnityEngine;

// החשבון של הנסיעה בליל 7, בלי מצב ובלי אובייקטים: הכול נגזר מהמרחק שנסענו (z), ולכן אין מה לאפס ואין מה שיברח בזמן Pause.
// כל התנועה נוסעת כגוש אחד לאט מאיתנו. LaneData נמצא במרחק יחסי: rel = כמה התקדמנו מול הגוש.
public class TrafficRun
{
    public readonly LaneData data;
    readonly LaneParams p;
    readonly float ratio;           // מהירות יחסית / המהירות שלנו

    const float Droop = 0.38f;
    const float Close = 0.16f, Open = 0.24f; // שניות: העיניים נעצמות ונפתחות. בתוך זמן העצימה שהמחולל הוכיח

    public TrafficRun(LaneData data, LaneParams p, float playerSpeed)
    {
        this.data = data;
        this.p = p;
        ratio = p.speed / playerSpeed;
    }

    public float Rel(float z) => z * ratio;
    public float RowZ(int row, float z) => data.z[row] + z * (1f - ratio);  // איפה השורה עכשיו, במטרים מההתחלה
    public float RoadLength => data.length / ratio;                         // כמה כביש צריך כדי לעבור את כולם

    // השורה הראשונה שעוד לא עברנו לגמרי (כולל אורך שתי המכוניות)
    public int Row(float z) => data.NextRow(Rel(z) - p.depth * 0.5f);

    // 0 = עיניים פקוחות, 1 = עצומות. מתחיל כשעברנו את השורה הקודמת, כך שאחרי הפתיחה נשאר זמן להגיב ולעבור נתיב
    public float Lids(float z)
    {
        int row = Row(z);
        if (row == 0 || row >= data.rows.Count) return 0f;
        float t = (Rel(z) - data.z[row - 1] - p.depth * 0.5f) / p.speed, total = data.blackout[row];
        if (total <= 0f) // בלי עצימה: רק עפעפיים כבדים, יותר ויותר ככל שמתקדמים. הכביש נשאר גלוי
            return Droop * z / RoadLength * Mathf.Sin(Mathf.Clamp01(t / 1.6f) * Mathf.PI);
        if (t >= total) return 0f;
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(t / Close, (total - t) / Open));
    }

    // האם המכונית (x, חצי רוחב, חצי אורך) נגעה במישהו בדרך מ-z0 ל-z1. lane = במי
    public bool Hits(float x, float z0, float z1, float halfWidth, float halfLength, LaneMotion lanes, Vector3 carSize, out int row, out int lane)
    {
        lane = -1;
        row = Row(z0);
        if (row >= data.rows.Count) return false;
        for (int l = 0; l < lanes.lanes; l++)
        {
            if (data.rows[row][l] == LaneCell.Free) continue;
            if (!LaneObstacle.Overlaps(x, 0f, Rel(z0), Rel(z1), halfWidth, halfLength, lanes.LaneX(l), data.z[row], carSize)) continue;
            lane = l;
            return true;
        }
        return false;
    }
}
