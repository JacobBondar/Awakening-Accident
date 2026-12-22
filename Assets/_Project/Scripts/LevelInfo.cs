using System.Collections.Generic;
using UnityEngine;

// מקום מסתור לצל. את הצד שממנו מציצים בוחר ShadowFigure לפי איפה שהשחקן עומד
[System.Serializable]
public struct CoverSpot
{
    public enum Kind { Trunk, Corner, Over }
    public Kind kind;
    public Vector3 point;      // Trunk: מרכז הגזע. Corner: פינת הבלוק. Over: אמצע הקצה העליון של גדר או קיר, על הקרקע
    public Vector3 a, b;       // Corner: כיווני שתי הפאות (החוצה מהבלוק). Over: a = הצד של השחקן
    public float size;         // Trunk: רדיוס. Over: גובה הגדר
    public float arc;          // המיקום לאורך המסלול
}

public class LevelInfo : MonoBehaviour
{
    public Transform spawnPoint;
    public List<Vector3> route = new(); // מרכזי המשבצות של המסלול הקצר מההתחלה ליעד, בעולם. בשלב ידני: ריק
    public List<CoverSpot> cover = new(); // מקומות מסתור לצל
    public bool crowded;                  // מקום סגור וצפוף: הצל מציץ מקרוב יותר

    // רשתות הליכה (קומה אחת או יותר) והחיבורים ביניהן (מדרגות). למסלולי סכנות ולשחקן האוטומטי
    [System.NonSerialized] public List<WalkGrid> grids = new();
    [System.NonSerialized] public List<(Vector3 a, Vector3 b)> links = new();
    [System.NonSerialized] public List<Bounds> crowns = new(); // צמרות: אין להן Collider, אבל הן מסתירות את הצל

    // ---------- מסתורים (בעולם). שלב עם מסלול ממלא גם arc ----------

    public void AddTrunk(Vector3 center, float radius) => Add(new CoverSpot { kind = CoverSpot.Kind.Trunk, point = center, size = radius });
    public void AddCorner(Vector3 corner, Vector3 faceA, Vector3 faceB) => Add(new CoverSpot { kind = CoverSpot.Kind.Corner, point = corner, a = faceA, b = faceB });
    public void AddOver(Vector3 edge, Vector3 towardPlayer, float height) => Add(new CoverSpot { kind = CoverSpot.Kind.Over, point = edge, a = towardPlayer, size = height });

    // ארבע הפינות של תיבה (רכב, ארון, בלוק בצד הדרך)
    public void AddBox(Bounds b)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                AddCorner(new Vector3(b.center.x + b.extents.x * x, b.min.y, b.center.z + b.extents.z * z), Vector3.right * x, Vector3.forward * z);
    }

    void Add(CoverSpot s)
    {
        s.arc = ArcAt(s.point);
        cover.Add(s);
    }

    // ---------- מרחק לאורך המסלול ----------

    float[] cumulative;

    float[] Arcs
    {
        get
        {
            if (cumulative != null && cumulative.Length == route.Count) return cumulative;
            cumulative = new float[route.Count];
            for (int i = 1; i < route.Count; i++) cumulative[i] = cumulative[i - 1] + Vector3.Distance(route[i - 1], route[i]);
            return cumulative;
        }
    }

    public float RouteLength => route.Count < 2 ? 0f : Arcs[route.Count - 1];

    // המרחק לאורך המסלול של הנקודה הקרובה ביותר ל-p. בלי מסלול: 0
    public float ArcAt(Vector3 p)
    {
        float best = float.MaxValue, arc = 0f;
        for (int i = 0; i < route.Count - 1; i++)
        {
            Vector3 ab = route[i + 1] - route[i], ap = p - route[i];
            ab.y = ap.y = 0f;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
            float d = (ap - ab * t).sqrMagnitude;
            if (d < best) { best = d; arc = Mathf.Lerp(Arcs[i], Arcs[i + 1], t); }
        }
        return arc;
    }

    public Vector3 PointAt(float arc)
    {
        if (route.Count == 0) return transform.position;
        for (int i = 0; i < route.Count - 1; i++)
            if (arc <= Arcs[i + 1])
                return Vector3.Lerp(route[i], route[i + 1], Mathf.InverseLerp(Arcs[i], Arcs[i + 1], arc));
        return route[^1];
    }
}
