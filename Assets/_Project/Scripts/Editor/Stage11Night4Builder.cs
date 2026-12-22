using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static Stage11Props;

// שלב 11, לילה 4 (2002, החתונה): אולם, אורחים, בר, חופה וכלה, טבעת, עוגה, חליפה, מלצרים, ערכה, Mode ופרופיל.
// אפשר להריץ שוב. נוגע רק בנכסים של לילה 4. צריך קודם: Build Shared Systems, Build Assets And People, Import Phase B-C Clips.
public static class Stage11Night4Builder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Wedding", Meshes = Out + "/Meshes";
    const string Furniture = Root + "/Art/Kenney/Furniture", People = Root + "/Prefabs/People";

    static readonly Color Warm = new Color(1f, 0.76f, 0.46f);
    static Material cream, trim, wood, darkWood, white, gold, black, silver, red, pink, green, wine, bulb, glassMat, cloth, navy;

    static GameObject Npc(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{People}/Npc_{n}.prefab");
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("AwakeningAccident/Stage 11/Build Night 4")]
    public static void Build()
    {
        Phase6Builder.Folder(Out);
        cream = Flat("Wed_Wall", new Color(0.78f, 0.68f, 0.54f)); trim = Flat("Wed_Trim", new Color(0.86f, 0.78f, 0.62f)); wood = Flat("Wed_Wood", new Color(0.34f, 0.19f, 0.1f), 0.35f);
        darkWood = Flat("Wed_DarkWood", new Color(0.16f, 0.085f, 0.05f), 0.45f); white = Flat("Wed_White", new Color(0.93f, 0.91f, 0.87f)); cloth = Flat("Wed_Cloth", new Color(0.88f, 0.84f, 0.76f));
        gold = Flat("Wed_Gold", new Color(0.95f, 0.66f, 0.2f), 0.75f); gold.SetFloat("_Metallic", 0.55f); silver = Flat("Wed_Silver", new Color(0.72f, 0.72f, 0.74f), 0.7f);
        black = Flat("Wed_Black", new Color(0.05f, 0.05f, 0.055f), 0.3f); red = Flat("Wed_Red", new Color(0.55f, 0.05f, 0.07f), 0.3f); pink = Flat("Wed_Pink", new Color(0.88f, 0.52f, 0.55f)); green = Flat("Wed_Green", new Color(0.16f, 0.3f, 0.13f));
        navy = Flat("Wed_Navy", new Color(0.09f, 0.12f, 0.22f), 0.15f);
        wine = Glow("Wed_Wine", new Color(0.6f, 0.03f, 0.05f), 0.6f); bulb = Glow("Wed_Bulb", new Color(1f, 0.62f, 0.26f), 2.4f); glassMat = Clear("Wed_Glass", new Color(0.85f, 0.9f, 0.95f, 0.28f), 0f, 0.9f);

        var kit = Asset<WeddingKit>(Root + "/TileKits/Kit_Wedding2002.asset");
        kit.floor = Flat("Wed_Floor", new Color(0.36f, 0.22f, 0.13f), 0.45f);
        kit.danceA = Flat("Wed_DanceA", new Color(0.72f, 0.62f, 0.46f), 0.7f); kit.danceB = Flat("Wed_DanceB", new Color(0.25f, 0.13f, 0.09f), 0.7f);
        kit.carpet = Flat("Wed_Carpet", new Color(0.3f, 0.035f, 0.045f), 0.05f); kit.ceiling = Flat("Wed_Ceiling", new Color(0.62f, 0.52f, 0.4f));
        kit.wall = Wall(); kit.door = Door(); kit.column = Column(); kit.speaker = Speaker(); kit.plant = Plant(); kit.chandelier = Chandelier();
        kit.table = Table(); kit.bar = BarPrefab(); kit.stool = Stool(); kit.chuppah = Chuppah();
        kit.ring = RingItem(); kit.cake = CakeItem(); kit.suit = SuitItem();
        kit.guests = new[] { Npc("Guest1"), Npc("Guest2"), Npc("Guest3"), Npc("Guest4"),
            Guest("Guest1", "Suit", new Color(0.3f, 0.31f, 0.33f)), Guest("Guest4", "LimeGreen", new Color(0.62f, 0.42f, 0.16f)), Guest("Guest3", "Suit", new Color(0.24f, 0.1f, 0.12f)), Guest("Guest2", "LimeGreen", new Color(0.3f, 0.2f, 0.42f)) };
        kit.barman = Npc("Waiter"); kit.waiter = Waiter();
        kit.idle = Loop("GuestIdle", "Idle"); kit.clap = Loop("GuestClap", "Clapping"); kit.dance = Loop("GuestDance", "Dancing"); kit.sit = Loop("GuestSit", "SittingIdle");
        EditorUtility.SetDirty(kit);

        // ---------- Mode ----------
        var modeGo = new GameObject("Mode_Wedding");
        AudioSource Source() { var s = modeGo.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }
        var so = new SerializedObject(modeGo.AddComponent<WeddingMode>());
        void Ref(string n, Object v) => so.FindProperty(n).objectReferenceValue = v;
        var sfx = Source();
        Ref("itemSource", sfx); Ref("source", sfx); Ref("murmurSource", Source());
        Ref("kit", kit); Ref("suitPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Hero/Hero_Suit.prefab"));
        Ref("drink", Loop("ShadowDrink", "Drinking", true)); Ref("glassPrefab", Whisky());
        so.ApplyModifiedPropertiesWithoutUndo();
        var mode = PrefabUtility.SaveAsPrefabAsset(modeGo, Root + "/Prefabs/Mode_Wedding.prefab");
        Object.DestroyImmediate(modeGo);

        // ---------- פרופיל ----------
        var n = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night4_00s.asset");
        n.modePrefab = mode.GetComponent<NightMode>(); n.tileKit = null; n.levelPrefab = null;
        n.objective = "Find the ring, the cake and the suit";
        n.moveSpeed = 4.2f; n.sprintSpeed = 6f; n.jumpHeight = 0.9f;
        n.cameraDistance = 3.2f; n.shoulderOffset = 0.4f; n.fieldOfView = 60f;
        n.fogDensity = 0.008f; n.lightIntensity = 0.75f; n.lightColor = new Color(1f, 0.82f, 0.62f); n.ambient = new Color(0.36f, 0.28f, 0.21f, 1f);
        n.shadowDistance = 11f; n.shadowClarity = 0.45f;
        EditorUtility.SetDirty(n);
        var vol = n.volumeProfile;              // אור נרות: חמים, בלי שוליים צבעוניים על הנורות
        if (vol.TryGet(out ChromaticAberration ca)) ca.intensity.Override(0.04f);
        if (vol.TryGet(out ColorAdjustments adj)) { adj.colorFilter.Override(new Color(1f, 0.95f, 0.86f)); adj.contrast.Override(6f); adj.postExposure.Override(0.1f); EditorUtility.SetDirty(adj); }
        if (vol.TryGet(out Bloom bloom)) bloom.intensity.Override(0.6f);
        EditorUtility.SetDirty(vol);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 night 4 built");
    }

    static GameObject New(string name, out Transform t) { var go = new GameObject("Wed_" + name); t = go.transform; return go; }
    static GameObject Done(GameObject go) => Save(go, Out);

    // אותו אורח בבגד בצבע אחר
    static GameObject Guest(string npc, string part, Color c)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Npc(npc));
        go.name = $"Wed_{npc}B";
        var m = Flat($"Wed_{npc}B", c);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(x => x != null && x.name.EndsWith("_" + part) ? m : x).ToArray();
        return Done(go);
    }

    // ---------- האולם ----------

    // הקיר עצמו מאחורי z = 0, והקישוטים בולטים קדימה, כל אחד בעומק אחר
    static GameObject Wall()
    {
        var go = New("Wall", out var t);
        Box(t, V(0f, 2.25f, -0.15f), V(2f, 4.5f, 0.3f), cream);
        Box(t, V(0f, 0.55f, 0.015f), V(2f, 1.1f, 0.03f), wood);
        Box(t, V(0f, 0.55f, 0.03f), V(1.6f, 0.75f, 0.03f), darkWood);
        Box(t, V(0f, 1.13f, 0.035f), V(2f, 0.07f, 0.07f), trim);
        Box(t, V(0f, 4.35f, 0.045f), V(2f, 0.18f, 0.09f), trim);
        for (int s = -1; s <= 1; s += 2) Box(t, V(s * 0.96f, 2.72f, 0.02f), V(0.08f, 3.1f, 0.04f), trim);
        Box(t, V(0f, 2.3f, 0.05f), V(0.1f, 0.2f, 0.1f), gold);
        Ball(t, V(0f, 2.48f, 0.1f), Vector3.one * 0.16f, bulb);
        NoShadow(t);
        Solid(t, V(0f, 2.25f, -0.13f), V(2f, 4.5f, 0.34f), "LevelWalls");
        return Done(go);
    }

    static GameObject Door()
    {
        var go = New("Door", out var t);
        Box(t, V(0f, 3.65f, -0.15f), V(4f, 1.7f, 0.3f), cream);
        for (int s = -1; s <= 1; s += 2)
        {
            Box(t, V(s * 1.65f, 1.4f, -0.15f), V(0.7f, 2.8f, 0.3f), cream);
            Box(t, V(s * 1.27f, 1.42f, 0.02f), V(0.12f, 2.84f, 0.12f), trim);
            Box(t, V(s * 0.61f, 1.38f, -0.1f), V(1.18f, 2.76f, 0.1f), wood);
            Box(t, V(s * 0.61f, 1.9f, -0.04f), V(0.8f, 1.3f, 0.04f), darkWood);
            Box(t, V(s * 0.61f, 0.6f, -0.04f), V(0.8f, 0.8f, 0.04f), darkWood);
            Bar(t, V(s * 0.12f, 0.95f, 0.02f), V(s * 0.12f, 1.35f, 0.02f), 0.04f, gold);
        }
        Box(t, V(0f, 2.86f, 0.02f), V(2.66f, 0.12f, 0.12f), trim);
        Solid(t, V(0f, 2.25f, -0.15f), V(4f, 4.5f, 0.3f), "LevelWalls");
        return Done(go);
    }

    static GameObject Column()
    {
        var go = New("Column", out var t);
        Cyl(t, Vector3.zero, 0.8f, 0.18f, trim); Cyl(t, V(0f, 0.18f, 0f), 0.6f, 4.05f, white); Cyl(t, V(0f, 4.23f, 0f), 0.85f, 0.27f, trim);
        Cyl(t, V(0f, 2.9f, 0f), 0.64f, 0.06f, gold); Cyl(t, V(0f, 0.18f, 0f), 0.68f, 0.08f, gold);
        SolidCapsule(t, V(0f, -0.4f, 0f), WeddingGenerator.ColumnRadius, 5.2f);
        return Done(go);
    }

    static GameObject Speaker()
    {
        var go = New("Speaker", out var t);
        Box(t, V(0f, 0.95f, 0f), V(0.62f, 1.9f, 0.62f), black);
        foreach (var (y, d) in new[] { (0.55f, 0.48f), (1.15f, 0.42f), (1.62f, 0.2f) }) Bar(t, V(0f, y, 0.29f), V(0f, y, 0.33f), d, silver);
        foreach (var (y, d) in new[] { (0.55f, 0.38f), (1.15f, 0.32f), (1.62f, 0.13f) }) Bar(t, V(0f, y, 0.31f), V(0f, y, 0.345f), d, black);
        Box(t, V(0f, 1.82f, 0.315f), V(0.4f, 0.03f, 0.02f), Glow("Wed_Led", new Color(1f, 0.35f, 0.15f), 4f));
        Solid(t, V(0f, 0.95f, 0f), V(0.64f, 1.9f, 0.64f));
        return Done(go);
    }

    static GameObject Plant()
    {
        var go = New("Plant", out var t);
        Phase6Builder.Fit(Phase6Builder.Load(Furniture, "pottedPlant"), t, V(0.75f, 1.7f, 0.75f));
        SolidCapsule(t, Vector3.zero, 0.32f, 1.7f);
        return Done(go);
    }

    static GameObject Chandelier()
    {
        var go = New("Chandelier", out var t);
        Bar(t, Vector3.zero, V(0f, -0.9f, 0f), 0.04f, gold);
        Shape(t, "Ring", Torus(Meshes, "ChandelierBig", 0.75f, 0.03f), gold, V(0f, -0.9f, 0f));
        Shape(t, "Ring", Torus(Meshes, "ChandelierSmall", 0.4f, 0.025f), gold, V(0f, -0.6f, 0f));
        for (int i = 0; i < 8; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            Bar(t, V(0f, -0.45f, 0f), d * 0.75f + Vector3.down * 0.9f, 0.015f, gold);
            Ball(t, d * 0.75f + Vector3.down * 0.8f, V(0.11f, 0.17f, 0.11f), bulb);
            if (i % 2 == 0) Ball(t, d * 0.4f + Vector3.down * 0.52f, V(0.09f, 0.14f, 0.09f), bulb);
        }
        NoShadow(t);
        Point(t, V(0f, -1.3f, 0f), Warm, 15f, 14f);
        return Done(go);
    }

    static GameObject Table()
    {
        var go = New("Table", out var t);
        Shape(t, "Cloth", Lathe(Meshes, "TableCloth", 24, new[] { (0.84f, 0.12f), (0.8f, 0.4f), (0.79f, 0.74f), (0.76f, 0.76f), (0f, 0.76f) }), cloth);
        Cyl(t, V(0f, 0.761f, 0f), 0.5f, 0.012f, red);
        Cyl(t, V(0f, 0.77f, 0f), 0.13f, 0.16f, glassMat);
        for (int i = 0; i < 6; i++) Ball(t, Quaternion.Euler(0f, i * 60f, 0f) * V(0f, 0f, 0.09f) + Vector3.up * (0.98f + (i % 2) * 0.05f), Vector3.one * 0.12f, i % 2 == 0 ? pink : white);
        Ball(t, V(0f, 1.07f, 0f), Vector3.one * 0.13f, white);
        Ball(t, V(0f, 0.93f, 0f), V(0.2f, 0.1f, 0.2f), green);
        var chair = Phase6Builder.Load(Furniture, "chairCushion");
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f;
            Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            Cyl(t, d * 0.56f + Vector3.up * 0.761f, 0.26f, 0.012f, white);
            Cyl(t, d * 0.42f + Quaternion.Euler(0f, a, 0f) * V(0.16f, 0.761f, 0f), 0.06f, 0.14f, glassMat);
            Vector3 at = d * 1.05f;
            var seat = Node(t, "Seat", at, a + 180f);                       // +Z אל השולחן
            var body = Node(t, "Chair", at, a + 180f);
            var fit = Phase6Builder.Fit(chair, body, V(0.46f, 0.95f, 0.46f));
            fit.localRotation = Quaternion.Euler(0f, 180f, 0f);             // ב-FBX המשענת ב-+Z
            Solid(body, V(0f, 0.24f, 0f), V(0.46f, 0.48f, 0.46f));
            Solid(Node(body, "Back", Vector3.zero), V(0f, 0.475f, -0.19f), V(0.46f, 0.95f, 0.08f));
        }
        SolidRound(t, 0.8f, 0.76f);
        return Done(go);
    }

    // הראשית על הקיר, +Z אל האולם. העומק והאורך כמו ב-WeddingGenerator
    static GameObject BarPrefab()
    {
        var go = New("Bar", out var t);
        float l = WeddingGenerator.BarLength, d = WeddingGenerator.BarDepth;
        var backGlow = Glow("Wed_BarGlow", new Color(1f, 0.55f, 0.2f), 1.6f);
        var counter = Node(t, "Counter", V(0f, 0f, d - 0.35f));
        Box(counter, V(0f, 0.52f, 0f), V(l - 0.1f, 1.04f, 0.6f), wood);
        Box(counter, V(0f, 1.08f, 0f), V(l, 0.08f, 0.7f), darkWood);
        for (int i = 0; i < 6; i++) Box(counter, V(-2.2f + i * 0.88f, 0.55f, 0.305f), V(0.7f, 0.75f, 0.03f), darkWood);
        Box(counter, V(0f, 0.06f, 0.33f), V(l, 0.05f, 0.03f), backGlow);
        Solid(counter, V(0f, 0.56f, 0f), V(l, 1.12f, 0.7f));
        for (int s = -1; s <= 1; s += 2)
        {
            var end = Node(t, "End", V(s * (l / 2f - 0.15f), 0f, (d - 0.7f) / 2f));
            Box(end, V(0f, 0.52f, 0f), V(0.24f, 1.04f, d - 0.7f), wood);
            Box(end, V(0f, 1.078f, 0f), V(0.3f, 0.08f, d - 0.7f), darkWood);
            Solid(end, V(0f, 0.56f, 0f), V(0.3f, 1.12f, d - 0.7f));
        }
        // מדפים מוארים עם בקבוקים
        Box(t, V(0f, 1.7f, 0.08f), V(l - 0.6f, 2.4f, 0.12f), darkWood);
        var bottles = new[] { Flat("Wed_BottleGreen", new Color(0.08f, 0.25f, 0.12f), 0.8f), Flat("Wed_BottleAmber", new Color(0.5f, 0.22f, 0.04f), 0.8f), Flat("Wed_BottleClear", new Color(0.65f, 0.72f, 0.75f), 0.8f), red };
        for (int k = 0; k < 3; k++)
        {
            float y = 1.05f + k * 0.62f;
            Box(t, V(0f, y, 0.27f), V(l - 0.8f, 0.04f, 0.28f), wood);
            Box(t, V(0f, y + 0.3f, 0.146f), V(l - 0.8f, 0.5f, 0.012f), backGlow);
            for (int i = 0; i < 13; i++)
            {
                float x = -2.1f + i * 0.35f, h = 0.24f + 0.05f * ((i * 7 + k * 3) % 3);
                var m = bottles[(i * 5 + k) % 4];
                Cyl(t, V(x, y + 0.02f, 0.27f), 0.09f, h, m); Cyl(t, V(x, y + 0.02f + h, 0.27f), 0.035f, 0.1f, m);
            }
        }
        for (int i = 0; i < 5; i++) Cyl(counter, V(-1.9f + i * 0.95f, 1.12f, 0.12f), 0.07f, 0.13f, i % 2 == 0 ? glassMat : wine);
        Box(t, V(0f, 3.42f, 0.1f), V(2.1f, 0.78f, 0.12f), black); Box(t, V(0f, 3.42f, 0.165f), V(1.98f, 0.66f, 0.02f), darkWood);
        Text(t, "BAR", V(0f, 3.42f, 0.185f), 180f, 0.62f, new Color(1f, 0.72f, 0.32f));
        Point(t, V(0f, 2.6f, 1.5f), new Color(1f, 0.6f, 0.3f), 6f, 6f);
        Node(t, "Barman", V(1.5f, 0f, 1.1f));
        Node(t, "ShadowSpot", V(-0.9f, 0f, 1.15f));
        return Done(go);
    }

    static GameObject Stool()
    {
        var go = New("Stool", out var t);
        Phase6Builder.Fit(Phase6Builder.Load(Furniture, "stoolBar"), t, V(0.4f, 0.75f, 0.4f));
        Solid(t, V(0f, 0.375f, 0f), V(0.36f, 0.75f, 0.36f));
        return Done(go);
    }

    // ---------- החופה והכלה ----------

    static GameObject Chuppah()
    {
        var go = New("Chuppah", out var t);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        var col = go.AddComponent<SphereCollider>(); col.isTrigger = true; col.center = V(0f, 1f, -0.5f); col.radius = 1.25f;
        go.AddComponent<GoalTrigger>();

        float h = WeddingGenerator.ChuppahHalf;
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var post = Node(t, "Post", V(x * h, 0f, z * h));
                Cyl(post, Vector3.zero, 0.1f, 2.75f, white); Cyl(post, Vector3.zero, 0.3f, 0.1f, gold);
                for (int i = 0; i < 9; i++) // פרחים מתפתלים על העמוד
                    Ball(post, Quaternion.Euler(0f, i * 95f, 0f) * V(0f, 0f, 0.07f) + Vector3.up * (0.45f + i * 0.25f), Vector3.one * (0.13f + 0.03f * (i % 3)), i % 3 == 0 ? pink : i % 3 == 1 ? white : green);
                for (int i = 0; i < 5; i++) Ball(post, Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, 0.14f) + Vector3.up * 2.7f, Vector3.one * 0.2f, i % 2 == 0 ? pink : white);
                SolidCapsule(post, Vector3.zero, 0.08f, 2.75f);
            }
        var roof = Shape(t, "Canopy", Cloth(Meshes, "ChuppahCloth", h * 2f + 0.15f, h * 2f + 0.15f, 0.35f), white, V(0f, 2.78f, 0f));
        for (int s = 0; s < 4; s++)
        {
            var side = Node(t, "Side", Vector3.up * 2.72f, s * 90f);
            Bar(side, V(-h, 0.03f, h), V(h, 0.03f, h), 0.05f, white);
            Box(side, V(0f, -0.14f, h + 0.03f), V(h * 2f, 0.3f, 0.02f), white);
            Box(side, V(0f, -0.31f, h + 0.035f), V(h * 2f, 0.05f, 0.03f), gold);
            for (int i = 0; i < 9; i++) Ball(side, V(-h + 0.3f + i * 0.3f, 0.06f, h + 0.05f), Vector3.one * (0.15f + 0.03f * (i % 2)), i % 3 == 0 ? pink : i % 3 == 1 ? white : green);
        }
        NoShadow(roof);
        Point(t, V(0f, 2.1f, -0.6f), new Color(1f, 0.86f, 0.68f), 7f, 7f);

        var bride = Node(t, "Bride", V(0f, 0f, 0.6f), 180f);
        SolidCapsule(bride, Vector3.down * 0.3f, 0.5f, 2f);
        Person(bride, Bride(), Vector3.zero, 0f, 1.7f, Loop("GuestIdle", "Idle"));
        return Done(go);
    }

    // Npc_Bride עם חצאית עד הרצפה, הינומה, כתר וזר. המידות ביחס לגובה המודל
    static GameObject Bride()
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Npc("Bride"));
        go.name = "Wed_Bride";
        var b = Phase6Builder.Bounds(go);
        float h = b.size.y;
        Transform head = Bone(go, "Head"), hips = Bone(go, "Hips"), hand = Bone(go, "Hand.R");
        Vector3 feet = new Vector3(head.position.x, b.min.y, head.position.z);
        void On(Transform s, Transform bone, Vector3 at) { s.position = at; s.localScale = Vector3.one * h; s.SetParent(bone, true); }

        On(Shape(null, "Gown", Lathe(Meshes, "Gown", 28, new[] { (0.3f, 0.005f), (0.245f, 0.12f), (0.19f, 0.26f), (0.135f, 0.4f), (0.095f, 0.52f), (0.075f, 0.58f) }), white), hips, new Vector3(hips.position.x, feet.y, hips.position.z));
        // 180 = הגב. פתוחה מלפנים
        var veil = Shape(null, "Veil", Lathe(Meshes, "Veil", 24, new[] { (0.27f, 0.12f), (0.2f, 0.45f), (0.15f, 0.72f), (0.115f, 0.86f), (0.1f, 0.94f), (0.06f, 1.0f), (0.0f, 1.02f) }, 75f, 285f), Clear("Wed_Veil", new Color(1f, 1f, 1f, 0.2f)));
        On(veil, head, feet + Vector3.back * 0.01f * h);
        NoShadow(veil);
        var crown = Shape(null, "Crown", Torus(Meshes, "Crown", 0.062f, 0.007f, 24, 6), gold);
        On(crown, head, feet + Vector3.up * 0.965f * h);
        for (int i = -2; i <= 2; i++)
        {
            var f = Phase6Builder.Prim(PrimitiveType.Sphere, null, "Flower", i % 2 == 0 ? white : pink);
            On(f, head, feet + (Vector3.up * 0.97f + Quaternion.Euler(0f, i * 32f, 0f) * Vector3.forward * 0.065f) * h);
            f.localScale *= 0.028f;
        }
        for (int i = 0; i < 9; i++)
        {
            var f = Phase6Builder.Prim(PrimitiveType.Sphere, null, "Bouquet", i % 4 == 0 ? green : i % 2 == 0 ? pink : white);
            On(f, hand, hand.position + (Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * (i == 0 ? 0f : 0.035f) + Vector3.left * 0.05f) * h);
            f.localScale *= 0.045f;
        }
        return Done(go);
    }

    // ---------- הפריטים. לכולם מעמד עם Collider ברדיוס StandRadius ----------

    static readonly Color ItemGlow = new Color(1f, 0.8f, 0.35f);

    static GameObject RingItem()
    {
        var go = New("Item_Ring", out var t);
        Shape(t, "Pedestal", Lathe(Meshes, "Pedestal", 24, new[] { (0.3f, 0f), (0.3f, 0.08f), (0.17f, 0.14f), (0.15f, 0.62f), (0.27f, 0.72f), (0.27f, 0.8f), (0f, 0.8f) }), white);
        Box(t, V(0f, 0.85f, 0.02f), V(0.26f, 0.1f, 0.22f), red); Box(t, V(0f, 0.905f, 0.02f), V(0.22f, 0.012f, 0.18f), black);
        Box(t, V(0f, 1.0f, -0.13f), V(0.26f, 0.22f, 0.05f), red, V(-15f, 0f, 0f));
        SolidRound(t, 0.3f, 0.95f);
        var model = Node(t, "Model", V(0f, 1.24f, 0f));                 // טבעת גדולה, שיראו מרחוק
        Shape(model, "Band", Torus(Meshes, "WeddingRing", 0.17f, 0.024f, 40, 12), Glow("Wed_RingGold", new Color(1f, 0.66f, 0.16f), 0.5f), Vector3.zero, V(90f, 0f, 0f));
        var gem = Box(model, V(0f, 0.235f, 0f), Vector3.one * 0.085f, Glow("Wed_Diamond", new Color(0.75f, 0.92f, 1f), 1.6f), V(45f, 0f, 45f)); gem.name = "Gem";
        Cyl(model, V(0f, 0.17f, 0f), 0.07f, 0.03f, gold);
        Item(t, Meshes, WeddingData.Ring, "the ring", model, ItemGlow, 1.05f);
        return Done(go);
    }

    static GameObject CakeItem()
    {
        var go = New("Item_Cake", out var t);
        Shape(t, "Stand", Lathe(Meshes, "CakeTable", 24, new[] { (0.36f, 0.04f), (0.34f, 0.3f), (0.335f, 0.7f), (0.32f, 0.72f), (0f, 0.72f) }), cloth);
        SolidRound(t, 0.34f, 0.72f);
        var model = Node(t, "Model", V(0f, 0.74f, 0f));
        Cyl(model, Vector3.zero, 0.62f, 0.02f, silver);
        float y = 0.02f;
        for (int k = 0; k < 3; k++)
        {
            float d = 0.54f - k * 0.16f, h = 0.2f;
            Cyl(model, V(0f, y, 0f), d, h, k == 1 ? pink : white);
            Shape(model, "Cream", Torus(Meshes, "CakeCream" + k, d / 2f, 0.022f, 28, 8), k == 1 ? white : pink, V(0f, y + 0.012f, 0f));
            int n = 9 - k * 2;
            for (int i = 0; i < n; i++) Ball(model, Quaternion.Euler(0f, i * 360f / n, 0f) * V(0f, 0f, d / 2f - 0.035f) + Vector3.up * (y + h + 0.015f), Vector3.one * 0.045f, red);
            y += h;
        }
        // חתן וכלה קטנים למעלה
        for (int s = -1; s <= 1; s += 2)
        {
            var m = s < 0 ? black : white;
            Cyl(model, V(s * 0.035f, y, 0f), s < 0 ? 0.045f : 0.07f, 0.1f, m); Ball(model, V(s * 0.035f, y + 0.125f, 0f), Vector3.one * 0.045f, Flat("Wed_Skin", new Color(0.86f, 0.66f, 0.53f)));
        }
        Item(t, Meshes, WeddingData.Cake, "the cake", model, ItemGlow, 1.05f);
        return Done(go);
    }

    // ז'קט, חולצה ועניבה על בובת חייט
    static GameObject SuitItem()
    {
        var go = New("Item_Suit", out var t);
        Cyl(t, Vector3.zero, 0.55f, 0.05f, darkWood); Cyl(t, V(0f, 0.05f, 0f), 0.05f, 0.75f, gold);
        SolidRound(t, 0.27f, 1.5f);
        var model = Node(t, "Model", V(0f, 0.8f, 0f));
        var torso = Shape(model, "Jacket", Lathe(Meshes, "SuitJacket", 24, new[] { (0.23f, 0f), (0.2f, 0.18f), (0.19f, 0.3f), (0.235f, 0.52f), (0.22f, 0.62f), (0.1f, 0.7f), (0f, 0.71f) }), navy);
        torso.localScale = V(1f, 1f, 0.62f);
        Cyl(model, V(0f, 0.69f, 0f), 0.12f, 0.08f, white); Ball(model, V(0f, 0.79f, 0f), V(0.1f, 0.06f, 0.1f), gold);
        Box(model, V(0f, 0.53f, 0.128f), V(0.13f, 0.26f, 0.035f), white, V(-6f, 0f, 0f));
        Box(model, V(0f, 0.52f, 0.15f), V(0.045f, 0.26f, 0.015f), red, V(-6f, 0f, 0f));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(model, V(s * 0.075f, 0.52f, 0.143f), V(0.06f, 0.3f, 0.02f), black, V(-6f, 0f, s * -16f));                                // דשים
            Bar(model, V(s * 0.2f, 0.6f, 0f), V(s * 0.31f, 0.32f, 0.02f), 0.12f, navy); Bar(model, V(s * 0.31f, 0.32f, 0.02f), V(s * 0.31f, 0.06f, 0.07f), 0.1f, navy);
            Ball(model, V(s * 0.2f, 0.6f, 0f), Vector3.one * 0.135f, navy); Ball(model, V(s * 0.31f, 0.32f, 0.02f), Vector3.one * 0.115f, navy);
            Bar(model, V(s * 0.31f, 0.06f, 0.07f), V(s * 0.31f, 0.03f, 0.076f), 0.085f, white);
        }
        for (int i = 0; i < 2; i++) Ball(model, V(0f, 0.3f - i * 0.09f, 0.125f), Vector3.one * 0.025f, gold);
        Box(model, V(0.13f, 0.5f, 0.133f), V(0.05f, 0.03f, 0.02f), white);
        Item(t, Meshes, WeddingData.Suit, "the suit", model, ItemGlow, 1.05f);
        return Done(go);
    }

    // ---------- מלצר וכוס ----------

    static GameObject Waiter()
    {
        var go = New("Waiter", out var t);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        var col = go.AddComponent<CapsuleCollider>(); col.isTrigger = true; col.center = Vector3.up * 0.9f; col.radius = 0.45f; col.height = 1.8f;
        var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        go.AddComponent<Hazard>().speed = 1.8f;
        var tray = Node(t, "Tray", V(0.36f, 1.53f, 0.16f));
        Cyl(tray, Vector3.zero, 0.5f, 0.02f, silver);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, 0.16f);
            Cyl(tray, p + Vector3.up * 0.02f, 0.012f, 0.07f, glassMat); Cyl(tray, p + Vector3.up * 0.09f, 0.065f, 0.05f, wine); Cyl(tray, p + Vector3.up * 0.09f, 0.075f, 0.1f, glassMat);
        }
        var palm = Node(tray, "Palm", V(0f, -0.03f, 0f));
        var man = Person(t, Npc("Waiter"), Vector3.zero, 0f, 1.78f, Loop("WaiterWalk", "Walking", true));
        if (!man.TryGetComponent(out Animator anim)) anim = man.GetComponentInChildren<Animator>();
        var so = new SerializedObject(anim.gameObject.AddComponent<ServingTray>());
        so.FindProperty("palm").objectReferenceValue = palm;
        so.ApplyModifiedPropertiesWithoutUndo();
        var disc = Cyl(t, V(0f, 0.016f, 0f), 1.5f, 0.004f, Clear("Wed_WaiterZone", new Color(0.9f, 0.12f, 0.02f, 0.2f))); // סימן עדין שמסוכן לגעת בו
        NoShadow(disc);
        return Done(go);
    }

    static GameObject Whisky()
    {
        var go = New("WhiskyGlass", out var t);
        Cyl(t, V(0f, -0.06f, 0f), 0.13f, 0.18f, glassMat); Cyl(t, V(0f, -0.055f, 0f), 0.115f, 0.1f, Glow("Wed_Whisky", new Color(1f, 0.32f, 0.03f), 2.2f));
        NoShadow(t);
        return Done(go);
    }
}
