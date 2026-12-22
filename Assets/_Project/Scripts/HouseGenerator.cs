using System.Collections.Generic;
using UnityEngine;

// מידות הרהיטים במטרים (רוחב, גובה, עומק). ה-prefab של כל רהיט נבנה בדיוק במידות האלה (Stage11Night6Builder)
public static class HouseCatalog
{
    public static readonly Dictionary<string, Vector3> Size = new Dictionary<string, Vector3>
    {
        ["loungeSofa"] = new Vector3(2f, 0.88f, 0.85f), ["loungeChair"] = new Vector3(0.95f, 0.88f, 0.82f), ["loungeChairRelax"] = new Vector3(0.9f, 1.1f, 1.15f),
        ["tableCoffee"] = new Vector3(1.2f, 0.42f, 0.65f), ["cabinetTelevision"] = new Vector3(1.6f, 0.5f, 0.45f), ["televisionModern"] = new Vector3(1.25f, 0.8f, 0.22f),
        ["bookcaseOpen"] = new Vector3(0.85f, 1.85f, 0.45f), ["bookcaseClosedWide"] = new Vector3(1.6f, 1.9f, 0.5f), ["bookcaseOpenLow"] = new Vector3(0.85f, 0.8f, 0.45f),
        ["sideTableDrawers"] = new Vector3(1.1f, 0.8f, 0.45f), ["sideTable"] = new Vector3(1.05f, 0.76f, 0.42f), ["cabinetBed"] = new Vector3(0.5f, 0.5f, 0.45f),
        ["pottedPlant"] = new Vector3(0.45f, 1.3f, 0.45f), ["plantSmall1"] = new Vector3(0.2f, 0.28f, 0.2f), ["plantSmall2"] = new Vector3(0.2f, 0.28f, 0.2f),
        ["lampRoundFloor"] = new Vector3(0.35f, 1.65f, 0.35f), ["lampSquareFloor"] = new Vector3(0.3f, 1.65f, 0.3f), ["lampRoundTable"] = new Vector3(0.28f, 0.5f, 0.28f), ["lampSquareTable"] = new Vector3(0.24f, 0.45f, 0.24f),
        ["kitchenFridge"] = new Vector3(0.86f, 1.85f, 0.7f), ["kitchenStove"] = new Vector3(0.86f, 0.9f, 0.7f), ["kitchenSink"] = new Vector3(0.86f, 0.98f, 0.7f),
        ["kitchenCabinet"] = new Vector3(0.86f, 0.9f, 0.7f), ["kitchenCabinetDrawer"] = new Vector3(0.86f, 0.9f, 0.7f), ["kitchenCabinetUpper"] = new Vector3(0.86f, 0.75f, 0.4f), ["kitchenMicrowave"] = new Vector3(0.52f, 0.32f, 0.4f),
        ["table"] = new Vector3(1.3f, 0.74f, 0.8f), ["tableCloth"] = new Vector3(1.8f, 0.76f, 1f), ["chairCushion"] = new Vector3(0.45f, 0.95f, 0.45f), ["trashcan"] = new Vector3(0.4f, 0.7f, 0.42f), ["radio"] = new Vector3(0.42f, 0.28f, 0.15f),
        ["desk"] = new Vector3(1.5f, 0.76f, 0.75f), ["chairDesk"] = new Vector3(0.62f, 1.1f, 0.6f), ["laptop"] = new Vector3(0.4f, 0.26f, 0.34f), ["computerScreen"] = new Vector3(0.65f, 0.48f, 0.18f), ["computerKeyboard"] = new Vector3(0.45f, 0.04f, 0.18f), ["books"] = new Vector3(0.3f, 0.2f, 0.2f),
        ["bedDouble"] = new Vector3(1.8f, 0.8f, 2.2f), ["bedSingle"] = new Vector3(1.1f, 0.75f, 2.15f), ["bear"] = new Vector3(0.45f, 0.5f, 0.3f), ["speakerSmall"] = new Vector3(0.2f, 0.38f, 0.18f),
        ["bathtub"] = new Vector3(2f, 0.62f, 0.95f), ["toilet"] = new Vector3(0.5f, 0.85f, 0.8f), ["bathroomSink"] = new Vector3(0.65f, 1f, 0.55f), ["washer"] = new Vector3(0.75f, 0.88f, 0.72f),
        ["cardboardBoxClosed"] = new Vector3(0.5f, 0.55f, 0.5f), ["cardboardBoxOpen"] = new Vector3(0.75f, 0.5f, 0.5f), ["coatRackStanding"] = new Vector3(0.5f, 1.7f, 0.5f), ["bench"] = new Vector3(0.9f, 0.85f, 0.45f),
        ["rugRectangle"] = new Vector3(3f, 0.012f, 1.9f), ["rugRound"] = new Vector3(1.9f, 0.012f, 1.9f),
    };
}

// רהיט אחד בעולם. solid = חוסם הליכה (יש לו Collider). parent = הרהיט שהוא עומד עליו (-1 = על הרצפה)
public class HousePiece
{
    public string name;
    public RoomId room;
    public int floor, parent = -1;
    public Vector3 pos;                 // מרכז הבסיס
    public float yaw;                   // הסיבוב של ה-prefab
    public bool solid;
    public Rect plan;                   // הטביעה על הרצפה, בעולם
}

public class MemorySpot
{
    public string id;
    public RoomId room;
    public Vector3 pos;                 // איפה הפריט עומד
    public float yaw;                   // הפנים אל החדר
    public Vector3 stand;               // נקודה שאפשר לעמוד בה ולאסוף
}

public class HouseData
{
    public int seed;
    public List<HousePiece> pieces = new List<HousePiece>();
    public List<Rect>[] solids = { new List<Rect>(), new List<Rect>() }; // רהיטים חוסמים בכל קומה
    public MemorySpot[] memories;
    public Vector3 couch, couchStand;   // מרכז בסיס הספה, ונקודה לפניה
    public float couchYaw;              // לאן פונה מי שיושב
    public Vector3 couchShadow;         // כאן הצל עומד כשהוא מתיישב
    public Vector3 son;                 // הבן, על שפת המיטה
    public float sonYaw;
    public Rect sonLegs;
    public List<Vector3> shadowSpots = new List<Vector3>(); // פינות הסלון החשוך
    public WalkGrid[] grids;            // לכל קומה: איפה אפשר לעמוד, כולל רדיוס השחקן
}

// הבית קבוע, התוכן נוצר: באילו שלושה חדרים הזיכרונות, ואיך הרהיטים עומדים.
// Generate-and-test: מסדרים, ואז מוכיחים ב-BFS (עם רדיוס השחקן, דרך המדרגות) שמהדלת מגיעים לכל חדר, לכל זיכרון ולספה.
public static class HouseGenerator
{
    public const float Radius = 0.38f;          // 0.32 של השחקן + 0.02 skin + 0.04 שוליים לתנועה בין נקודות הרשת
    public const float Cell = 0.25f;
    public const float PickupReach = 0.86f;     // ה-Trigger (0.6) נוגע בקפסולה (0.32) עד 0.92
    public const float MinOpen = 0.9f;          // חלק הרצפה הפנויה של כל חדר שחייבים להגיע אליו
    public const int MaxAttempts = 200;
    public static readonly string[] MemoryIds = { "glove", "photo", "bottle" };
    public static readonly RoomId[] MemoryRooms = { RoomId.Kitchen, RoomId.Dining, RoomId.Study, RoomId.Bedroom, RoomId.Bathroom, RoomId.Storage };

    public static string LastReject { get; private set; } // למה הניסיון האחרון נפסל (סטטיסטיקה בלבד)
    public static readonly Dictionary<string, int> Rejects = new Dictionary<string, int>();
    static bool No(string why) { LastReject = why; return false; }

    // ---------- קבוצות רהיטים ----------

    // x לאורך הקיר, z מהקיר אל תוך החדר, y גובה. yaw 0 = הפנים אל החדר
    class Part
    {
        public string name; public float x, y, z, yaw; public int on = -1; public bool solid = true;
    }

    class Group
    {
        public float w, d, tall;                // רוחב לאורך הקיר, עומק, והגובה הכי גבוה (חלון חוסם גבוה)
        public Part[] parts;
        public bool center, optional;
        public Vector3? display;                // כאן אפשר להניח זיכרון
    }

    static Vector3 S(string n) => HouseCatalog.Size[n];

    // חלק שהגב שלו נוגע בקיר
    static Part Back(string n, float x = 0f) => new Part { name = n, x = x, z = S(n).z / 2f };
    static Part At(string n, float x, float z, float yaw = 0f) => new Part { name = n, x = x, z = z, yaw = yaw };
    static Part On(int parent, string n, float x, float y, float z, float yaw = 0f) => new Part { name = n, x = x, y = y, z = z, yaw = yaw, on = parent, solid = false };
    static Part Rug(string n, float z, float yaw = 0f) => new Part { name = n, z = z, yaw = yaw, solid = false };

    static Group Wall(string n, bool optional = false) => new Group { w = S(n).x, d = S(n).z, tall = S(n).y, parts = new[] { Back(n) }, optional = optional };

    // רהיט נמוך עם מקום פנוי לזיכרון בצד אחד, וחפצים קטנים בצד השני
    static Group Display(string n, System.Random rng, params string[] decor)
    {
        var size = S(n);
        float side = rng.Next(2) == 0 ? -1f : 1f;
        var g = new Group { w = size.x, d = size.z, tall = size.y, display = new Vector3(side * size.x * 0.24f, size.y, size.z - 0.14f) };
        var parts = new List<Part> { Back(n) };
        if (decor.Length > 0) parts.Add(On(0, decor[rng.Next(decor.Length)], -side * size.x * 0.27f, size.y, size.z * 0.45f));
        g.parts = parts.ToArray();
        return g;
    }

    static Group KitchenRun(System.Random rng)
    {
        var low = new List<string> { "kitchenStove", "kitchenSink", "kitchenCabinet", "kitchenCabinetDrawer" };
        Shuffle(low, rng);
        bool fridgeLeft = rng.Next(2) == 0;
        if (fridgeLeft) low.Insert(0, "kitchenFridge"); else low.Add("kitchenFridge");
        const float w = 0.86f;
        var g = new Group { w = 5 * w, d = 0.7f, tall = 1.85f };
        var parts = new List<Part>();
        for (int i = 0; i < 5; i++) parts.Add(Back(low[i], (i - 2) * w));
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * w;
            if (low[i] != "kitchenFridge") parts.Add(new Part { name = "kitchenCabinetUpper", x = x, y = 1.6f, z = 0.2f, solid = false, on = i });
            if (low[i] == "kitchenCabinet") g.display = new Vector3(x, 0.9f, 0.56f);
            if (low[i] == "kitchenCabinetDrawer") parts.Add(On(i, "kitchenMicrowave", x, 0.9f, 0.3f));
        }
        g.parts = parts.ToArray();
        return g;
    }

    static Group Table(string table, bool ends)
    {
        var t = S(table);
        var c = S("chairCushion");
        float dz = t.z / 2f + 0.12f, dx = t.x / 2f + 0.12f;
        var parts = new List<Part> { At(table, 0f, 0f) };
        for (int i = -1; i <= 1; i += 2)
        {
            if (ends) { parts.Add(At("chairCushion", i * t.x * 0.23f, -dz, 0f)); parts.Add(At("chairCushion", i * t.x * 0.23f, dz, 180f)); }
            else parts.Add(At("chairCushion", 0f, i * dz, i < 0 ? 0f : 180f));
        }
        if (ends) { parts.Add(At("chairCushion", -dx, 0f, 90f)); parts.Add(At("chairCushion", dx, 0f, -90f)); }
        parts.Add(On(0, "plantSmall1", 0.1f, t.y, 0f));
        return new Group { w = t.x + (ends ? 2f * 0.12f + c.x : 0f), d = t.z + 0.24f + c.z, tall = 1f, center = true, parts = parts.ToArray() };
    }

    static Group Desk(System.Random rng, string screen, bool display)
    {
        float side = rng.Next(2) == 0 ? -1f : 1f, top = S("desk").y;
        var parts = new List<Part> { Back("desk"), At("chairDesk", side * 0.2f, 0.98f, 180f + side * 15f), On(0, screen, side * 0.25f, top, screen == "laptop" ? 0.42f : 0.2f) };
        if (screen != "laptop") parts.Add(On(0, "computerKeyboard", side * 0.25f, top, 0.52f));
        parts.Add(On(0, "lampSquareTable", -side * 0.58f, top, 0.18f));
        var g = new Group { w = 1.5f, d = 1.3f, tall = 1.24f, parts = parts.ToArray() };
        if (display) g.display = new Vector3(-side * 0.5f, top, 0.61f);
        return g;
    }

    // הרהיטים של כל חדר, מהחשוב לפחות חשוב. סלון וחדר הבן מתחילים עם הרהיט הקבוע שלהם (Living, Son)
    static List<Group> GroupsFor(RoomId id, System.Random rng)
    {
        var g = new List<Group>();
        switch (id)
        {
            case RoomId.Living:
                g.Add(Wall("loungeChair", true)); g.Add(Wall("pottedPlant", true)); g.Add(Wall("lampRoundFloor", true)); g.Add(Wall("bookcaseOpen", true));
                break;
            case RoomId.Dining:
                g.Add(Table("tableCloth", rng.Next(2) == 0)); g.Add(Display("sideTableDrawers", rng, "radio", "lampRoundTable", "plantSmall2"));
                g.Add(Wall("bookcaseClosedWide", true)); g.Add(Wall("pottedPlant", true)); g.Add(Wall("lampRoundFloor", true));
                break;
            case RoomId.Kitchen:
                g.Add(KitchenRun(rng)); g.Add(Table("table", false)); g.Add(Wall("trashcan", true)); g.Add(Wall("bookcaseOpenLow", true));
                break;
            case RoomId.Study:
                g.Add(Desk(rng, "laptop", true)); g.Add(Wall("bookcaseOpen")); g.Add(Display("sideTable", rng, "books", "plantSmall1")); g.Add(Wall("bookcaseOpen", true));
                g.Add(Wall("loungeChairRelax", true)); g.Add(Wall("lampSquareFloor", true)); g.Add(Wall("cardboardBoxClosed", true));
                break;
            case RoomId.Hall:
                g.Add(Wall("coatRackStanding", true)); g.Add(Display("sideTable", rng, "lampRoundTable")); g[1].optional = true;
                break;
            case RoomId.Landing:
                g.Add(Wall("pottedPlant", true)); g.Add(Display("sideTable", rng, "lampSquareTable")); g[1].optional = true;
                break;
            case RoomId.Bedroom:
                var bed = S("bedDouble");
                g.Add(new Group { w = bed.x + 1.1f, d = bed.z, tall = 1f, parts = new[] { Back("bedDouble"), Back("cabinetBed", -1.2f), Back("cabinetBed", 1.2f), On(2, "lampRoundTable", 1.2f, 0.5f, 0.22f) } });
                g.Add(Display("sideTableDrawers", rng, "plantSmall2", "books")); g.Add(Wall("bookcaseClosedWide", true)); g.Add(Wall("loungeChair", true)); g.Add(Wall("pottedPlant", true));
                break;
            case RoomId.Son:
                g.Add(Desk(rng, "computerScreen", false)); g.Add(Wall("bookcaseOpen", true)); g.Add(Wall("bear", true)); g.Add(Wall("cardboardBoxOpen", true));
                break;
            case RoomId.Bathroom:
                g.Add(Wall("bathtub")); g.Add(Wall("toilet")); g.Add(Wall("bathroomSink")); g.Add(Display("washer", rng)); g[3].display = new Vector3(0f, 0.88f, 0.58f);
                g.Add(Display("sideTable", rng, "plantSmall1")); g[4].optional = true; g.Add(Wall("trashcan", true));
                break;
            case RoomId.Storage:
                g.Add(Display("bench", rng)); g[0].display = null; g.Add(Display("bookcaseOpenLow", rng, "books")); g.Add(Wall("bookcaseOpen", true)); g.Add(Stack(rng)); g.Add(Stack(rng));
                g.Add(Wall("cardboardBoxOpen", true)); g.Add(Wall("coatRackStanding", true)); g.Add(Wall("bookcaseClosedWide", true));
                break;
        }
        return g;
    }

    static Group Stack(System.Random rng)
    {
        float h = S("cardboardBoxClosed").y;
        var parts = new List<Part> { Back("cardboardBoxClosed", -0.27f), Back("cardboardBoxClosed", 0.27f), On(0, "cardboardBoxClosed", -0.24f, h, 0.26f, 8f + rng.Next(12)) };
        return new Group { w = 1.05f, d = 0.5f, tall = 2f * h, optional = true, parts = parts.ToArray() };
    }

    // ---------- יצירה ----------

    // null = לא נמצא בית תקין. אותו seed תמיד נותן אותו בית
    public static HouseData Generate(int seed, out int attempts)
    {
        var rng = new System.Random(seed);
        for (attempts = 1; attempts <= MaxAttempts; attempts++)
        {
            var d = Arrange(seed, rng);
            if (d != null && Prove(d)) return d;
            Rejects.TryGetValue(LastReject, out int n);
            Rejects[LastReject] = n + 1;
        }
        return null;
    }

    class RoomWork
    {
        public HouseRoom room;
        public List<Rect> taken = new List<Rect>(), low = new List<Rect>();    // low: מתחת לחלון, רק רהיט נמוך
        public List<(Vector3 pos, float yaw)> displays = new List<(Vector3, float)>();
    }

    static HouseData Arrange(int seed, System.Random rng)
    {
        var d = new HouseData { seed = seed };
        var displays = new Dictionary<RoomId, List<(Vector3 pos, float yaw)>>();
        foreach (var room in HouseLayout.Rooms)
        {
            var w = new RoomWork { room = room };
            foreach (var o in room.openings)
            {
                if (o.window) w.low.Add(HouseLayout.AtWall(room, o.side, o.Min - 0.05f, o.Max + 0.05f, 0f, 0.5f));
                else w.taken.Add(HouseLayout.AtWall(room, o.side, o.Min - 0.45f, o.Max + 0.45f, 0f, 1f)); // מעבר, ומקום לצל מאחורי המשקוף
            }
            if (room.id == RoomId.Hall) { w.taken.Add(HouseLayout.Stairs); w.taken.Add(Rect.MinMaxRect(5.1f, 0.1f, 8.9f, 2.85f)); }
            if (room.id == RoomId.Landing) { w.taken.Add(HouseLayout.WellRail); w.taken.Add(Rect.MinMaxRect(7.1f, 7.8f, 8.9f, 9f)); }

            if (room.id == RoomId.Living && !Living(d, w, rng)) { No("living"); return null; }
            if (room.id == RoomId.Son && !SonBed(d, w, rng)) { No("son bed"); return null; }
            foreach (var g in GroupsFor(room.id, rng))
                if (!TryPlace(d, w, g, rng) && !g.optional) { No($"{room.id}: no place for {g.parts[0].name}"); return null; }
            displays[room.id] = w.displays;
        }

        // שלושה חדרים שונים, ובכל קומה לפחות אחד: תמיד עוברים ליד החדר של הבן
        var rooms = new List<RoomId>(MemoryRooms);
        do Shuffle(rooms, rng);
        while (HouseLayout.Get(rooms[0]).floor == HouseLayout.Get(rooms[1]).floor && HouseLayout.Get(rooms[1]).floor == HouseLayout.Get(rooms[2]).floor);
        d.memories = new MemorySpot[MemoryIds.Length];
        for (int i = 0; i < MemoryIds.Length; i++)
        {
            var at = displays[rooms[i]];
            if (at.Count == 0) return null;
            var spot = at[rng.Next(at.Count)];
            d.memories[i] = new MemorySpot { id = MemoryIds[i], room = rooms[i], pos = spot.pos, yaw = spot.yaw };
        }
        return d;
    }

    // הספה ליד הקיר הצפוני או הדרומי, טלוויזיה ממולה, שולחן ושטיח ביניהן
    static bool Living(HouseData d, RoomWork w, System.Random rng)
    {
        var side = rng.Next(2) == 0 ? WallSide.North : WallSide.South;
        var other = side == WallSide.North ? WallSide.South : WallSide.North;
        float x = 1.55f + rng.Next(6) * 0.25f;
        var sofa = new Group { w = 2f, d = 2.6f, tall = 0.88f, parts = new[] { Back("loungeSofa"), At("tableCoffee", 0f, 2.25f), Rug("rugRectangle", 1.65f) } };
        var tv = new Group { w = 1.6f, d = 0.45f, tall = 1.3f, parts = new[] { Back("cabinetTelevision"), On(0, "televisionModern", 0f, 0.5f, 0.2f) } };
        if (!Place(d, w, sofa, side, x) || !Place(d, w, tv, other, x)) return false;
        Vector3 n = HouseLayout.Inward(side);
        Rect inner = w.room.Inner;
        d.couchYaw = HouseLayout.InwardYaw(side);
        d.couch = new Vector3(x, 0f, side == WallSide.North ? inner.yMax : inner.yMin) + n * 0.425f;
        d.couchStand = d.couch + n * 0.95f;
        return true;
    }

    // המיטה ליד הקיר הצפוני או הדרומי. הוא יושב על השפה המערבית, מול החלון: הגב אל הדלת
    static bool SonBed(HouseData d, RoomWork w, System.Random rng)
    {
        var side = rng.Next(2) == 0 ? WallSide.North : WallSide.South;
        float x = 2f + rng.Next(5) * 0.25f;
        if (!Place(d, w, Wall("bedSingle"), side, x)) return false;
        float z = (side == WallSide.North ? w.room.Inner.yMax : w.room.Inner.yMin) + HouseLayout.Inward(side).z * 1.35f;
        d.son = new Vector3(x - 0.4f, HouseLayout.Storey, z);
        d.sonYaw = 270f;
        d.sonLegs = Rect.MinMaxRect(x - 1.1f, z - 0.3f, x - 0.55f, z + 0.3f);
        w.taken.Add(d.sonLegs);
        d.solids[1].Add(d.sonLegs);
        return true;
    }

    static bool TryPlace(HouseData d, RoomWork w, Group g, System.Random rng)
    {
        Rect inner = w.room.Inner;
        for (int k = 0; k < 40; k++)
        {
            if (g.center)
            {
                bool turn = rng.Next(2) == 0;
                float hx = (turn ? g.d : g.w) / 2f + 0.8f, hz = (turn ? g.w : g.d) / 2f + 0.8f; // אפשר להקיף אותו
                if (hx * 2f > inner.width || hz * 2f > inner.height) continue;
                var c = new Vector2(Snap(Range(rng, inner.xMin + hx, inner.xMax - hx)), Snap(Range(rng, inner.yMin + hz, inner.yMax - hz)));
                if (Put(d, w, g, new Vector3(c.x, 0f, c.y), turn ? 90f : 0f)) return true;
                continue;
            }
            var side = (WallSide)rng.Next(4);
            bool alongZ = side == WallSide.West || side == WallSide.East;
            float a = (alongZ ? inner.yMin : inner.xMin) + g.w / 2f + 0.04f, b = (alongZ ? inner.yMax : inner.xMax) - g.w / 2f - 0.04f;
            if (a > b) continue;
            if (Place(d, w, g, side, Mathf.Clamp(Snap(Range(rng, a, b)), a, b))) return true;
        }
        return false;
    }

    static bool Place(HouseData d, RoomWork w, Group g, WallSide side, float along)
    {
        Rect i = w.room.Inner;
        Vector3 p = side == WallSide.South ? new Vector3(along, 0f, i.yMin) : side == WallSide.North ? new Vector3(along, 0f, i.yMax)
            : side == WallSide.West ? new Vector3(i.xMin, 0f, along) : new Vector3(i.xMax, 0f, along);
        return Put(d, w, g, p + HouseLayout.Inward(side) * WallGap, HouseLayout.InwardYaw(side));
    }

    const float WallGap = 0.03f; // הפאנל שלאורך הקיר

    // origin: אמצע הקבוצה על הקיר (או במרכז). yaw: הכיוון אל תוך החדר
    static bool Put(HouseData d, RoomWork w, Group g, Vector3 origin, float yaw)
    {
        Rect all = Footprint(origin, yaw, 0f, g.center ? 0f : g.d / 2f, g.w, g.d);
        Rect inner = w.room.Inner;
        if (all.xMin < inner.xMin || all.xMax > inner.xMax || all.yMin < inner.yMin || all.yMax > inner.yMax) return false;
        foreach (var t in w.taken) if (all.Overlaps(t)) return false;
        if (g.tall > 0.89f) foreach (var t in w.low) if (all.Overlaps(t)) return false;

        float y = w.room.floor * HouseLayout.Storey;
        int first = d.pieces.Count;
        foreach (var p in g.parts)
        {
            var size = S(p.name);
            Vector3 at = origin + Turn(yaw, p.x, p.z);
            at.y = y + p.y;
            var plan = Footprint(origin, yaw, p.x, p.z, size.x, size.z, p.yaw);
            // הגב של המודלים של Kenney הוא +Z, ולכן 180
            d.pieces.Add(new HousePiece { name = p.name, room = w.room.id, floor = w.room.floor, parent = p.on < 0 ? -1 : first + p.on, pos = at, yaw = Mathf.Repeat(yaw + p.yaw + 180f, 360f), solid = p.solid, plan = plan });
            if (p.solid) d.solids[w.room.floor].Add(plan);
        }
        if (g.display.HasValue)
        {
            var v = g.display.Value;
            Vector3 at = origin + Turn(yaw, v.x, v.z);
            at.y = y + v.y;
            w.displays.Add((at, yaw));
        }
        w.taken.Add(Rect.MinMaxRect(all.xMin - 0.06f, all.yMin - 0.06f, all.xMax + 0.06f, all.yMax + 0.06f));
        return true;
    }

    // סיבוב סביב Y כמו ב-Unity: ‏yaw 90 מעביר את +Z אל +X
    static Vector3 Turn(float yaw, float x, float z)
    {
        float r = yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector3(x * c + z * s, 0f, -x * s + z * c);
    }

    // המלבן שמכסה תיבה מסובבת
    static Rect Footprint(Vector3 origin, float yaw, float x, float z, float w, float d, float extra = 0f)
    {
        Vector3 c = origin + Turn(yaw, x, z);
        float r = (yaw + extra) * Mathf.Deg2Rad, co = Mathf.Abs(Mathf.Cos(r)), si = Mathf.Abs(Mathf.Sin(r));
        float hx = (w * co + d * si) / 2f, hz = (w * si + d * co) / 2f;
        return Rect.MinMaxRect(c.x - hx, c.z - hz, c.x + hx, c.z + hz);
    }

    static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static float Snap(float v) => Mathf.Round(v * 20f) / 20f;

    static void Shuffle<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int k = rng.Next(i + 1);
            (list[i], list[k]) = (list[k], list[i]);
        }
    }

    // ---------- הוכחה ----------

    // רשת לכל קומה עם רדיוס השחקן. המדרגות מחברות: למטה חייבים להגיע אל אמצע המדרגות, ומשם ממשיכים ברשת של הקומה השנייה
    static bool Prove(HouseData d)
    {
        d.grids = new[] { Grid(d, 0), Grid(d, 1) };
        var down = From(d.grids[0], HouseLayout.Spawn);
        if (down == null || !down.Contains(d.grids[0].Cell(HouseLayout.StairLow))) return No("stairs bottom");
        var up = From(d.grids[1], HouseLayout.StairHigh);
        if (up == null || !up.Contains(d.grids[1].Cell(HouseLayout.StairTop))) return No("stairs top");
        var reach = new[] { down, up };

        foreach (var room in HouseLayout.Rooms)
        {
            int free = 0, ok = 0;
            var g = d.grids[room.floor];
            for (int x = 0; x < g.walk.GetLength(0); x++)
                for (int z = 0; z < g.walk.GetLength(1); z++)
                {
                    var c = new Vector2Int(x, z);
                    if (!g.walk[x, z] || !room.rect.Contains(Flat(g.World(c)))) continue;
                    free++;
                    if (reach[room.floor].Contains(c)) ok++;
                }
            if (ok < 12 || ok < free * MinOpen) return No($"{room.id}: reachable {ok}/{free}");
        }

        foreach (var m in d.memories)
        {
            int f = HouseLayout.Get(m.room).floor;
            // צד החדר של הפריט, ובאותו חדר: לא אוספים דרך קיר
            if (!Near(d.grids[f], reach[f], m.pos, PickupReach, out m.stand) || HouseLayout.RoomAt(m.stand).id != m.room) return No($"{m.room}: memory");
        }
        if (!Near(d.grids[0], down, d.couchStand, 0.35f, out d.couchStand)) return No("couch");
        return ShadowSpots(d, down);
    }

    // הפינות של הסלון, המערביות (ליד החלונות) קודם. לפחות שתיים, רחוקות זו מזו
    static bool ShadowSpots(HouseData d, HashSet<Vector2Int> reach)
    {
        Rect i = HouseLayout.Get(RoomId.Living).Inner;
        foreach (var p in new[] { new Vector3(i.xMin + 0.5f, 0f, i.yMax - 0.5f), new Vector3(i.xMin + 0.5f, 0f, i.yMin + 0.5f), new Vector3(i.xMin + 0.5f, 0f, i.center.y), new Vector3(i.xMax - 0.6f, 0f, i.yMax - 0.5f), new Vector3(i.xMax - 0.6f, 0f, i.yMin + 0.5f) })
        {
            if (!Near(d.grids[0], reach, p, 0.9f, out var s)) continue;
            if ((s - d.couchStand).magnitude < 0.6f || d.shadowSpots.Exists(o => (o - s).magnitude < 2f)) continue;
            d.shadowSpots.Add(s);
        }
        // כשהוא מתיישב: ליד משענת היד, הכי קרוב שאפשר בלי לעמוד עליו
        float best = float.MaxValue;
        var g = d.grids[0];
        foreach (var c in reach)
        {
            Vector3 p = g.World(c);
            float far = (p - d.couch).magnitude;
            if (far < 1.35f || far > 2.6f || (p - d.couchStand).magnitude < 0.8f || HouseLayout.RoomAt(p).id != RoomId.Living) continue;
            if (far < best) { best = far; d.couchShadow = p; }
        }
        return best < float.MaxValue && d.shadowSpots.Count >= 2 || No("shadow spots");
    }

    static WalkGrid Grid(HouseData d, int floor)
    {
        var block = new List<Rect>(d.solids[floor]);
        foreach (var room in HouseLayout.Rooms)
            if (room.floor == floor)
                foreach (var b in HouseLayout.Walls(room)) if (b.y0 < 1.9f) block.Add(b.plan);
        block.Add(floor == 0 ? HouseLayout.Stairs : HouseLayout.WellRail);

        int nx = Mathf.RoundToInt(HouseLayout.Width / Cell) + 1, nz = Mathf.RoundToInt(HouseLayout.Depth / Cell) + 1;
        var g = new WalkGrid { walk = new bool[nx, nz], origin = new Vector3(0f, floor * HouseLayout.Storey, 0f), cell = Cell };
        for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                Vector2 p = Flat(g.World(new Vector2Int(x, z)));
                bool ok = p.x > 0.2f && p.y > 0.2f && p.x < HouseLayout.Width - 0.2f && p.y < HouseLayout.Depth - 0.2f;
                for (int i = 0; ok && i < block.Count; i++) ok = Gap(block[i], p) >= Radius;
                ok |= HouseLayout.OnStairs(floor, p.x, p.y);
                g.walk[x, z] = ok;
            }
        return g;
    }

    static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

    static float Gap(Rect r, Vector2 p)
    {
        float dx = Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), dz = Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax));
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static HashSet<Vector2Int> From(WalkGrid g, Vector3 p)
    {
        var c = g.Cell(p);
        return g.walk[c.x, c.y] ? GridPath.Reachable(g.walk, c) : null;
    }

    // הנקודה הכי קרובה ל-p (במישור) שאפשר להגיע אליה
    static bool Near(WalkGrid g, HashSet<Vector2Int> reach, Vector3 p, float max, out Vector3 at)
    {
        float best = max;
        at = p;
        bool found = false;
        foreach (var c in reach)
        {
            Vector3 w = g.World(c);
            float dist = (Flat(w) - Flat(p)).magnitude;
            if (dist > best || dist == best && found) continue;
            best = dist; at = w; found = true;
        }
        return found;
    }

    // ---------- מסלול בין שתי נקודות בבית, דרך המדרגות אם צריך (שחקן אוטומטי, בדיקות) ----------

    public static List<Vector3> Path(HouseData d, Vector3 from, Vector3 to)
    {
        int a = HouseLayout.FloorOf(from.y), b = HouseLayout.FloorOf(to.y);
        if (a == b) return PathOn(d, a, from, to);
        Vector3 leave = a == 0 ? HouseLayout.StairLow : HouseLayout.StairHigh, enter = a == 0 ? HouseLayout.StairHigh : HouseLayout.StairLow;
        var first = PathOn(d, a, from, leave);
        var second = PathOn(d, b, enter, to);
        if (first == null || second == null) return null;
        first.AddRange(second);
        return first;
    }

    static List<Vector3> PathOn(HouseData d, int floor, Vector3 from, Vector3 to)
    {
        var g = d.grids[floor];
        var cells = GridPath.Bfs(g.walk, g.Nearest(from), g.Nearest(to));
        if (cells == null) return null;
        var list = new List<Vector3>();
        foreach (var c in cells) list.Add(g.World(c));
        return list;
    }
}
