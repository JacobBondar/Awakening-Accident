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

        // קרקע: לוח אחד מתחת לכל הרשת והטבעת שמסביבה
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.SetParent(root, false);
        ground.transform.localScale = new Vector3((lvl.width + 2) * s, 0.2f, (lvl.height + 2) * s);
        ground.transform.localPosition = new Vector3((lvl.width - 1) * s / 2f, -0.1f, (lvl.height - 1) * s / 2f);
        ground.GetComponent<Renderer>().sharedMaterial = kit.groundMaterial;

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

        // משבצות חסומות וטבעת גבול
        for (int x = -1; x <= lvl.width; x++)
        for (int y = -1; y <= lvl.height; y++)
        {
            bool outside = x < 0 || y < 0 || x >= lvl.width || y >= lvl.height;
            if (!outside && lvl.grid[x, y] == Tile.Floor) continue;
            Vector3 pos = Cell(x, y, s);
            AddWall(root, pos, s);
            var prefab = kit.blockers[rng.Next(kit.blockers.Length)];
            var blocker = Spawn(prefab, root, pos, rng.Next(4) * 90f);
            FillCell(blocker, prefab, root, pos, s, seed, x, y);
        }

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

        // המסלול בעולם, בשביל הצל (Bfs לא משתמש ב-rng, כך שהשלב נשאר זהה)
        var route = LevelGenerator.Bfs(lvl, null);
        if (route != null)
            foreach (var c in route) info.route.Add(root.TransformPoint(Cell(c.x, c.y, s)));
        return info;
    }

    static Vector3 Cell(int x, int y, float s) => new Vector3(x * s, 0f, y * s);

    static GameObject Spawn(GameObject prefab, Transform root, Vector3 localPos, float yRot)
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
            Vector3 jitter = new Vector3((float)(rng.NextDouble() - 0.5), 0f, (float)(rng.NextDouble() - 0.5)) * step * 0.3f;
            Vector3 p = cellPos + new Vector3(-s / 2f + step * (i + 0.5f), 0f, -s / 2f + step * (j + 0.5f)) + jitter;
            float yaw = (float)rng.NextDouble() * 360f;
            var go = usedFirst ? Spawn(prefab, root, p, yaw) : first;
            if (!usedFirst) { go.transform.localPosition = p; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); usedFirst = true; }
            go.transform.localScale *= 0.9f + (float)rng.NextDouble() * 0.3f;
        }
    }

    // קיר בלתי נראה בגודל משבצת: הרשת קובעת, לא הצורה של המודל
    static void AddWall(Transform root, Vector3 localPos, float s)
    {
        var wall = new GameObject("Wall");
        wall.transform.SetParent(root, false);
        wall.transform.localPosition = localPos + Vector3.up * 1.5f;
        wall.AddComponent<BoxCollider>().size = new Vector3(s, 3f, s);
        int layer = LayerMask.NameToLayer("LevelWalls"); // המצלמה בודקת התנגשויות מול השכבה הזו
        if (layer >= 0) wall.layer = layer;
    }
}
