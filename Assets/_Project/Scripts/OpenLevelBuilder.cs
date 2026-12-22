using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// הופך OpenData לשלב. למכשולים יש Colliders משלהם ב-prefab (מה שרואים), ובטבעת שמסביב עומד borderPrefabs.
public static class OpenLevelBuilder
{
    // kitAt: ערכה אחרת לחלק מהמשבצות (רחוב ואז בסיס). הקרקע, היעד והבורות תמיד מ-kit
    public static LevelInfo Build(OpenData d, TileKit kit, int seed, Transform parent, Func<Vector2Int, TileKit> kitAt = null)
    {
        var root = new GameObject("Level_Open").transform;
        root.SetParent(parent, false);
        float s = kit.cellSize;
        int w = d.walk.GetLength(0), l = d.walk.GetLength(1);
        var rng = new System.Random(seed);
        TileKit At(Vector2Int c) => kitAt != null ? kitAt(c) : kit;

        Ground(d, kit, root, s, w, l, At);
        LevelBuilder.AddFallZone(root, new Vector3((w - 1) * s / 2f, -6f, (l - 1) * s / 2f), new Vector2((w + 6) * s, (l + 6) * s));
        LevelBuilder.AddSafetyWalls(w, l, root, s);

        for (int x = -1; x <= w; x++)
            for (int y = -1; y <= l; y++)
            {
                var c = new Vector2Int(x, y);
                bool ring = x < 0 || y < 0 || x == w || y == l;
                var k = At(c);
                if (!ring && (d.walk[x, y] || d.holes.Contains(c)))
                {
                    if (d.walk[x, y]) Decor(k, root, LevelBuilder.Cell(x, y, s), s, rng);
                    continue;
                }
                Vector3 pos = LevelBuilder.Cell(x, y, s);
                if (!ring && d.IsWall(c))
                {
                    if (k.wallPrefab != null) LevelBuilder.Spawn(k.wallPrefab, root, pos, 0f);
                    continue;
                }
                var set = ring && k.borderPrefabs != null && k.borderPrefabs.Length > 0 ? k.borderPrefabs : k.blockers;
                if (set == null || set.Length == 0) continue;
                var prefab = set[rng.Next(set.Length)];
                // הטבעת פונה פנימה (גדר, בית); מכשול פונה לכל כיוון וזז מעט, כדי שהרשת לא תורגש
                float yaw = ring ? (x < 0 ? 90f : x == w ? -90f : y < 0 ? 0f : 180f) : rng.Next(4) * 90f;
                if (!ring) pos += new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * s * 0.2f;
                LevelBuilder.Spawn(prefab, root, pos, yaw).name = ring ? "Border" : "Obstacle";
            }

        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root, false);
        spawn.localPosition = LevelBuilder.Cell(d.start.x, d.start.y, s);
        if (kit.goalPrefab != null) LevelBuilder.Spawn(kit.goalPrefab, root, LevelBuilder.Cell(d.goal.x, d.goal.y, s), 180f);

        foreach (var line in d.patrols)
        {
            if (kit.hazardPrefab == null) break;
            Vector3 a = LevelBuilder.Cell(line[0].x, line[0].y, s), b = LevelBuilder.Cell(line[^1].x, line[^1].y, s);
            var h = LevelBuilder.Spawn(kit.hazardPrefab, root, a, 0f).GetComponent<Hazard>();
            h.a = root.TransformPoint(a);
            h.b = root.TransformPoint(b);
        }

        var info = root.gameObject.AddComponent<LevelInfo>();
        info.spawnPoint = spawn;
        info.grids.Add(new WalkGrid { walk = d.walk, origin = root.position, cell = s });
        foreach (var c in d.route) info.route.Add(root.TransformPoint(LevelBuilder.Cell(c.x, c.y, s)));
        AddCover(root, info, s * 4f);
        return info;
    }

    // לוח לכל שורה, מדלג על בורות ומתחלף עם הערכה
    static void Ground(OpenData d, TileKit kit, Transform root, float s, int w, int l, Func<Vector2Int, TileKit> at)
    {
        for (int y = -1; y <= l; y++)
            for (int x = -1; x <= w; x++)
            {
                if (d.holes.Contains(new Vector2Int(x, y))) { LevelBuilder.BuildPit(kit, root, LevelBuilder.Cell(x, y, s), s); continue; }
                int from = x;
                var mat = at(new Vector2Int(x, y)).groundMaterial;
                while (x < w && !d.holes.Contains(new Vector2Int(x + 1, y)) && at(new Vector2Int(x + 1, y)).groundMaterial == mat) x++;
                LevelBuilder.Slab(root, "Ground", mat, new Vector3((from + x) * s / 2f, -LevelBuilder.SlabThickness / 2f, y * s), new Vector3((x - from + 1) * s, LevelBuilder.SlabThickness, s));
            }
    }

    static void Decor(TileKit k, Transform root, Vector3 pos, float s, System.Random rng)
    {
        if (k.decor == null || k.decor.Length == 0) return;
        float n = k.decorPerCell + (float)rng.NextDouble() - 0.5f;
        for (int i = 0; i < Mathf.RoundToInt(n); i++)
        {
            Vector3 p = pos + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * s * 0.95f;
            LevelBuilder.Spawn(k.decor[rng.Next(k.decor.Length)], root, p, (float)rng.NextDouble() * 360f).name = "Decor";
        }
    }

    // מסתורים לצל, מתוך ה-Colliders עצמם: קפסולה = גזע, תיבה גבוהה = פינות, תיבה נמוכה = מציץ מעליה
    public static void AddCover(Transform root, LevelInfo info, float maxFromRoute)
    {
        Physics.SyncTransforms();
        float ground = root.position.y;
        bool Near(Vector3 p) => info.route.Count < 2 || Vector3.Distance(info.PointAt(info.ArcAt(p)), new Vector3(p.x, info.route[0].y, p.z)) < maxFromRoute;
        foreach (var crown in root.GetComponentsInChildren<TreeCrown>()) info.crowns.Add(crown.World);
        foreach (var col in root.GetComponentsInChildren<Collider>())
        {
            if (col.isTrigger || col is MeshCollider || col.name == "Ground" || col.name.StartsWith("Pit") || col.name == "SafetyWall" || col.GetComponentInParent<Hazard>()) continue;
            var b = col.bounds;
            if (!Near(b.center)) continue;
            if (col is CapsuleCollider && b.size.y > 1.7f) info.AddTrunk(new Vector3(b.center.x, ground, b.center.z), b.extents.x);
            else if (col is BoxCollider && b.size.y > 1.75f && b.size.y < 12f) info.AddBox(b);
            else if (col is BoxCollider && b.size.y > 1f && b.size.y <= 1.75f)
            {
                // השחקן מגיע מ-y נמוך: הצל מעבר לקיר
                if (b.size.x >= b.size.z) info.AddOver(new Vector3(b.center.x, ground, b.center.z), Vector3.back, b.size.y);
            }
        }
    }
}
