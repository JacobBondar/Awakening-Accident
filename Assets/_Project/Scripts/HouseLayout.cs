using System.Collections.Generic;
using UnityEngine;

public enum RoomId { Hall, Living, Dining, Kitchen, Study, Landing, Bedroom, Son, Bathroom, Storage }
public enum WallSide { South, North, West, East }

// פתח בקיר: דלת (עד הרצפה, בלי דלת עצמה) או חלון. at = הקואורדינטה בעולם לאורך הקיר
public struct HouseOpening
{
    public WallSide side;
    public float at, width, bottom, top;
    public bool window;
    public float Min => at - width / 2f;
    public float Max => at + width / 2f;
}

public class HouseRoom
{
    public RoomId id;
    public int floor;
    public Rect rect;                    // לפי קווי האמצע של הקירות. x = X, ‏y = Z
    public HouseOpening[] openings;
    public Rect Inner => Rect.MinMaxRect(rect.xMin + HouseLayout.Half, rect.yMin + HouseLayout.Half, rect.xMax - HouseLayout.Half, rect.yMax - HouseLayout.Half);
    public Vector3 Center => new Vector3(rect.center.x, floor * HouseLayout.Storey, rect.center.y);
}

// חתיכת קיר: תיבה לא מסובבת. y יחסית לרצפה של הקומה
public struct WallBox
{
    public Rect plan;
    public float y0, y1;
    public WallSide side;
}

// הבית הקבוע של 2023, במטרים. אותו תכנון משמש את הבנייה (Stage11Night6Builder), את ה-Generator ואת הבדיקות.
// כל חדר מחזיק את החצי הפנימי של הקירות שלו: לכל חדר צבע משלו, ואין שתי פאות נראות באותו מישור.
public static class HouseLayout
{
    public const float Width = 14f, Depth = 11f;
    public const float Storey = 3.2f, Clear = 3f;       // מרצפה לרצפה, ומרצפה לתקרה
    public const float Half = 0.1f, Outer = 0.3f;       // חצי קיר פנימי, ועובי הקליפה החיצונית
    public const float DoorTop = 2.6f;                  // גבוה: המצלמה עוברת מתחת למשקוף בלי להתקרב

    // מדרגות: 16, עולות צפונה לאורך הקיר המזרחי של המסדרון
    public const int Steps = 16;
    public const float Rise = 0.2f, Run = 0.3f;
    public const float StairX0 = 7.2f, StairX1 = 8.9f, StairZ0 = 3f, StairZ1 = 7.8f;
    public const float RampZ0 = StairZ0 - Run / 2f, RampZ1 = StairZ1 - Run / 2f; // הרמפה עוברת באמצע כל מדרגה: 33.7 מעלות
    public const float WellZ0 = 3.4f;                   // מכאן התקרה פתוחה מעל המדרגות
    public static readonly Rect Stairs = Rect.MinMaxRect(StairX0 - 0.08f, RampZ0, StairX1, StairZ1);    // כולל מעקה
    public static readonly Rect Well = Rect.MinMaxRect(StairX0, WellZ0, StairX1, StairZ1);
    public static readonly Rect WellRail = Rect.MinMaxRect(StairX0 - 0.08f, WellZ0 - 0.08f, StairX1, StairZ1);
    public static readonly Vector3 StairBottom = new Vector3(8f, 0f, 2.25f), StairTop = new Vector3(8f, Storey, 8.5f);

    // אמצע המדרגות: כאן עוברים מהרשת של קומה 0 לרשת של קומה 1
    public static readonly Vector3 StairLow = new Vector3(8f, 1.43f, 5f), StairHigh = new Vector3(8f, 1.77f, 5.5f);

    // הנתיב של השחקן באמצע המדרגות. החצי התחתון שייך לקומה 0, העליון לקומה 1
    public static bool OnStairs(int floor, float x, float z) =>
        x > 7.9f && x < 8.1f && (floor == 0 ? z > RampZ0 - 0.45f && z < 5.3f : z > 5.2f && z < StairZ1 + 0.45f);

    public static readonly Vector3 Spawn = new Vector3(6.25f, 0f, 2.5f);

    public static readonly HouseRoom[] Rooms =
    {
        Room(RoomId.Hall, 0, 5, 0, 9, 11, Door(WallSide.West, 3.2f, 2f), Door(WallSide.West, 9f), Door(WallSide.East, 1.4f), Door(WallSide.East, 9.5f), Window(WallSide.North, 7f, 1.2f)),
        Room(RoomId.Living, 0, 0, 0, 5, 6, Door(WallSide.East, 3.2f, 2f), Window(WallSide.West, 1.6f, 1.4f), Window(WallSide.West, 4.4f, 1.4f)),
        Room(RoomId.Dining, 0, 0, 6, 5, 11, Door(WallSide.East, 9f), Window(WallSide.West, 8.5f, 1.8f)),
        Room(RoomId.Study, 0, 9, 0, 14, 5.5f, Door(WallSide.West, 1.4f), Window(WallSide.East, 2.75f, 1.6f), Window(WallSide.South, 11.5f, 1.4f)),
        Room(RoomId.Kitchen, 0, 9, 5.5f, 14, 11, Door(WallSide.West, 9.5f), Window(WallSide.East, 8.2f, 1.8f)),
        Room(RoomId.Landing, 1, 5, 0, 9, 11, Door(WallSide.West, 3f), Door(WallSide.West, 9f), Door(WallSide.East, 1.4f), Door(WallSide.East, 9.5f), Window(WallSide.South, 6.4f, 1.4f)),
        Room(RoomId.Bedroom, 1, 0, 0, 5, 6, Door(WallSide.East, 3f), Window(WallSide.West, 3f, 1.8f)),
        Room(RoomId.Son, 1, 0, 6, 5, 11, Door(WallSide.East, 9f), Window(WallSide.West, 8.5f, 1.4f)),
        Room(RoomId.Bathroom, 1, 9, 0, 14, 5.5f, Door(WallSide.West, 1.4f), Window(WallSide.East, 2.75f, 0.8f)),
        Room(RoomId.Storage, 1, 9, 5.5f, 14, 11, Door(WallSide.West, 9.5f), Window(WallSide.East, 8.25f, 1f)),
    };

    static HouseRoom Room(RoomId id, int floor, float x0, float z0, float x1, float z1, params HouseOpening[] o) =>
        new HouseRoom { id = id, floor = floor, rect = Rect.MinMaxRect(x0, z0, x1, z1), openings = o };

    static HouseOpening Door(WallSide side, float at, float width = 1.4f) => new HouseOpening { side = side, at = at, width = width, bottom = 0f, top = DoorTop };
    static HouseOpening Window(WallSide side, float at, float width) => new HouseOpening { side = side, at = at, width = width, bottom = 0.9f, top = 2.3f, window = true };

    public static HouseRoom Get(RoomId id)
    {
        foreach (var r in Rooms) if (r.id == id) return r;
        return null;
    }

    public static int FloorOf(float y) => y > Storey * 0.5f ? 1 : 0;

    // החדר שהנקודה בו. null = מחוץ לבית
    public static HouseRoom RoomAt(Vector3 p)
    {
        int f = FloorOf(p.y);
        foreach (var r in Rooms) if (r.floor == f && r.rect.Contains(new Vector2(p.x, p.z))) return r;
        return null;
    }

    // הכיוון פנימה אל החדר
    public static Vector3 Inward(WallSide s) => s == WallSide.South ? Vector3.forward : s == WallSide.North ? Vector3.back : s == WallSide.West ? Vector3.right : Vector3.left;
    public static float InwardYaw(WallSide s) => s == WallSide.South ? 0f : s == WallSide.North ? 180f : s == WallSide.West ? 90f : 270f;
    static bool AlongZ(WallSide s) => s == WallSide.West || s == WallSide.East;

    // מלבן שנצמד לקיר מבפנים: מ-a עד b לאורך הקיר, מ-near עד far ממנו (מהפנים של הקיר)
    public static Rect AtWall(HouseRoom room, WallSide s, float a, float b, float near, float far)
    {
        Rect i = room.Inner;
        switch (s)
        {
            case WallSide.South: return Rect.MinMaxRect(a, i.yMin + near, b, i.yMin + far);
            case WallSide.North: return Rect.MinMaxRect(a, i.yMax - far, b, i.yMax - near);
            case WallSide.West: return Rect.MinMaxRect(i.xMin + near, a, i.xMin + far, b);
            default: return Rect.MinMaxRect(i.xMax - far, a, i.xMax - near, b);
        }
    }

    // הקירות הפנימיים של חדר, אחרי הפתחים
    public static List<WallBox> Walls(HouseRoom room)
    {
        var list = new List<WallBox>();
        foreach (WallSide s in new[] { WallSide.South, WallSide.North, WallSide.West, WallSide.East })
        {
            // קירות לאורך Z מגיעים עד הפינה, קירות לאורך X נעצרים בפנים שלהם: בלי חפיפה
            float from = AlongZ(s) ? room.rect.yMin : room.Inner.xMin, to = AlongZ(s) ? room.rect.yMax : room.Inner.xMax;
            Split(list, room.openings, s, from, to, Clear, (a, b) => AtWall(room, s, a, b, -Half, 0f));
        }
        return list;
    }

    // הקליפה החיצונית: לא נראית מבפנים חוץ מעומק החלונות. חוסמת את אור הירח
    public static List<WallBox> OuterWalls(int floor)
    {
        var list = new List<WallBox>();
        foreach (var room in Rooms)
        {
            if (room.floor != floor) continue;
            Rect r = room.rect;
            if (r.yMin <= 0f) Split(list, room.openings, WallSide.South, r.xMin - (r.xMin <= 0f ? Outer : 0f), r.xMax + (r.xMax >= Width ? Outer : 0f), Storey, (a, b) => Rect.MinMaxRect(a, -Outer, b, 0f));
            if (r.yMax >= Depth) Split(list, room.openings, WallSide.North, r.xMin - (r.xMin <= 0f ? Outer : 0f), r.xMax + (r.xMax >= Width ? Outer : 0f), Storey, (a, b) => Rect.MinMaxRect(a, Depth, b, Depth + Outer));
            if (r.xMin <= 0f) Split(list, room.openings, WallSide.West, r.yMin, r.yMax, Storey, (a, b) => Rect.MinMaxRect(-Outer, a, 0f, b));
            if (r.xMax >= Width) Split(list, room.openings, WallSide.East, r.yMin, r.yMax, Storey, (a, b) => Rect.MinMaxRect(Width, a, Width + Outer, b));
        }
        return list;
    }

    static void Split(List<WallBox> list, HouseOpening[] openings, WallSide s, float from, float to, float height, System.Func<float, float, Rect> plan)
    {
        var on = new List<HouseOpening>();
        foreach (var o in openings) if (o.side == s) on.Add(o);
        on.Sort((p, q) => p.at.CompareTo(q.at));
        float at = from;
        foreach (var o in on)
        {
            list.Add(new WallBox { side = s, plan = plan(at, o.Min), y0 = 0f, y1 = height });
            if (o.bottom > 0f) list.Add(new WallBox { side = s, plan = plan(o.Min, o.Max), y0 = 0f, y1 = o.bottom });
            list.Add(new WallBox { side = s, plan = plan(o.Min, o.Max), y0 = o.top, y1 = height });
            at = o.Max;
        }
        list.Add(new WallBox { side = s, plan = plan(at, to), y0 = 0f, y1 = height });
    }

    // מלבן בלי חור (עד ארבע חתיכות, בלי חפיפה): רצפת הקומה השנייה ותקרת הראשונה סביב המדרגות
    public static List<Rect> Without(Rect r, Rect hole)
    {
        var list = new List<Rect>();
        if (!r.Overlaps(hole)) { list.Add(r); return list; }
        float x0 = Mathf.Max(r.xMin, hole.xMin), x1 = Mathf.Min(r.xMax, hole.xMax);
        if (hole.xMin > r.xMin) list.Add(Rect.MinMaxRect(r.xMin, r.yMin, x0, r.yMax));
        if (hole.xMax < r.xMax) list.Add(Rect.MinMaxRect(x1, r.yMin, r.xMax, r.yMax));
        if (hole.yMin > r.yMin) list.Add(Rect.MinMaxRect(x0, r.yMin, x1, hole.yMin));
        if (hole.yMax < r.yMax) list.Add(Rect.MinMaxRect(x0, hole.yMax, x1, r.yMax));
        return list;
    }
}
