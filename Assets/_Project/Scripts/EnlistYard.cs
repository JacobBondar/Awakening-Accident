using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// מלביש את השלב של לילה 3: רחוב, חומה עם שער, שטח כינוס, ומה שרואים מעבר לגדר.
// כל מה שכאן עומד מחוץ למשבצות ההליכה (בטבעת או אחריה), ולכן לא משנה את ההוכחה של המחולל.
public static class EnlistYard
{
    // ---------- איזו ערכה בכל משבצת ----------

    public static TileKit KitAt(OpenData d, EnlistKit kit, TileKit army, int gate, Vector2Int c)
    {
        int w = d.walk.GetLength(0), l = d.walk.GetLength(1);
        bool ring = c.x < 0 || c.y < 0 || c.x == w || c.y == l;
        if (ring) return c.y < gate ? kit.streetEdge : kit.baseEdge;
        if (c.y == gate) return kit.gate;
        if (c.y > gate) return army;
        return c.x == 0 || c.x == w - 1 ? kit.sidewalk : kit.street;
    }

    static float s;
    static Transform root;
    static System.Random rng;

    static bool Chance(double p) => rng.NextDouble() < p;
    static float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static GameObject Pick(GameObject[] set) => set[rng.Next(set.Length)];

    static GameObject Put(GameObject prefab, float x, float z, float yaw, string name = null)
    {
        if (prefab == null) return null;
        var go = LevelBuilder.Spawn(prefab, root, new Vector3(x, 0f, z), yaw);
        if (name != null) go.name = name;
        return go;
    }

    public static void Dress(OpenData d, EnlistKit kit, TileKit army, int gate, int seed, LevelInfo info)
    {
        root = info.transform;
        s = army.cellSize;
        rng = new System.Random(seed * 7919 + 3);
        int w = d.walk.GetLength(0), l = d.walk.GetLength(1);
        float left = -1.42f * s, right = (w + 0.42f) * s;      // קו הגדר, בתוך קיר הביטחון
        var bus = root.GetComponentInChildren<ArmyBus>();
        float busX = d.goal.x * s, busMin = busX - 6.3f, busMax = busX + 2.9f; // החזית ל-+X, הדלת מול היעד

        // המסתורים של הצל: רק קירות נמוכים. הוא תמיד מציץ מעליהם, אף פעם לא מהצד
        info.cover.Clear();
        void Wall(TileKit k, int x, int y)
        {
            float h = k.wallPrefab.TryGetComponent(out BoxCollider box) ? box.size.y : 1.45f;
            // מעט יותר מגובה הקיר: רואים אותו מהחזה ומעלה, לא רק כדור שחור
            info.AddOver(root.TransformPoint(new Vector3(x * s, 0f, y * s)), Vector3.back, h + 0.22f);
        }
        foreach (var run in d.walls)
            for (int x = run.x0; x <= run.x1; x++) Wall(KitAt(d, kit, army, gate, new Vector2Int(x, run.y)), x, run.y);

        // כל שורת קיר נמשכת עד הגדר, אחרת עוקפים אותה בשוליים
        var rows = EnlistLayout.Rows(d);
        foreach (int y in rows)
        {
            var k = y == gate ? kit.gate : y < gate ? kit.street : army;
            Put(k.wallPrefab, -s, y * s, 0f, "WallEnd");
            Put(k.wallPrefab, w * s, y * s, 0f, "WallEnd");
        }

        Outside(kit, w, l, gate);
        Street(d, kit, gate, rows, left, right, w);
        Base(d, kit, gate, rows, left, right, w, l, busMin, busMax);
        Gate(d, kit, gate);

        // שורת הסיום: שקי חול משני צדי האוטובוס. כאן הצל מציץ בפעם האחרונה
        for (int x = -1; x <= w; x++)
        {
            if (x * s + s / 2f > busMin && x * s - s / 2f < busMax) continue;
            Put(army.wallPrefab, x * s, l * s, 0f, "EndWall");
            if (x >= 0 && x < w) Wall(army, x, l);
        }

        Patrols(d, kit);
        if (bus == null) Debug.LogError("EnlistYard: the goal prefab has no ArmyBus");
    }

    static void Patrols(OpenData d, EnlistKit kit)
    {
        for (int i = 0; i < d.patrols.Count; i++)
        {
            var line = d.patrols[i];
            Vector3 a = root.TransformPoint(LevelBuilder.Cell(line[0].x, line[0].y, s)), b = root.TransformPoint(LevelBuilder.Cell(line[^1].x, line[^1].y, s));
            Put(kit.patrols[i % kit.patrols.Length], 0f, 0f, 0f).GetComponent<SoldierPatrol>().Init(a, b, i);
        }
    }

    // ---------- רחוב ----------

    static void Street(OpenData d, EnlistKit kit, int gate, List<int> rows, float left, float right, int w)
    {
        for (int y = -1; y < gate; y++)
        {
            Put(kit.streetFence, left, y * s, 90f, "Fence");
            Put(kit.streetFence, right, y * s, -90f, "Fence");
        }
        for (int x = -1; x <= w; x++) Put(kit.streetFence, x * s, -1.42f * s, 0f, "Fence");

        // רכבים חונים לאורך המדרכה, ובין לבין פחים ופנסים
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -0.95f * s : (w - 0.05f) * s;
            for (int y = 0; y < gate - 1; y++)
            {
                if (rows.Contains(y)) continue;
                if (!rows.Contains(y + 1) && y + 1 < gate - 1 && Chance(0.6))
                {
                    Put(Pick(kit.cars), x, (y + 0.5f) * s, side == 0 ? 0f : 180f, "ParkedCar");
                    y += 1;
                }
                else if (Chance(0.6)) Put(Pick(kit.streetProps), x, y * s, side == 0 ? 90f : -90f, "StreetProp");
            }
        }

        // קו מקווקו באמצע הכביש, לא מעל בורות ולא מתחת לקיר
        for (int y = 0; y < gate; y += 2)
        {
            bool blocked = rows.Contains(y) || d.holes.Any(h => Mathf.Abs(h.y - y) <= 1 && Mathf.Abs(h.x - (w - 1) / 2f) < 1.1f);
            if (!blocked) Flat("RoadLine", kit.roadLine, (w - 1) * s / 2f, y * s, 0.14f, s * 0.9f, 0.008f);
        }

        float step = 4f * kit.houseScale + 1.2f, off = 2f * kit.houseScale + 1.8f;
        for (float z = -step * 0.5f; z < gate * s - step * 0.4f; z += step)
        {
            House(kit, left - off, z, 90f);
            House(kit, right + off, z, -90f);
        }
        for (float x = -step * 0.5f; x < w * s + step * 0.5f; x += step) House(kit, x, -1.42f * s - off, 0f);
    }

    static void House(EnlistKit kit, float x, float z, float yaw)
    {
        var h = Put(Pick(kit.houses), x, z, yaw + 180f, "House") /* חזית הבתים של Kenney היא -Z */;
        if (h != null) h.transform.localScale *= kit.houseScale;
    }

    // ---------- הבסיס ----------

    static void Base(OpenData d, EnlistKit kit, int gate, List<int> rows, float left, float right, int w, int l, float busMin, float busMax)
    {
        for (int y = gate; y <= l; y++)
        {
            bool end = y >= l - 1; // האוטובוס יכול לבלוט מעבר לגדר
            if (!end || busMin > left + 0.3f) Put(kit.baseFence, left, y * s, 90f, "Fence");
            if (!end || busMax < right - 0.3f) Put(kit.baseFence, right, y * s, -90f, "Fence");
            if (y >= l - 1 || rows.Contains(y)) continue;
            if (Chance(0.45)) Put(Pick(kit.yardProps), -s, y * s, 90f, "YardProp");
            if (Chance(0.45)) Put(Pick(kit.yardProps), w * s, y * s, -90f, "YardProp");
        }

        int i = rng.Next(3);
        for (float z = (gate + 2.5f) * s; z < (l - 0.5f) * s; z += 6.6f, i++)
        {
            Side(kit, i, left - 5.2f, z, 90f);
            Side(kit, i + 2, right + 5.2f, z, -90f);
        }
        Put(kit.flag, left - 1.5f, (gate + 1.2f) * s, 90f);
        Put(kit.flag, right + 1.5f, (gate + 1.2f) * s, -90f);

        // קו עצים רחוק, שלא רואים את סוף העולם
        for (float z = gate * s; z < l * s + 30f; z += 7f)
        {
            Tree(kit, left - Range(15f, 24f), z + Range(-2f, 2f));
            Tree(kit, right + Range(15f, 24f), z + Range(-2f, 2f));
        }
        for (float x = -14f; x < w * s + 16f; x += 6f) Tree(kit, x + Range(-2f, 2f), l * s + Range(14f, 24f));
        for (float x = -12f; x < w * s + 12f; x += 8f) Put(Pick(kit.tents), x, l * s + 9.5f, 180f, "Tent");
    }

    static void Side(EnlistKit kit, int i, float x, float z, float yaw)
    {
        if (i % 4 == 3) Put(kit.truck, x, z, yaw, "Truck");
        else Put(Pick(kit.tents), x, z, yaw, "Tent");
    }

    static void Tree(EnlistKit kit, float x, float z)
    {
        var t = Put(Pick(kit.trees), x, z, Range(0f, 360f), "Tree");
        if (t != null) t.transform.localScale *= Range(1.3f, 2f);
    }

    // ---------- השער ----------

    static void Gate(OpenData d, EnlistKit kit, int gate)
    {
        foreach (var (x0, x1) in EnlistLayout.Gaps(d, gate))
        {
            float a = (x0 - 0.5f) * s, b = (x1 + 0.5f) * s, z = gate * s;
            Put(kit.gatePost, a - 0.2f, z, 0f);
            Put(kit.gatePost, b + 0.2f, z, 0f);
            var beam = Put(kit.gateBeam, (a + b) / 2f, z, 0f);
            if (beam != null) beam.transform.localScale = new Vector3(b - a + 0.8f, 1f, 1f);
            Put(kit.gateSign, (a + b) / 2f, z, 0f);
            // זקיף מאחורי החומה, במשבצת של הקיר ולא בפתח
            Put(kit.guard, a - 0.95f, z + 0.62f, 180f, "GateGuard");
        }
    }

    // ---------- הקרקע שמסביב. בלי Collider, ומעט נמוכה יותר ----------

    const float Far = 150f;

    static void Outside(EnlistKit kit, int w, int l, int gate)
    {
        float x0 = -1.5f * s, x1 = (w + 0.5f) * s, z0 = -1.5f * s, z1 = (l + 0.5f) * s, zGate = (gate - 0.5f) * s;
        void Area(Material m, float ax, float bx, float az, float bz) => Flat("Outside", m, (ax + bx) / 2f, (az + bz) / 2f, bx - ax, bz - az, -0.02f);
        Area(kit.streetOutside, x0 - Far, x0, z0 - Far, zGate);
        Area(kit.streetOutside, x1, x1 + Far, z0 - Far, zGate);
        Area(kit.streetOutside, x0, x1, z0 - Far, z0);
        Area(kit.baseOutside, x0 - Far, x0, zGate, z1 + Far);
        Area(kit.baseOutside, x1, x1 + Far, zGate, z1 + Far);
        Area(kit.baseOutside, x0, x1, z1, z1 + Far);
    }

    static void Flat(string name, Material m, float x, float z, float sx, float sz, float top)
    {
        var go = LevelBuilder.Slab(root, name, m, new Vector3(x, top - 0.02f, z), new Vector3(sx, 0.04f, sz));
        UnityEngine.Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
