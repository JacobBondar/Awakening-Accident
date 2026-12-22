using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// שלב 11, ליל 6 (2023): הבית. קליפה קבועה לפי HouseLayout, ‏prefab לכל רהיט לפי HouseCatalog, שלושת הזיכרונות, הבן, וה-Mode.
// אפשר להריץ שוב: שורות המריבה וקבצי הקול שכבר ב-Mode_House נשמרים.
public static class Stage11Night6Builder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Night6";
    const string Furniture = Root + "/Art/Kenney/Furniture";

    static int walls, props;

    [MenuItem("AwakeningAccident/Stage 11/Build Night 6")]
    public static void Build()
    {
        walls = Stage11LevelBuilder.EnsureLayer("LevelWalls");
        props = Stage11LevelBuilder.EnsureLayer("LevelProps");
        Phase6Builder.Folder(Out);

        var shell = Shell();
        var pieces = HouseCatalog.Size.Select(k => Piece(k.Key, k.Value)).Where(p => p != null).ToArray();
        var memories = new[] { Glove(), Photo(), Bottle() };
        var son = Son();
        var sit = Phase6Builder.SingleClipController("SitIdle", "Sit", Stage11AnimBuilder.Clip("SittingIdle"));
        var mode = Mode(shell, pieces, memories, son, sit);

        var n = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night6_20s.asset");
        n.modePrefab = mode;
        n.tileKit = null;
        n.levelPrefab = null;
        n.objective = "Find the three memories";
        n.noDeath = true;
        n.fogDensity = 0f;
        n.fogColor = new Color(0.03f, 0.04f, 0.07f);
        n.lightColor = new Color(0.55f, 0.68f, 1f);     // הירח
        n.lightIntensity = 1.1f;
        n.ambient = new Color(0.19f, 0.2f, 0.25f, 1f);
        n.moveSpeed = 2.8f; n.sprintSpeed = 3.8f; n.jumpHeight = 0f;
        n.cameraDistance = 2.2f; n.shoulderOffset = 0.3f; n.fieldOfView = 65f;
        n.shadowDistance = 4f;
        n.shadowClarity = 0.8f;
        EditorUtility.SetDirty(n);
        AssetDatabase.SaveAssets();
        Debug.Log($"Night 6 built: shell, {pieces.Length}/{HouseCatalog.Size.Count} furniture prefabs");
    }

    // ---------- עזרים ----------

    static Material Mat(string name, float r, float g, float b, float smooth = 0.08f)
    {
        var m = Phase6Builder.Mat("House_" + name, new Color(r, g, b));
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Save(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Out}/{go.name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    // תיבה לפי מלבן על הרצפה. solid = עם Collider בשכבת LevelWalls
    static GameObject Box(Transform parent, string name, Rect plan, float y0, float y1, Material m, bool solid)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.layer = solid ? walls : 0;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(plan.center.x, (y0 + y1) / 2f, plan.center.y);
        go.transform.localScale = new Vector3(plan.width, y1 - y0, plan.height);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static void NoShadow(GameObject go) => go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

    // Collider בלי מודל
    static void Block(Transform parent, string name, Rect plan, float y0, float y1, int layer)
    {
        var t = Child(parent, name);
        t.gameObject.layer = layer;
        t.localPosition = new Vector3(plan.center.x, (y0 + y1) / 2f, plan.center.y);
        t.gameObject.AddComponent<BoxCollider>().size = new Vector3(plan.width, y1 - y0, plan.height);
    }

    // ---------- הקליפה ----------

    static Material WallOf(RoomId id)
    {
        switch (id)
        {
            case RoomId.Living: return Mat("Wall_Living", 0.42f, 0.46f, 0.54f);
            case RoomId.Dining: return Mat("Wall_Dining", 0.72f, 0.58f, 0.46f);
            case RoomId.Kitchen: return Mat("Wall_Kitchen", 0.74f, 0.76f, 0.64f);
            case RoomId.Study: return Mat("Wall_Study", 0.36f, 0.46f, 0.4f);
            case RoomId.Bedroom: return Mat("Wall_Bedroom", 0.66f, 0.56f, 0.56f);
            case RoomId.Son: return Mat("Wall_Son", 0.4f, 0.54f, 0.68f);
            case RoomId.Bathroom: return Mat("Wall_Bathroom", 0.76f, 0.82f, 0.82f, 0.25f);
            case RoomId.Storage: return Mat("Wall_Storage", 0.6f, 0.58f, 0.54f);
            default: return Mat("Wall_Hall", 0.78f, 0.7f, 0.58f);
        }
    }

    static Material FloorOf(RoomId id)
    {
        switch (id)
        {
            case RoomId.Kitchen: return Mat("Floor_Kitchen", 0.62f, 0.6f, 0.56f, 0.3f);
            case RoomId.Bathroom: return Mat("Floor_Bathroom", 0.58f, 0.66f, 0.68f, 0.35f);
            case RoomId.Son: case RoomId.Bedroom: return Mat("Floor_Carpet", 0.5f, 0.45f, 0.42f, 0f);
            case RoomId.Storage: return Mat("Floor_Storage", 0.42f, 0.4f, 0.38f);
            default: return Mat("Floor_Wood", 0.36f, 0.28f, 0.21f, 0.2f);
        }
    }

    static GameObject Shell()
    {
        var root = new GameObject("House_Shell");
        var white = Mat("Trim", 0.86f, 0.84f, 0.8f, 0.15f);
        var ceiling = Mat("Ceiling", 0.8f, 0.79f, 0.76f);
        var outer = Mat("Outer", 0.3f, 0.3f, 0.32f);
        var glass = Phase6Builder.Emissive("House_NightGlass", new Color(0.04f, 0.065f, 0.13f), 0.4f);

        for (int f = 0; f < 2; f++)
        {
            var level = Child(root.transform, "Floor" + f);
            level.localPosition = Vector3.up * f * HouseLayout.Storey;
            foreach (var b in HouseLayout.OuterWalls(f)) Box(level, "Outer", b.plan, b.y0, b.y1, outer, true);
            foreach (var room in HouseLayout.Rooms.Where(r => r.floor == f)) Room(level, room, white, ceiling, glass);
        }
        Box(root.transform, "Roof", Rect.MinMaxRect(0f, 0f, HouseLayout.Width, HouseLayout.Depth), HouseLayout.Storey + HouseLayout.Clear, HouseLayout.Storey * 2f + 2f, ceiling, true); // עבה: אור הירח לא דולף בפינות של התקרה
        Stairs(root.transform, white);
        FrontDoor(root.transform, white);
        Pictures(root.transform);
        Lamps(root.transform);
        return Save(root);
    }

    static void Room(Transform level, HouseRoom room, Material white, Material ceiling, Material glass)
    {
        var t = Child(level, room.id.ToString());
        var wall = WallOf(room.id);
        var floor = FloorOf(room.id);
        foreach (var b in HouseLayout.Walls(room))
        {
            Box(t, "Wall", b.plan, b.y0, b.y1, wall, true);
            if (b.y0 > 0f) continue;
            // פאנל לאורך הקיר. קירות X מתקצרים בפינה, כדי שלא יחפפו לקירות Z
            bool alongZ = b.side == WallSide.West || b.side == WallSide.East;
            Rect i = room.Inner;
            float a = alongZ ? Mathf.Max(b.plan.yMin, i.yMin) : Mathf.Max(b.plan.xMin, i.xMin + 0.02f), e = alongZ ? Mathf.Min(b.plan.yMax, i.yMax) : Mathf.Min(b.plan.xMax, i.xMax - 0.02f);
            if (e > a) Box(t, "Skirting", HouseLayout.AtWall(room, b.side, a, e, 0f, 0.02f), 0f, 0.12f, white, false);
        }

        // רצפה. בקומה השנייה עם חור מעל המדרגות. התקרה של הראשונה: אותו חור
        var parts = room.floor == 1 ? HouseLayout.Without(room.rect, HouseLayout.Well) : new System.Collections.Generic.List<Rect> { room.rect };
        foreach (var r in parts) Box(t, "Ground", r, -0.1f, 0f, floor, true);
        if (room.floor == 0)
            foreach (var r in HouseLayout.Without(room.rect, HouseLayout.Well)) Box(t, "Ceiling", r, HouseLayout.Clear, HouseLayout.Storey - 0.1f, ceiling, true);

        foreach (var o in room.openings)
            if (o.window) Window(t, room, o, white, glass);
            else if (room.id == RoomId.Hall || room.id == RoomId.Landing) DoorFrame(t, room, o, white);
    }

    // משקוף סביב כל עובי הקיר, ובולט 3 ס"מ לשני הצדדים. מכסה את התפר בין צבעי שני החדרים
    static void DoorFrame(Transform t, HouseRoom room, HouseOpening o, Material white)
    {
        const float w = 0.1f, inside = 0.03f, h = HouseLayout.Half;
        Box(t, "Frame", HouseLayout.AtWall(room, o.side, o.Min - w, o.Min + inside, -2f * h - 0.03f, 0.03f), 0f, o.top, white, false);
        Box(t, "Frame", HouseLayout.AtWall(room, o.side, o.Max - inside, o.Max + w, -2f * h - 0.03f, 0.03f), 0f, o.top, white, false);
        Box(t, "Frame", HouseLayout.AtWall(room, o.side, o.Min - w - 0.02f, o.Max + w + 0.02f, -2f * h - 0.045f, 0.045f), o.top - inside, o.top + w, white, false);
    }

    static void Window(Transform t, HouseRoom room, HouseOpening o, Material white, Material glass)
    {
        const float h = HouseLayout.Half, f = 0.05f;
        float mid = (o.bottom + o.top) / 2f;
        System.Func<float, float, float, float, Rect> at = (a, b, near, far) => HouseLayout.AtWall(room, o.side, a, b, near, far);
        NoShadow(Box(t, "Glass", at(o.Min, o.Max, -h - 0.13f, -h - 0.11f), o.bottom, o.top, glass, false));
        // המסגרת מטילה צל: הירח מצייר חלון על הרצפה
        Box(t, "Sash", at(o.Min, o.Min + f, -h - 0.1f, -h - 0.05f), o.bottom, o.top, white, false);
        Box(t, "Sash", at(o.Max - f, o.Max, -h - 0.1f, -h - 0.05f), o.bottom, o.top, white, false);
        Box(t, "Sash", at(o.at - f / 2f, o.at + f / 2f, -h - 0.1f, -h - 0.05f), o.bottom, o.top, white, false);
        Box(t, "Sash", at(o.Min + f, o.at - f / 2f, -h - 0.1f, -h - 0.05f), mid - f / 2f, mid + f / 2f, white, false);
        Box(t, "Sash", at(o.at + f / 2f, o.Max - f, -h - 0.1f, -h - 0.05f), mid - f / 2f, mid + f / 2f, white, false);
        Box(t, "Sill", at(o.Min - 0.06f, o.Max + 0.06f, -h, 0.05f), o.bottom, o.bottom + 0.03f, white, false);
        var c = at(o.Min, o.Max, -h - 0.1f, 0f);
        Block(t, "WindowBlock", c, o.bottom, o.top, walls); // המצלמה לא יוצאת החוצה
        if (room.id == RoomId.Bathroom || room.id == RoomId.Storage) return;
        var cloth = room.id == RoomId.Son ? Mat("Curtain_Son", 0.24f, 0.32f, 0.5f, 0f) : Mat("Curtain", 0.55f, 0.48f, 0.42f, 0f);
        Box(t, "Curtain", at(o.Min - 0.04f, o.Min + 0.18f, 0.015f, 0.05f), o.bottom + 0.05f, o.top + 0.12f, cloth, false);
        Box(t, "Curtain", at(o.Max - 0.18f, o.Max + 0.04f, 0.015f, 0.05f), o.bottom + 0.05f, o.top + 0.12f, cloth, false);
    }

    // 16 מדרגות נראות בלי Collider, ומתחתיהן יתד חלק אחד. מעקים עם Collider ב-LevelProps, כדי שלא יזיזו את המצלמה
    static void Stairs(Transform root, Material white)
    {
        var t = Child(root, "Stairs");
        var wood = Mat("Stair_Tread", 0.36f, 0.22f, 0.13f, 0.25f);
        var rail = Mat("Stair_Rail", 0.27f, 0.16f, 0.1f, 0.3f);
        const float x0 = HouseLayout.StairX0, x1 = HouseLayout.StairX1, z0 = HouseLayout.StairZ0, z1 = HouseLayout.StairZ1;
        for (int i = 0; i < HouseLayout.Steps; i++)
        {
            float a = z0 + i * HouseLayout.Run, top = (i + 1) * HouseLayout.Rise;
            Box(t, "Riser", Rect.MinMaxRect(x0 + 0.02f, a, x1, a + HouseLayout.Run), 0f, top - 0.04f, white, false);
            // המדרגה האחרונה נגמרת בדיוק ליד רצפת הקומה השנייה
            Box(t, "Tread", Rect.MinMaxRect(x0 + 0.01f, a - 0.02f, x1, a + HouseLayout.Run - (i == HouseLayout.Steps - 1 ? 0f : 0.02f)), top - 0.04f, top, wood, false);
        }

        var ramp = Child(t, "Ramp");
        ramp.gameObject.layer = walls;
        var col = ramp.gameObject.AddComponent<MeshCollider>();
        col.sharedMesh = Wedge(x0, x1, HouseLayout.RampZ0, HouseLayout.RampZ1, z1, HouseLayout.Storey);
        col.convex = true;

        // מעקה: לאורך הצד הפתוח, ולמעלה סביב הפתח
        const float rx = x0 - 0.04f, up = HouseLayout.Storey, high = 0.95f;
        float slope = HouseLayout.Rise / HouseLayout.Run;
        for (float z = z0 + 0.15f; z < z1; z += 2f * HouseLayout.Run)
        {
            float y = (z - HouseLayout.RampZ0) * slope;
            if (y + high < HouseLayout.Clear) Box(t, "Post", Around(rx, z, 0.04f), y - 0.05f, y + high, white, false);
        }
        float lowEnd = HouseLayout.RampZ0 + 0.1f, highEnd = HouseLayout.RampZ0 + (HouseLayout.Clear - high - 0.05f) / slope;
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(bar.GetComponent<Collider>());
        bar.name = "Handrail";
        bar.transform.SetParent(t, false);
        float dz = highEnd - lowEnd, mid = (lowEnd + highEnd) / 2f;
        bar.transform.localPosition = new Vector3(rx, (mid - HouseLayout.RampZ0) * slope + high, mid);
        bar.transform.localRotation = Quaternion.Euler(-Mathf.Atan(slope) * Mathf.Rad2Deg, 0f, 0f);
        bar.transform.localScale = new Vector3(0.07f, 0.06f, dz * Mathf.Sqrt(1f + slope * slope));
        bar.GetComponent<MeshRenderer>().sharedMaterial = rail;

        const float wz = HouseLayout.WellZ0 - 0.04f;
        for (float z = wz; z < z1; z += 0.44f) Box(t, "Post", Around(rx, z, 0.04f), up, up + high, white, false);
        for (float x = rx + 0.44f; x < x1; x += 0.44f) Box(t, "Post", Around(x, wz, 0.04f), up, up + high, white, false);
        Box(t, "Handrail", Rect.MinMaxRect(rx - 0.035f, wz - 0.035f, rx + 0.035f, z1), up + high, up + high + 0.06f, rail, false);
        Box(t, "Handrail", Rect.MinMaxRect(rx + 0.035f, wz - 0.035f, x1, wz + 0.035f), up + high, up + high + 0.06f, rail, false);

        Block(t, "RailBlock", Rect.MinMaxRect(x0 - 0.08f, HouseLayout.RampZ0, x0, z1), 0f, HouseLayout.Clear, props);
        Block(t, "RailBlock", Rect.MinMaxRect(x0 - 0.08f, HouseLayout.WellZ0 - 0.08f, x0, z1), up, up + 1.1f, props);
        Block(t, "RailBlock", Rect.MinMaxRect(x0, HouseLayout.WellZ0 - 0.08f, x1, HouseLayout.WellZ0), up, up + 1.1f, props);
    }

    static Rect Around(float x, float z, float w) => Rect.MinMaxRect(x - w / 2f, z - w / 2f, x + w / 2f, z + w / 2f);

    // יתד קמור: עולה מ-(a, 0) אל (b, h), וממשיך ישר עד c. החתך לאורך Z, העובי לאורך X
    static Mesh Wedge(float x0, float x1, float a, float b, float c, float h)
    {
        string path = Out + "/StairRamp.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool made = m == null;
        if (made) m = new Mesh();
        m.Clear();
        m.vertices = new[]
        {
            new Vector3(x0, 0f, a), new Vector3(x0, h, b), new Vector3(x0, h, c), new Vector3(x0, 0f, c),
            new Vector3(x1, 0f, a), new Vector3(x1, h, b), new Vector3(x1, h, c), new Vector3(x1, 0f, c),
        };
        m.triangles = new[]
        {
            0, 2, 1, 0, 3, 2,  4, 5, 6, 4, 6, 7,        // הצדדים
            0, 1, 5, 0, 5, 4,  1, 2, 6, 1, 6, 5,        // השיפוע, והקטע הישר
            2, 3, 7, 2, 7, 6,  3, 0, 4, 3, 4, 7,        // הגב, והתחתית
        };
        m.RecalculateBounds();
        if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    static void FrontDoor(Transform root, Material white)
    {
        var t = Child(root, "FrontDoor");
        var paint = Mat("FrontDoor", 0.24f, 0.13f, 0.1f, 0.3f);
        var knob = Mat("Brass", 0.75f, 0.58f, 0.28f, 0.6f);
        const float x = 6.25f, z = HouseLayout.Half;
        Box(t, "Leaf", Rect.MinMaxRect(x - 0.5f, z, x + 0.5f, z + 0.04f), 0f, 2.15f, paint, false);
        foreach (float y in new[] { 0.3f, 1.2f })
            foreach (int s in new[] { -1, 1 })
                Box(t, "Panel", Rect.MinMaxRect(x + s * 0.23f - 0.17f, z + 0.04f, x + s * 0.23f + 0.17f, z + 0.055f), y, y + 0.7f, paint, false);
        Box(t, "Frame", Rect.MinMaxRect(x - 0.6f, z, x - 0.5f, z + 0.06f), 0f, 2.15f, white, false);
        Box(t, "Frame", Rect.MinMaxRect(x + 0.5f, z, x + 0.6f, z + 0.06f), 0f, 2.15f, white, false);
        Box(t, "Frame", Rect.MinMaxRect(x - 0.62f, z, x + 0.62f, z + 0.07f), 2.15f, 2.27f, white, false);
        var k = Phase6Builder.Prim(PrimitiveType.Sphere, t, "Knob", knob);
        k.localPosition = new Vector3(x + 0.4f, 1.02f, z + 0.09f);
        k.localScale = Vector3.one * 0.07f;
    }

    // תמונות על הקירות של המסדרונות. באחת מהן מסגרת בלי תמונה: היא הזיכרון שחסר
    static void Pictures(Transform root)
    {
        var t = Child(root, "Pictures");
        var frame = Mat("PictureFrame", 0.2f, 0.13f, 0.09f, 0.2f);
        var paper = Mat("PicturePaper", 0.82f, 0.79f, 0.7f);
        var sky = Mat("Picture_Lake", 0.42f, 0.56f, 0.66f);
        var warm = Mat("Picture_Warm", 0.72f, 0.5f, 0.32f);
        var hall = HouseLayout.Get(RoomId.Hall);
        var landing = HouseLayout.Get(RoomId.Landing);
        Picture(t, hall, 5.3f, 0.4f, 0.55f, frame, paper, sky);
        Picture(t, hall, 6.2f, 0.7f, 0.5f, frame, paper, warm);
        Picture(t, hall, 7.1f, 0.4f, 0.55f, frame, paper, null);
        Picture(t, landing, 5f, 0.5f, 0.4f, frame, paper, warm);
        Picture(t, landing, 6f, 0.4f, 0.55f, frame, paper, sky);
        Picture(t, landing, 7f, 0.5f, 0.4f, frame, paper, warm);
    }

    static void Picture(Transform t, HouseRoom room, float z, float w, float h, Material frame, Material paper, Material image)
    {
        float y = room.floor * HouseLayout.Storey + 1.55f;
        System.Func<float, float, Rect> at = (half, deep) => HouseLayout.AtWall(room, WallSide.West, z - half, z + half, 0f, deep);
        Box(t, "Frame", at(w / 2f, 0.03f), y - h / 2f, y + h / 2f, frame, false);
        Box(t, "Paper", at(w / 2f - 0.04f, 0.035f), y - h / 2f + 0.04f, y + h / 2f - 0.04f, paper, false);
        if (image != null) Box(t, "Image", at(w / 2f - 0.09f, 0.04f), y - h / 2f + 0.09f, y + h / 2f - 0.09f, image, false);
        if (image == null) return;
        // אופק
        float low = y - h / 2f + 0.09f, tall = h - 0.18f;
        Box(t, "Ground", at(w / 2f - 0.09f, 0.044f), low, low + tall * 0.3f, Mat("Picture_Ground", 0.3f, 0.34f, 0.22f), false);
    }

    // ---------- אורות ----------

    // בכל חדר: Spot רחב עם צל מהתקרה (האור לא עובר קירות), ומילוי קטן בלי צל. הסלון חשוך: רק הירח.
    // "Always" דולק תמיד. את השאר HouseMode מדליק לפי הקומה
    static void Lamps(Transform root)
    {
        var t = Child(root, "Lamps");
        var warm = new Color(1f, 0.74f, 0.46f);
        Lamp(t, "Hall", new Vector3(6.25f, 0f, 1.6f), warm, 5f);
        Lamp(t, "Always_Hall", new Vector3(6.6f, 0f, 9.2f), warm, 7f);
        Lamp(t, "Kitchen", Center(RoomId.Kitchen), new Color(1f, 0.84f, 0.62f), 13f);
        Lamp(t, "Dining", Center(RoomId.Dining), warm, 9f);
        Lamp(t, "Study", Center(RoomId.Study), new Color(1f, 0.68f, 0.38f), 8f);
        Lamp(t, "Always_Landing", new Vector3(6.6f, HouseLayout.Storey, 9.2f), warm, 7f);
        Lamp(t, "Landing", new Vector3(6.25f, HouseLayout.Storey, 2f), warm, 4f);
        Lamp(t, "Bedroom", Center(RoomId.Bedroom), new Color(1f, 0.66f, 0.42f), 7f);
        Lamp(t, "Son", Center(RoomId.Son), new Color(1f, 0.78f, 0.52f), 9f);
        Lamp(t, "Bathroom", Center(RoomId.Bathroom), new Color(0.86f, 0.94f, 1f), 11f);
        Lamp(t, "Storage", Center(RoomId.Storage), new Color(1f, 0.8f, 0.55f), 7f);
        // מנורת קיר מעל המדרגות
        var sconce = Phase6Builder.Emissive("House_Bulb", new Color(1f, 0.8f, 0.55f), 2.2f);
        NoShadow(Box(t, "Sconce", Rect.MinMaxRect(8.78f, 5.3f, 8.9f, 5.5f), 3.75f, 4.05f, sconce, false));
        Point(t, "Always_Stairs", new Vector3(8.45f, 3.9f, 5.4f), warm, 1.6f, 3.6f);
        // הסלון: כחול חלש מהחלונות, רק כדי שיראו את הצל עומד
        var moon = Point(t, "MoonFill", new Vector3(0.15f, 2.2f, 3f), new Color(0.42f, 0.55f, 1f), 7f, 5f);
        moon.type = LightType.Spot;
        moon.spotAngle = 130f;
        moon.innerSpotAngle = 40f;
        moon.transform.localRotation = Quaternion.Euler(28f, 90f, 0f);
        Point(t, "MoonFill2", new Vector3(2.5f, 1.8f, 3f), new Color(0.45f, 0.56f, 0.95f), 0.9f, 4f);
    }

    static Vector3 Center(RoomId id) => HouseLayout.Get(id).Center;

    static void Lamp(Transform t, string name, Vector3 floor, Color c, float power)
    {
        var bulb = Phase6Builder.Emissive("House_Bulb", new Color(1f, 0.8f, 0.55f), 2.2f);
        var fixture = Mat("LampFixture", 0.25f, 0.22f, 0.2f, 0.3f);
        float top = floor.y + HouseLayout.Clear;
        var cord = Phase6Builder.Prim(PrimitiveType.Cylinder, t, "Cord", fixture);
        cord.localPosition = new Vector3(floor.x, top - 0.1f, floor.z);
        cord.localScale = new Vector3(0.03f, 0.1f, 0.03f);
        var shade = Phase6Builder.Prim(PrimitiveType.Cylinder, t, "Shade", bulb);
        shade.localPosition = new Vector3(floor.x, top - 0.25f, floor.z);
        shade.localScale = new Vector3(0.36f, 0.06f, 0.36f);
        NoShadow(cord.gameObject);
        NoShadow(shade.gameObject);

        var spot = Child(t, name).gameObject.AddComponent<Light>();
        spot.transform.localPosition = new Vector3(floor.x, top - 0.33f, floor.z);
        spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        spot.type = LightType.Spot;
        spot.spotAngle = 155f;
        spot.innerSpotAngle = 70f;
        spot.range = 7f;
        spot.color = c;
        spot.intensity = power;
        spot.shadows = LightShadows.Soft;
        var tier = new SerializedObject(spot.gameObject.AddComponent<UniversalAdditionalLightData>());
        tier.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = 1;
        tier.ApplyModifiedPropertiesWithoutUndo(); // 512: כל האורות של קומה נכנסים לאטלס
        // קירות ותקרה. הטווח קצר מהמרחק לחדר השכן, ולכן כמעט לא דולף
        Point(t, name + "_Fill", new Vector3(floor.x, floor.y + 1.95f, floor.z), c, power * 0.2f, 3.4f);
    }

    static Light Point(Transform parent, string name, Vector3 pos, Color c, float intensity, float range)
    {
        var l = Child(parent, name).gameObject.AddComponent<Light>();
        l.transform.localPosition = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // ---------- רהיטים ----------

    static GameObject Piece(string name, Vector3 size)
    {
        var fbx = Phase6Builder.Load(Furniture, name); // כבר מדווח אם חסר
        if (fbx == null) return null;
        var root = new GameObject(name) { layer = props };
        Phase6Builder.Fit(fbx, root.transform, size);
        Paint(root, name);
        var box = root.AddComponent<BoxCollider>();
        box.size = size;
        box.center = Vector3.up * size.y / 2f;
        if (name == "lampRoundTable" || name == "lampSquareTable") Point(root.transform, "TableLamp", new Vector3(0f, size.y * 0.75f, -0.1f), new Color(1f, 0.7f, 0.4f), 0.8f, 2.2f);
        return Save(root);
    }

    // הצבעים של Kenney ורודים וטורקיז: צבעים של בית אמיתי. לפי שם החומר במודל, ולפעמים גם לפי הרהיט
    static void Paint(GameObject root, string name)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            var all = r.sharedMaterials;
            for (int i = 0; i < all.Length; i++) { var m = Repaint(name, all[i] != null ? all[i].name : ""); if (m != null) all[i] = m; }
            r.sharedMaterials = all;
        }
    }

    static Material Repaint(string piece, string m)
    {
        bool kitchen = piece.StartsWith("kitchen"), screen = piece == "televisionModern" || piece == "computerScreen" || piece == "laptop";
        switch (m)
        {
            case "wood":
                if (kitchen) return Mat("Kitchen_Front", 0.66f, 0.63f, 0.54f, 0.2f);
                if (piece.StartsWith("cardboard")) return Mat("Cardboard", 0.52f, 0.38f, 0.24f, 0f);
                return Mat("Wood", 0.42f, 0.27f, 0.16f, 0.2f);
            case "woodDark": return piece.StartsWith("cardboard") ? Mat("CardboardDark", 0.4f, 0.29f, 0.18f, 0f) : Mat("WoodDark", 0.26f, 0.16f, 0.1f, 0.2f);
            case "plant": return Mat("Plant", 0.2f, 0.34f, 0.16f);
            case "carpetWhite": return Mat("Linen", 0.78f, 0.76f, 0.72f);
            case "carpetDarker": return Mat("Rug_Border", 0.24f, 0.13f, 0.11f, 0f);
            case "carpet":
                if (piece.StartsWith("rug")) return Mat("Rug", 0.4f, 0.24f, 0.19f, 0f);
                if (piece == "bedSingle") return Mat("Blanket_Son", 0.2f, 0.28f, 0.44f, 0f);
                if (piece == "bedDouble") return Mat("Blanket", 0.5f, 0.42f, 0.4f, 0f);
                if (piece == "tableCloth") return Mat("TableCloth", 0.7f, 0.65f, 0.55f, 0f);
                if (piece == "chairDesk") return Mat("OfficeChair", 0.15f, 0.16f, 0.19f, 0.2f);
                if (piece == "chairCushion") return Mat("Cushion", 0.42f, 0.24f, 0.16f, 0f);
                return Mat("Sofa", 0.4f, 0.36f, 0.33f, 0f);
            case "metalDark": case "metal":
                return screen ? Mat("Screen", 0.04f, 0.045f, 0.05f, 0.4f) : null;
            case "lamp":
                return piece.Contains("Table") ? Phase6Builder.Emissive("House_LampOn", new Color(1f, 0.78f, 0.5f), 1.3f) : Mat("LampOff", 0.7f, 0.64f, 0.52f);
            default: return null;
        }
    }

    // ---------- זיכרונות ----------

    // רדיוס 0.6 חייב להישאר (HouseGenerator.PickupReach). הפריט עומד על רהיט ולא מסתובב: רק אור חם קטן מסמן אותו
    static GameObject Memory(string id, string label, out Transform look)
    {
        var root = new GameObject("Memory_" + id);
        var ball = root.AddComponent<SphereCollider>();
        ball.isTrigger = true;
        ball.radius = 0.6f;
        var c = root.AddComponent<Collectible>();
        c.id = id;
        c.label = label;
        look = Child(root.transform, "Look");
        var so = new SerializedObject(c);
        so.FindProperty("model").objectReferenceValue = look;
        so.FindProperty("spin").floatValue = 0f;
        so.FindProperty("bob").floatValue = 0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        Point(root.transform, "Always_Glow", new Vector3(0f, 0.35f, -0.1f), new Color(1f, 0.82f, 0.55f), 0.7f, 1.4f);
        return root;
    }

    static void Part(Transform parent, PrimitiveType type, string name, Material m, Vector3 pos, Vector3 scale, float x = 0f, float y = 0f, float z = 0f)
    {
        var p = Phase6Builder.Prim(type, parent, name, m);
        p.localPosition = pos;
        p.localScale = scale;
        p.localRotation = Quaternion.Euler(x, y, z);
    }

    // כפפת בייסבול פתוחה כלפי החדר (+Z), עם כדור בפנים
    static GameObject Glove()
    {
        var root = Memory("glove", "the baseball glove", out var look);
        var leather = Mat("Leather", 0.45f, 0.24f, 0.11f, 0.25f);
        var dark = Mat("LeatherDark", 0.27f, 0.14f, 0.07f, 0.2f);
        var ball = Mat("Baseball", 0.92f, 0.9f, 0.84f);
        var red = Mat("BaseballSeam", 0.7f, 0.12f, 0.1f);
        Part(look, PrimitiveType.Sphere, "Palm", leather, new Vector3(0f, 0.13f, 0f), new Vector3(0.26f, 0.24f, 0.12f));
        Part(look, PrimitiveType.Sphere, "Pocket", dark, new Vector3(0f, 0.15f, 0.025f), new Vector3(0.19f, 0.17f, 0.09f));
        for (int i = 0; i < 4; i++)
        {
            float a = -21f + i * 13f, r = a * Mathf.Deg2Rad;
            Part(look, PrimitiveType.Capsule, "Finger", leather, new Vector3(-0.035f + Mathf.Sin(-r) * -0.17f, 0.12f + Mathf.Cos(r) * 0.17f, 0.012f), new Vector3(0.062f, 0.085f, 0.06f), 10f, 0f, -a);
        }
        Part(look, PrimitiveType.Capsule, "Thumb", leather, new Vector3(0.14f, 0.17f, 0.03f), new Vector3(0.066f, 0.08f, 0.066f), 10f, 0f, -38f);
        Part(look, PrimitiveType.Cube, "Web", dark, new Vector3(0.088f, 0.245f, 0.015f), new Vector3(0.075f, 0.09f, 0.02f), 0f, 0f, -24f);
        Part(look, PrimitiveType.Cylinder, "Cuff", dark, new Vector3(0f, 0.03f, 0f), new Vector3(0.19f, 0.03f, 0.1f));
        Part(look, PrimitiveType.Sphere, "Ball", ball, new Vector3(0.01f, 0.15f, 0.075f), Vector3.one * 0.085f);
        Part(look, PrimitiveType.Cylinder, "Seam", red, new Vector3(0.01f, 0.15f, 0.075f), new Vector3(0.0862f, 0.002f, 0.0862f), 70f, 0f, 20f);
        return Save(root);
    }

    // תמונה משפחתית: שלושה, והאב בקצה, קצת בצד
    static GameObject Photo()
    {
        var root = Memory("photo", "the family photo", out var look);
        var wood = Mat("PhotoFrame", 0.5f, 0.32f, 0.16f, 0.3f);
        var paper = Mat("PicturePaper", 0.82f, 0.79f, 0.7f);
        var lake = Mat("Picture_Lake", 0.42f, 0.56f, 0.66f);
        var grass = Mat("Photo_Grass", 0.38f, 0.48f, 0.28f);
        var skin = Mat("Photo_Skin", 0.85f, 0.66f, 0.54f);
        var cloth = new[] { Mat("Photo_Boy", 0.75f, 0.25f, 0.2f), Mat("Photo_Mother", 0.85f, 0.78f, 0.55f), Mat("Photo_Father", 0.25f, 0.3f, 0.38f) };
        var tilt = Child(look, "Tilt");
        tilt.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        Part(tilt, PrimitiveType.Cube, "Frame", wood, new Vector3(0f, 0.17f, 0f), new Vector3(0.42f, 0.33f, 0.025f));
        Part(tilt, PrimitiveType.Cube, "Paper", paper, new Vector3(0f, 0.17f, 0.012f), new Vector3(0.37f, 0.28f, 0.01f));
        Part(tilt, PrimitiveType.Cube, "Lake", lake, new Vector3(0f, 0.19f, 0.016f), new Vector3(0.32f, 0.18f, 0.008f));
        Part(tilt, PrimitiveType.Cube, "Grass", grass, new Vector3(0f, 0.082f, 0.016f), new Vector3(0.32f, 0.05f, 0.012f));
        float[] x = { -0.075f, -0.015f, 0.09f }, h = { 0.09f, 0.125f, 0.14f };
        for (int i = 0; i < 3; i++)
        {
            Part(tilt, PrimitiveType.Cube, "Body", cloth[i], new Vector3(x[i], 0.07f + h[i] * 0.4f, 0.02f), new Vector3(0.042f, h[i] * 0.8f, 0.01f));
            Part(tilt, PrimitiveType.Sphere, "Head", skin, new Vector3(x[i], 0.07f + h[i] * 0.98f, 0.021f), new Vector3(0.036f, 0.04f, 0.012f));
        }
        Part(look, PrimitiveType.Cube, "Stand", wood, new Vector3(0f, 0.1f, -0.075f), new Vector3(0.05f, 0.22f, 0.012f), 18f);
        return Save(root);
    }

    static GameObject Bottle()
    {
        var root = Memory("bottle", "the bottle", out var look);
        var glass = Mat("BottleGlass", 0.32f, 0.14f, 0.04f, 0.85f);
        var label = Mat("BottleLabel", 0.86f, 0.8f, 0.64f);
        var cap = Mat("BottleCap", 0.1f, 0.09f, 0.08f, 0.4f);
        var drink = Mat("Whisky", 0.66f, 0.34f, 0.08f, 0.8f);
        var clear = Mat("Tumbler", 0.7f, 0.76f, 0.8f, 0.85f);
        Part(look, PrimitiveType.Cylinder, "Body", glass, new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.12f, 0.12f));
        Part(look, PrimitiveType.Sphere, "Shoulder", glass, new Vector3(0f, 0.24f, 0f), new Vector3(0.12f, 0.08f, 0.12f));
        Part(look, PrimitiveType.Cylinder, "Neck", glass, new Vector3(0f, 0.31f, 0f), new Vector3(0.042f, 0.06f, 0.042f));
        Part(look, PrimitiveType.Cylinder, "Cap", cap, new Vector3(0f, 0.38f, 0f), new Vector3(0.048f, 0.015f, 0.048f));
        Part(look, PrimitiveType.Cylinder, "Label", label, new Vector3(0f, 0.125f, 0f), new Vector3(0.1225f, 0.055f, 0.1225f));
        Part(look, PrimitiveType.Cylinder, "Glass", clear, new Vector3(0.14f, 0.045f, 0.03f), new Vector3(0.08f, 0.045f, 0.08f));
        Part(look, PrimitiveType.Cylinder, "Drink", drink, new Vector3(0.14f, 0.0465f, 0.03f), new Vector3(0.07f, 0.045f, 0.07f));
        return Save(root);
    }

    // ---------- הבן ----------

    // אותו גוף של הגיבור בגיל הזה, בחולצה אפורה
    static GameObject Son()
    {
        var hero = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Hero/Hero_Casual.prefab");
        var shirt = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Hero_Shirt_Grey.mat");
        if (hero == null) { Debug.LogError("Night 6: missing Hero_Casual"); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(hero);
        go.name = "Son_14";
        foreach (var r in go.GetComponentsInChildren<Renderer>()) if (shirt != null && r.name.Contains("Shirt")) r.sharedMaterial = shirt;
        return Save(go);
    }

    // ---------- Mode ----------

    static HouseMode Mode(GameObject shell, GameObject[] pieces, GameObject[] memories, GameObject son, RuntimeAnimatorController sit)
    {
        string path = Root + "/Prefabs/Mode_House.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            var fresh = new GameObject("Mode_House");
            fresh.AddComponent<HouseMode>();
            PrefabUtility.SaveAsPrefabAsset(fresh, path);
            Object.DestroyImmediate(fresh);
        }
        var root = PrefabUtility.LoadPrefabContents(path);
        var so = new SerializedObject(root.GetComponent<HouseMode>());
        so.FindProperty("shell").objectReferenceValue = shell;
        so.FindProperty("sonPrefab").objectReferenceValue = son;
        so.FindProperty("sonController").objectReferenceValue = sit;
        Fill(so.FindProperty("pieces"), pieces);
        Fill(so.FindProperty("memoryPrefabs"), memories);
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<HouseMode>();
    }

    static void Fill(SerializedProperty list, GameObject[] items)
    {
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
