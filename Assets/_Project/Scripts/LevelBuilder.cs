using System.Collections.Generic;
using UnityEngine;

public static class LevelBuilder
{
    public const float CeilingHeight = 3f;

    public static LevelInfo Build(LevelData lvl, TileKit kit, int seed, Transform parent)
    {
        var root = new GameObject("Level_Generated").transform;
        root.SetParent(parent, false);
        var rng = new System.Random(seed); // גם הקישוט דטרמיניסטי
        float s = kit.cellSize;

        BuildGround(lvl, kit, root, s);
        AddFallZone(root, new Vector3((lvl.width - 1) * s / 2f, -6f, (lvl.height - 1) * s / 2f), new Vector2((lvl.width + 6) * s, (lvl.height + 6) * s));

        // תקרה (רק במקומות סגורים): לוח בגובה 3 מ' מעל כל הרשת והטבעת, עם Collider בשכבת LevelWalls כדי שהמצלמה לא תיכנס אליה
        if (kit.ceilingMaterial != null)
        {
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Ceiling";
            ceiling.transform.SetParent(root, false);
            ceiling.transform.localScale = new Vector3((lvl.width + 2) * s, 0.2f, (lvl.height + 2) * s);
            ceiling.transform.localPosition = new Vector3((lvl.width - 1) * s / 2f, CeilingHeight + 0.1f, (lvl.height - 1) * s / 2f);
            var r = ceiling.GetComponent<Renderer>();
            r.sharedMaterial = kit.ceilingMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // אחרת כל השלב בצל של התקרה
            int layer = LayerMask.NameToLayer("LevelWalls");
            if (layer >= 0) ceiling.layer = layer;
        }

        BuildBlocked(lvl, kit, seed, root, rng);
        AddSafetyWalls(lvl.width, lvl.height, root, s);

        // נקודת התחלה, עם המבט לכיוון היעד
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root, false);
        spawn.localPosition = Cell(lvl.start.x, lvl.start.y, s);
        spawn.localRotation = Quaternion.LookRotation(Vector3.right);

        // יעד
        Spawn(kit.goalPrefab, root, Cell(lvl.goal.x, lvl.goal.y, s), -90f);

        // סכנות
        foreach (var patrol in lvl.hazards)
        {
            Vector3 a = Cell(patrol[0].x, patrol[0].y, s);
            Vector3 b = Cell(patrol[^1].x, patrol[^1].y, s);
            var hazard = Spawn(kit.hazardPrefab, root, a, 0f).GetComponent<Hazard>();
            hazard.a = root.TransformPoint(a);
            hazard.b = root.TransformPoint(b);
        }

        var info = root.gameObject.AddComponent<LevelInfo>();
        info.spawnPoint = spawn;
        info.crowded = kit.ceilingMaterial != null;

        // המסלול בעולם, בשביל הצל (Bfs לא משתמש ב-rng, כך שהשלב נשאר זהה)
        var route = LevelGenerator.Bfs(lvl, null);
        if (route != null)
            foreach (var c in route) info.route.Add(root.TransformPoint(Cell(c.x, c.y, s)));
        AddCover(lvl, root, s, info);
        var walk = new bool[lvl.width, lvl.height];
        for (int x = 0; x < lvl.width; x++) for (int y = 0; y < lvl.height; y++) walk[x, y] = lvl.grid[x, y] == Tile.Floor;
        info.grids.Add(new WalkGrid { walk = walk, origin = root.position, cell = s });
        return info;
    }

    // מסתורים לצל: גזעים, פינות של בלוקים גבוהים, ומעל גדרות נמוכות. רק ליד המסלול
    static void AddCover(LevelData lvl, Transform root, float s, LevelInfo info)
    {
        bool Near(Vector3 p) => Vector3.Distance(info.PointAt(info.ArcAt(p)), new Vector3(p.x, info.route[0].y, p.z)) < s * 1.6f;
        if (info.route.Count < 2) return;
        Physics.SyncTransforms(); // בשביל bounds של קוליידרים שנוצרו עכשיו
        foreach (var crown in root.GetComponentsInChildren<TreeCrown>()) info.crowns.Add(crown.World);
        foreach (var col in root.GetComponentsInChildren<CapsuleCollider>())
            if (!col.isTrigger && !col.GetComponentInParent<Hazard>() && Near(col.transform.position))
                info.AddTrunk(new Vector3(col.bounds.center.x, root.position.y, col.bounds.center.z), col.bounds.extents.x);

        bool Free(int x, int y) => x >= 0 && y >= 0 && x < lvl.width && y < lvl.height && lvl.grid[x, y] != Tile.Blocked;
        foreach (Transform holder in root)
        {
            if (holder.name != "Block") continue;
            var rs = holder.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.y < 1.7f || !Near(b.center)) continue;
            Vector3 local = root.InverseTransformPoint(b.center);
            int cx = Mathf.RoundToInt(local.x / s), cy = Mathf.RoundToInt(local.z / s);
            for (int dx = -1; dx <= 1; dx += 2)
                for (int dy = -1; dy <= 1; dy += 2)
                    if (Free(cx + dx, cy) && Free(cx, cy + dy)) // פינה בולטת, פתוחה משני הצדדים
                        info.AddCorner(new Vector3(b.center.x + b.extents.x * dx, root.position.y, b.center.z + b.extents.z * dy), Vector3.right * dx, Vector3.forward * dy);
        }

        foreach (Transform edge in root)
        {
            if (!edge.TryGetComponent(out BoxCollider box) || !edge.name.Contains("Edge") && !edge.name.Contains("Barrier")) continue;
            float h = box.bounds.size.y;
            if (h < 0.6f || h > 1.7f || !Near(edge.position)) continue;
            info.AddOver(new Vector3(edge.position.x, root.position.y, edge.position.z), edge.forward, h); // forward = אל הרצפה
        }
    }

    // ---------- קרקע ובורות ----------

    internal const float SlabThickness = 0.2f;
    const float PitDepth = 3f, PitMargin = 0.2f;

    static void BuildGround(LevelData lvl, TileKit kit, Transform root, float s)
    {
        if (lvl.holes.Count == 0) // לוח אחד מתחת לכל הרשת והטבעת שמסביבה
        {
            Slab(root, "Ground", kit.groundMaterial, new Vector3((lvl.width - 1) * s / 2f, -SlabThickness / 2f, (lvl.height - 1) * s / 2f),
                new Vector3((lvl.width + 2) * s, SlabThickness, (lvl.height + 2) * s));
            return;
        }
        // עם בורות: כל שורה היא רצועות שמדלגות על הבורות
        for (int y = -1; y <= lvl.height; y++)
            for (int x = -1; x <= lvl.width; x++)
            {
                if (lvl.holes.Contains(new Vector2Int(x, y))) { BuildPit(kit, root, Cell(x, y, s), s); continue; }
                int from = x;
                while (x < lvl.width && !lvl.holes.Contains(new Vector2Int(x + 1, y))) x++;
                Slab(root, "Ground", kit.groundMaterial, new Vector3((from + x) * s / 2f, -SlabThickness / 2f, y * s), new Vector3((x - from + 1) * s, SlabThickness, s));
            }
    }

    // בור: שוליים צרים של קרקע, שפה כהה, דפנות וקרקעית. נופלים = מוות
    internal static void BuildPit(TileKit kit, Transform root, Vector3 pos, float s)
    {
        var pit = kit.pitMaterial != null ? kit.pitMaterial : kit.groundMaterial;
        float open = s - 2f * PitMargin, edge = s / 2f - PitMargin / 2f;
        Slab(root, "Ground", kit.groundMaterial, pos + new Vector3(0f, -SlabThickness / 2f, edge), new Vector3(s, SlabThickness, PitMargin));
        Slab(root, "Ground", kit.groundMaterial, pos + new Vector3(0f, -SlabThickness / 2f, -edge), new Vector3(s, SlabThickness, PitMargin));
        Slab(root, "Ground", kit.groundMaterial, pos + new Vector3(edge, -SlabThickness / 2f, 0f), new Vector3(PitMargin, SlabThickness, open));
        Slab(root, "Ground", kit.groundMaterial, pos + new Vector3(-edge, -SlabThickness / 2f, 0f), new Vector3(PitMargin, SlabThickness, open));

        const float rim = 0.12f;
        foreach (var d in Dirs)
        {
            var dir = new Vector3(d.x, 0f, d.y);
            bool alongX = d.y != 0;
            // הדופן יורדת מתחת לקרקע, והשפה בולטת 3 ס"מ מעליה כדי שיראו את הבור מרחוק
            Slab(root, "PitWall", pit, pos + dir * (open / 2f + 0.05f) + Vector3.down * (PitDepth / 2f + SlabThickness), new Vector3(alongX ? open + 0.2f : 0.1f, PitDepth, alongX ? 0.1f : open));
            var r = Slab(root, "PitRim", pit, pos + dir * (open / 2f + rim / 2f - 0.02f) + Vector3.up * 0.005f, new Vector3(alongX ? open + 2f * rim : rim, 0.05f, alongX ? rim : open));
            Object.Destroy(r.GetComponent<Collider>());
        }
        Slab(root, "PitFloor", pit, pos + Vector3.down * (PitDepth + SlabThickness + 0.05f), new Vector3(open + 0.2f, 0.1f, open + 0.2f));
        AddKillBox(root, "Hole", pos + Vector3.down * 1.6f, new Vector3(open, 2.4f, open));
    }

    internal static GameObject Slab(Transform root, string name, Material mat, Vector3 pos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void AddKillBox(Transform root, string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        go.AddComponent<KillZone>().cause = DeathCause.Hole;
    }

    // רשת ביטחון מתחת לשלב: מי שנפל החוצה חוזר להתחלה במקום ליפול לנצח
    public static void AddFallZone(Transform root, Vector3 localCenter, Vector2 size) =>
        AddKillBox(root, "FallZone", localCenter, new Vector3(size.x, 2f, size.y));

    internal static Vector3 Cell(int x, int y, float s) => new Vector3(x * s, 0f, y * s);

    internal static GameObject Spawn(GameObject prefab, Transform root, Vector3 localPos, float yRot)
    {
        var go = Object.Instantiate(prefab, root);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
        return go;
    }

    // מודל קטן (שיח) תופס רק חלק מהמשבצת, אבל הקיר הבלתי נראה תופס את כולה, כך שנתקעים באוויר.
    // ממלאים את המשבצת בכמה עותקים כדי שהחסימה תיראה בגודל האמיתי שלה. rng נפרד לכל משבצת,
    // כדי לא לשנות את רצף ה-rng הראשי (ואיתו את בחירת המודלים בשאר השלב).
    static void FillCell(GameObject first, GameObject prefab, Transform root, Vector3 cellPos, float s, int seed, int x, int y)
    {
        var rs = first.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        float scale = Mathf.Max(0.0001f, root.lossyScale.x);
        float footprint = Mathf.Max(b.size.x, b.size.z) / scale;
        if (footprint >= s * 0.6f) return; // עצים וגדרות כבר ממלאים את המשבצת

        int n = Mathf.Clamp(Mathf.CeilToInt(s / Mathf.Max(0.01f, footprint)), 2, 4);
        float step = s / n;
        var rng = new System.Random(seed ^ (x * 73856093) ^ (y * 19349663));
        bool usedFirst = false;
        for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
        {
            Vector3 jitter = new Vector3((float)(rng.NextDouble() - 0.5), 0f, (float)(rng.NextDouble() - 0.5)) * step * 0.12f;
            Vector3 p = cellPos + new Vector3(-s / 2f + step * (i + 0.5f), 0f, -s / 2f + step * (j + 0.5f)) + jitter;
            float yaw = (float)rng.NextDouble() * 360f;
            var go = usedFirst ? Spawn(prefab, root, p, yaw) : first;
            if (!usedFirst) { go.transform.localPosition = p; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); usedFirst = true; }
            go.transform.localScale *= 1.1f + (float)rng.NextDouble() * 0.25f;
        }
    }

    // ---------- משבצות חסומות וטבעת הגבול. כלל: ה-Collider הוא תמיד מה שרואים ----------

    static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
    const float MinBlockHeight = 1.4f; // חסימה מלאה גבוהה מכל קפיצה

    static void BuildBlocked(LevelData lvl, TileKit kit, int seed, Transform root, System.Random rng)
    {
        float s = kit.cellSize;
        bool IsFloor(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < lvl.width && c.y < lvl.height && lvl.grid[c.x, c.y] == Tile.Floor;
        bool IsOpen(Vector2Int c) => IsFloor(c) || lvl.holes.Contains(c); // גם צד של בור צריך גדר
        bool Outside(Vector2Int c) => c.x < 0 || c.y < 0 || c.x >= lvl.width || c.y >= lvl.height;

        // קודם מחליטים מה עומד בכל משבצת (באותו סדר rng כמו תמיד), ורק אז בונים, כי הצדדים תלויים בשכנים
        var trees = new Dictionary<Vector2Int, Vector2Int>(); // עץ -> הכיוון הפתוח שלו (zero = סגור)
        for (int x = -1; x <= lvl.width; x++)
        for (int y = -1; y <= lvl.height; y++)
        {
            var c = new Vector2Int(x, y);
            if (IsOpen(c)) continue;
            var prefab = kit.blockers[rng.Next(kit.blockers.Length)];
            float yaw = rng.Next(4) * 90f;
            Vector3 pos = Cell(x, y, s);

            if (kit.blockStyle == TileKit.BlockStyle.EdgeBarrier)
            {
                foreach (var d in Dirs)
                    if (IsOpen(c + d)) SpawnEdge(root, kit, c, d, seed, false);
                continue;
            }

            var blocker = Spawn(prefab, root, pos, yaw);
            if (kit.blockStyle == TileKit.BlockStyle.TreeNiche && prefab.GetComponentInChildren<Collider>() != null)
            {
                var open = Vector2Int.zero;
                if (!Outside(c))
                    foreach (var d in Dirs) if (IsFloor(c + d)) { open = d; break; }
                trees[c] = open;
                continue;
            }

            var holder = new GameObject("Block").transform;
            holder.SetParent(root, false);
            blocker.transform.SetParent(holder, true);
            FillCell(blocker, prefab, holder, pos, s, seed, x, y);
            if (kit.blockStyle == TileKit.BlockStyle.ModelMesh) AddMeshColliders(holder);
            else AddBlock(holder, pos, s, kit.blockStyle == TileKit.BlockStyle.Solid ? MinBlockHeight : 0f);
        }

        foreach (var kv in trees)
            foreach (var d in Dirs)
            {
                Vector2Int c = kv.Key, n = c + d;
                if (IsOpen(n)) { if (d != kv.Value) SpawnEdge(root, kit, c, d, seed, false); }
                else if (trees.TryGetValue(n, out var other))
                {
                    // בין שני עצים מספיק שיח אחד על הגבול, ורק אם אחד מהם פתוח לשחקן
                    bool first = d == Vector2Int.right || d == Vector2Int.up;
                    if (first && (kv.Value != Vector2Int.zero || other != Vector2Int.zero)) SpawnEdge(root, kit, c, d, seed, true);
                }
            }
    }

    // קטע גדר או שיחים לאורך צד של משבצת. onLine = על קו הגבול, אחרת צמוד לגבול מבפנים
    static void SpawnEdge(Transform root, TileKit kit, Vector2Int cell, Vector2Int dir, int seed, bool onLine)
    {
        if (kit.edgePrefabs == null || kit.edgePrefabs.Length == 0) return;
        int side = System.Array.IndexOf(Dirs, dir);
        var rng = new System.Random(seed ^ (cell.x * 73856093) ^ (cell.y * 19349663) ^ (side * 83492791));
        var prefab = kit.edgePrefabs[rng.Next(kit.edgePrefabs.Length)];
        float depth = prefab.TryGetComponent(out BoxCollider box) ? box.size.z : 0f;
        Vector3 pos = Cell(cell.x, cell.y, kit.cellSize) + new Vector3(dir.x, 0f, dir.y) * (kit.cellSize / 2f - (onLine ? 0f : depth / 2f + 0.01f));
        var go = Spawn(prefab, root, pos, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg);
        // בפינה שני קטעים חופפים: 1 ס"מ פנימה והבדל קטן בגובה, כדי ששום פאה לא תהיה באותו מישור (z-fighting)
        if (dir.y != 0) go.transform.localScale = new Vector3(1f, 0.985f, 1f);
    }

    // תיבה בגודל המשבצת ובגובה מה שעומד בה
    static void AddBlock(Transform holder, Vector3 cellPos, float s, float minHeight)
    {
        float top = 0f;
        foreach (var r in holder.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - holder.position.y);
        float h = Mathf.Max(minHeight, top);
        var box = holder.gameObject.AddComponent<BoxCollider>();
        box.center = cellPos + Vector3.up * h / 2f;
        float inset = minHeight > 0f ? 0f : 0.2f; // שיחים: הקצוות דלילים, אז התיבה מעט קטנה מהמשבצת
        box.size = new Vector3(s - inset, h, s - inset);
        SetLayer(holder.gameObject, minHeight > 0f ? "LevelWalls" : "LevelProps");
    }

    static void AddMeshColliders(Transform holder)
    {
        foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
        {
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            SetLayer(mf.gameObject, "LevelWalls");
        }
    }

    // קירות בלתי נראים רק מחוץ לטבעת הגבול, במקום שהשחקן לא אמור להגיע אליו
    internal static void AddSafetyWalls(int cellsX, int cellsY, Transform root, float s)
    {
        float w = (cellsX + 2) * s, d = (cellsY + 2) * s;
        Vector3 mid = new Vector3((cellsX - 1) * s / 2f, 3f, (cellsY - 1) * s / 2f);
        void Wall(Vector3 pos, Vector3 size)
        {
            var go = new GameObject("SafetyWall");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.AddComponent<BoxCollider>().size = size;
            SetLayer(go, "LevelWalls");
        }
        Wall(mid + Vector3.right * w / 2f, new Vector3(0.5f, 6f, d));
        Wall(mid + Vector3.left * w / 2f, new Vector3(0.5f, 6f, d));
        Wall(mid + Vector3.forward * d / 2f, new Vector3(w, 6f, 0.5f));
        Wall(mid + Vector3.back * d / 2f, new Vector3(w, 6f, 0.5f));
    }

    internal static void SetLayer(GameObject go, string name)
    {
        int layer = LayerMask.NameToLayer(name); // LevelWalls חוסם גם את המצלמה, LevelProps רק את השחקן
        if (layer >= 0) go.layer = layer;
    }
}
