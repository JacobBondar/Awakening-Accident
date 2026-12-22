using System.Linq;
using UnityEngine;

// בונה את האולם מתוך WeddingData. לכל דבר עם נפח יש Collider ב-prefab שלו, כמו מה שרואים
public static class WeddingHall
{
    const float Height = 4.5f;

    static Vector3 V(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);

    public static LevelInfo Build(WeddingData d, WeddingParams p, WeddingKit kit, int seed, Transform parent, out Transform shadowSpot)
    {
        var root = new GameObject("Level_Wedding").transform;
        root.SetParent(parent, false);
        var rng = new System.Random(seed);
        float w = p.width, l = p.length;

        // ---------- רצפה, רחבה, שטיח, תקרה ----------
        LevelBuilder.Slab(root, "Ground", kit.floor, new Vector3(0f, -LevelBuilder.SlabThickness / 2f, l / 2f), new Vector3(w + 1f, LevelBuilder.SlabThickness, l + 1f));
        LevelBuilder.AddFallZone(root, new Vector3(0f, -6f, l / 2f), new Vector2(w + 12f, l + 12f));
        for (int x = 0; x < Mathf.RoundToInt(d.dance.width); x++)
            for (int y = 0; y < Mathf.RoundToInt(d.dance.height); y++)
                Flat(root, "DanceTile", (x + y) % 2 == 0 ? kit.danceA : kit.danceB, new Vector3(d.dance.xMin + x + 0.5f, 0.006f, d.dance.yMin + y + 0.5f), new Vector2(0.97f, 0.97f));
        float aisle = d.chuppah.y - WeddingGenerator.ChuppahHalf - WeddingGenerator.AisleLength;
        Flat(root, "Carpet", kit.carpet, new Vector3(0f, 0.008f, (aisle + d.chuppah.y) / 2f), new Vector2(1.7f, d.chuppah.y - aisle));
        Flat(root, "Carpet", kit.carpet, new Vector3(0f, 0.008f, 1.6f), new Vector2(1.7f, 3.2f));

        var ceiling = LevelBuilder.Slab(root, "Ceiling", kit.ceiling, new Vector3(0f, Height + 0.1f, l / 2f), new Vector3(w + 1f, 0.2f, l + 1f));
        ceiling.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // אחרת הכול בצל
        LevelBuilder.SetLayer(ceiling, "LevelWalls");

        // ---------- קירות ----------
        for (float x = -w / 2f + 1f; x < w / 2f; x += 2f)
        {
            bool entrance = Mathf.Abs(x) < 1.5f;
            if (!entrance) LevelBuilder.Spawn(kit.wall, root, new Vector3(x, 0f, 0f), 0f);
            LevelBuilder.Spawn(kit.wall, root, new Vector3(x, 0f, l), 180f);
        }
        LevelBuilder.Spawn(kit.door, root, Vector3.zero, 0f);
        for (float z = 1f; z < l; z += 2f)
        {
            LevelBuilder.Spawn(kit.wall, root, new Vector3(-w / 2f, 0f, z), 90f);
            LevelBuilder.Spawn(kit.wall, root, new Vector3(w / 2f, 0f, z), -90f);
        }

        // ---------- ריהוט ----------
        foreach (var c in d.columns) LevelBuilder.Spawn(kit.column, root, V(c), 0f);
        foreach (var c in d.plants) LevelBuilder.Spawn(kit.plant, root, V(c), rng.Next(360));
        foreach (var c in d.speakers) LevelBuilder.Spawn(kit.speaker, root, V(c), Yaw(d.dance.center - c));
        foreach (float k in new[] { 0.2f, 0.5f, 0.8f }) LevelBuilder.Spawn(kit.chandelier, root, new Vector3(0f, Height, l * k), 0f);

        var bar = LevelBuilder.Spawn(kit.bar, root, V(d.bar), d.barSide < 0 ? 90f : -90f).transform;
        for (int i = -1; i <= 1; i++) LevelBuilder.Spawn(kit.stool, root, V(WeddingGenerator.Stool(d, i)), 0f);
        shadowSpot = bar.Find("ShadowSpot");
        var barman = bar.Find("Barman");
        Person(kit.barman, barman, 1.75f, kit.idle, rng, false);

        int guest = rng.Next(100);
        GameObject Guest() => kit.guests[guest++ % kit.guests.Length];
        foreach (var c in d.tables)
        {
            var table = LevelBuilder.Spawn(kit.table, root, V(c), rng.Next(360)).transform;
            foreach (var seat in table.Cast<Transform>().Where(t => t.name == "Seat").ToList())
                if (rng.NextDouble() < 0.45) Person(Guest(), Point(seat, Vector3.down * kit.seatDrop, 0f), 1.72f, kit.sit, rng, false);
        }

        // ---------- אורחים ----------
        foreach (var c in d.dancers) Person(Guest(), Point(root, V(c), Yaw(d.dance.center - c) + rng.Next(-50, 51)), 1.6f + (float)rng.NextDouble() * 0.08f, kit.dance, rng, true);
        foreach (var c in d.clappers) Person(Guest(), Point(root, V(c), Yaw(new Vector2(0f, c.y + 0.6f) - c), "Clapper"), 1.6f + (float)rng.NextDouble() * 0.08f, kit.clap, rng, true);

        foreach (var (a, b) in d.patrols)
        {
            var h = LevelBuilder.Spawn(kit.waiter, root, V(a), 0f).GetComponent<Hazard>();
            h.a = root.TransformPoint(V(a));
            h.b = root.TransformPoint(V(b));
        }

        // ---------- פריטים ויעד ----------
        var items = new[] { kit.ring, kit.cake, kit.suit };
        for (int i = 0; i < items.Length; i++) LevelBuilder.Spawn(items[i], root, V(d.items[i]), 180f);
        LevelBuilder.Spawn(kit.chuppah, root, V(d.chuppah), 0f);

        // ---------- LevelInfo ----------
        var info = root.gameObject.AddComponent<LevelInfo>();
        info.spawnPoint = Point(root, V(d.World(d.start)), 0f);
        info.crowded = true;
        info.grids.Add(new WalkGrid { walk = d.walk, origin = root.TransformPoint(V(d.origin)), cell = d.cell });
        foreach (var c in d.route) info.route.Add(root.TransformPoint(V(d.World(c))));
        foreach (var c in d.columns) info.AddTrunk(root.TransformPoint(V(c)), WeddingGenerator.ColumnRadius);
        foreach (var c in d.speakers) info.AddBox(new Bounds(root.TransformPoint(V(c, 0.95f)), new Vector3(0.64f, 1.9f, 0.64f)));
        Physics.SyncTransforms();
        return info;
    }

    static float Yaw(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

    static Transform Point(Transform parent, Vector3 pos, float yaw, string name = "Point")
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    static void Flat(Transform root, string name, Material m, Vector3 pos, Vector2 size)
    {
        var go = LevelBuilder.Slab(root, name, m, pos, new Vector3(size.x, 0.012f, size.y));
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.Destroy(go.GetComponent<Collider>());
    }

    // אורח: אנימציה מזמן אקראי, כדי שלא יזוזו יחד. solid = אי אפשר לעבור דרכו
    static void Person(GameObject prefab, Transform at, float height, RuntimeAnimatorController ctrl, System.Random rng, bool solid)
    {
        CharacterFactory.Spawn(prefab, at, height, ctrl, out var anim);
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anim.speed = 0.9f + (float)rng.NextDouble() * 0.2f;
        anim.Play(0, 0, (float)rng.NextDouble());
        if (!solid) return;
        var c = at.gameObject.AddComponent<CapsuleCollider>();
        c.radius = WeddingGenerator.GuestRadius;
        c.height = 1.6f;
        c.center = Vector3.up * 0.8f;
        LevelBuilder.SetLayer(at.gameObject, "LevelProps");
    }
}
