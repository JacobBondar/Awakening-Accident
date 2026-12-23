using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stage11Night7Builder;
using static Stage12OpeningProps;

// התפאורה של סרט הפתיחה. המשרד, הבר ומגרש החניה הם עותקים של הסצנות של ליל 7 (אותו מקום, אותו ערב), עם מה שרואים רק מבפנים.
// בשני החדרים הוא פונה ל-+X. שמאל שלו = +Z.
static class Stage12OpeningSets
{
    const string Root = "Assets/_Project";

    static T Load<T>(string path) where T : Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>($"{Root}/{path}");
        if (o == null) Debug.LogError("Stage 12: missing " + path);
        return o;
    }

    static Material Shared(string name) => Load<Material>($"Materials/{name}.mat"); // של ליל 7, לקריאה בלבד

    internal static Transform Find(Transform root, string name)
    {
        var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        if (t == null) Debug.LogError($"Stage 12: {root.name} has no {name}");
        return t;
    }

    static void Remove(Transform root, params string[] names)
    {
        foreach (var x in root.GetComponentsInChildren<Transform>(true).Where(x => names.Contains(x.name)).ToArray())
            if (x != null) Object.DestroyImmediate(x.gameObject);
    }

    static Transform Copy(Transform parent, string prefab)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"Prefabs/Drive/{prefab}.prefab"));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetParent(parent, false);
        if (go.TryGetComponent(out VignetteSet set)) Object.DestroyImmediate(set);
        return go.transform;
    }

    // קטע מוכן שלא נוגעים בתוכו: נשאר מקושר ל-prefab של ליל 7
    static Transform Piece(Transform parent, string prefab)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"Prefabs/Drive/{prefab}.prefab"));
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static void Place(Transform root, string name, float x, float y, float z, float pitch, float yaw, float roll)
    {
        var t = Find(root, name);
        t.localPosition = new Vector3(x, y, z);
        t.localRotation = Quaternion.Euler(pitch, yaw, roll);
    }

    // גוף ראשון: אותו שחקן, בלי נקודת מבט (הראש מוסתר) ועם FirstPersonBody
    static void FirstPerson(Transform actor, params (string field, Object value)[] fields)
    {
        if (!actor.TryGetComponent(out VignetteActor a)) a = actor.gameObject.AddComponent<VignetteActor>();
        var so = new SerializedObject(a);
        so.FindProperty("prefab").objectReferenceValue = Load<GameObject>("Prefabs/Hero/Hero_Suit.prefab");
        so.FindProperty("locomotion").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Stage11AnimBuilder.ControllerPath);
        so.FindProperty("height").floatValue = 1.8f;
        so.FindProperty("seated").boolValue = true;
        so.FindProperty("look").objectReferenceValue = null;
        foreach (var (field, value) in fields) so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        actor.gameObject.AddComponent<FirstPersonBody>();
    }

    static void Tune(Transform actor, float lean, float curlL, float curlR)
    {
        var so = new SerializedObject(actor.GetComponent<VignetteActor>());
        so.FindProperty("lean").floatValue = lean;
        so.FindProperty("curlL").floatValue = curlL;
        so.FindProperty("curlR").floatValue = curlR;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- משרד ----------

    internal static Transform Office(Transform parent)
    {
        var t = Copy(parent, "Vignette_Office");
        Remove(t, "ShadowAt", "Sheet", "Mug", "Coffee", "Cup", "PhoneOn", "PhoneLight", "CamFrom", "CamTo", "LookFrom", "LookTo", "Papers");
        Material wall = Shared("Vig_OfficeWall"), frame = Shared("Vig_Frame"), paper = Shared("Vig_Paper"), carpet = Shared("Vig_Carpet");
        var ink = Flat("Open_Ink", 0.13f, 0.14f, 0.18f, 0.1f);
        var red = Flat("Open_MarkRed", 0.75f, 0.12f, 0.10f, 0.1f);
        var ceiling = Flat("Open_Ceiling", 0.075f, 0.085f, 0.11f, 0.05f);
        var panel = Flat("Open_LampOff", 0.16f, 0.18f, 0.22f, 0.3f);

        // החדר, מה שאין מאחורי הגב של המצלמה בליל 7
        Cube(t, "WallFront", 6.2f, 1.6f, 1f, 0.2f, 3.2f, 9f, wall);
        Cube(t, "WallBack", -4.6f, 1.6f, 1f, 0.2f, 3.2f, 9f, wall);
        Cube(t, "WallRight", 0.8f, 1.6f, -3.3f, 11f, 3.2f, 0.2f, wall);
        Cube(t, "Ceiling", 0.8f, 3.15f, 1f, 11f, 0.1f, 9f, ceiling);
        Cube(t, "FloorMore", 0.8f, -0.051f, -2.9f, 11f, 0.1f, 1.2f, carpet);
        foreach (float x in new[] { -1.6f, 1.2f, 4f }) foreach (float z in new[] { -1.4f, 1.6f }) Cube(t, "Panel", x, 3.09f, z, 1.2f, 0.03f, 0.6f, panel);

        // מולו: שולחנות ריקים, ארון, ודלת עם אור במסדרון
        Put(t, "Furniture/desk", 3.2f, 0f, -1.1f, 90f, 1.6f, 0.74f, 0.75f);
        Put(t, "Furniture/computerScreen", 3.3f, 0.74f, -1.1f, 90f, 0.55f, 0.42f, 0.18f);
        Put(t, "Furniture/chairDesk", 2.5f, 0f, -1.0f, 250f, 0.6f, 1.0f, 0.6f);
        Put(t, "Furniture/desk", 4.4f, 0f, 1.5f, 90f, 1.6f, 0.74f, 0.75f);
        Put(t, "Furniture/computerScreen", 4.5f, 0.74f, 1.5f, 90f, 0.55f, 0.42f, 0.18f);
        Put(t, "Furniture/chairDesk", 3.7f, 0f, 1.7f, 290f, 0.6f, 1.0f, 0.6f);
        Put(t, "Furniture/bookcaseClosedWide", 5.85f, 0f, 0.6f, 270f, 1.5f, 1.9f, 0.45f);
        Put(t, "Furniture/coatRackStanding", 5.6f, 0f, 2.6f, 0f, 0.45f, 1.7f, 0.45f);
        Cube(t, "DoorFrame", 6.08f, 1.12f, -1.7f, 0.08f, 2.24f, 1.16f, frame);
        Cube(t, "DoorGlass", 6.03f, 1.1f, -1.7f, 0.04f, 2.08f, 0.96f, Glow("Open_Corridor", 0.62f, 0.58f, 0.42f, 0.35f));
        Cube(t, "ExitBox", 6.05f, 2.55f, -1.7f, 0.06f, 0.24f, 0.6f, Glow("Open_ExitBox", 0.02f, 0.30f, 0.12f, 0.8f));
        Sign(t, "EXIT", 6.0f, 2.55f, -1.7f, 0f, 90f, 0.15f, new Color(0.75f, 1f, 0.8f)).fontStyle = TMPro.FontStyles.Bold;
        Lamp(t, "ExitLight", 5.6f, 2.4f, -1.7f, 0.15f, 1f, 0.4f, 0.7f, 2.6f);
        Lamp(t, "CorridorLight", 5.4f, 1.0f, -1.7f, 1f, 0.9f, 0.65f, 1.1f, 3f);

        Lamp(t, "RoomFill", 3.0f, 2.7f, 0.6f, 0.45f, 0.58f, 1f, 0.9f, 7f);

        // המסך: גיליון שלא נגמר
        Find(t, "ScreenGlow").GetComponent<MeshRenderer>().sharedMaterial = Glow("Open_Screen", 0.30f, 0.38f, 0.48f, 0.42f);
        Cube(t, "Bezel", 0.5535f, 1.03f, 0.02f, 0.012f, 0.40f, 0.64f, frame);
        var keys = Find(t, "computerKeyboard");
        foreach (var k in keys.GetComponentsInChildren<MeshRenderer>()) k.sharedMaterials = k.sharedMaterials.Select(_ => frame).ToArray();
        for (int row = 0; row < 4; row++) for (int k = 0; k < 13; k++) Cube(t, "Key", 0.29f - row * 0.031f, 0.773f, 0.20f - k * 0.030f, 0.024f, 0.006f, 0.023f, panel);
        Dim(t, "ScreenLight", 0.55f);
        Dim(t, "DeskLight", 0.35f);
        Dim(t, "WindowLight", 0.9f);
        Skyline(t);
        var bar = Glow("Open_ScreenBar", 0.05f, 0.18f, 0.42f, 0.8f);
        var dark = Flat("Open_ScreenInk", 0.02f, 0.03f, 0.06f, 0.1f);
        var alert = Glow("Open_ScreenRed", 0.9f, 0.08f, 0.05f, 0.9f);
        const float sx = 0.538f;
        Cube(t, "ScreenBar", sx, 1.132f, 0.02f, 0.003f, 0.030f, 0.50f, bar);
        Cube(t, "ScreenSide", sx, 0.98f, 0.222f, 0.003f, 0.262f, 0.075f, bar);
        Sign(t, "REPORT  Q4   -   DUE TOMORROW 08:00", sx - 0.004f, 1.132f, 0.02f, 0f, 90f, 0.016f, new Color(0.75f, 0.85f, 1f));
        var rng = new System.Random(4);
        for (int r = 0; r < 11; r++)
        {
            float y = 1.095f - r * 0.0225f;
            Cube(t, "ScreenLine", sx, y - 0.0112f, -0.022f, 0.002f, 0.0012f, 0.40f, dark);
            for (int c = 0; c < 5; c++)
            {
                if (r > 7 && c > 1) continue;                   // עוד לא סיים
                float w = c == 0 ? 0.045f + 0.02f * (float)rng.NextDouble() : 0.022f + 0.022f * (float)rng.NextDouble();
                Cube(t, "ScreenCell", sx, y, 0.165f - c * 0.083f - w * 0.5f, 0.002f, 0.0075f, w, c == 4 && r % 3 == 1 ? alert : dark);
            }
        }

        // על השולחן, מלמעלה: דפים, ערמה, קפה קר, טלפון, פתקים
        Page(t, 0.21f, 0.743f, 0.47f, 12f, 1, paper, ink, red);
        Page(t, 0.30f, 0.746f, 0.55f, -18f, 2, paper, ink);
        Page(t, 0.19f, 0.743f, -0.66f, 9f, 3, paper, ink);
        Page(t, 0.33f, 0.746f, -0.60f, -7f, 4, paper, ink, red);
        Page(t, 0.44f, 0.744f, 0.34f, 31f, 5, paper, ink);
        Cube(t, "Stack", 0.62f, 0.775f, -0.46f, 0.30f, 0.07f, 0.22f, paper, 8f);
        Cube(t, "Stack", 0.61f, 0.825f, -0.46f, 0.31f, 0.03f, 0.23f, Shared("Vig_Folder"), -6f);
        Cube(t, "Stack", 0.63f, 0.865f, -0.45f, 0.30f, 0.05f, 0.22f, paper, 12f);
        Cube(t, "Stack", 0.61f, 0.905f, -0.46f, 0.31f, 0.03f, 0.23f, Shared("Vig_FolderBlue"), 3f);
        Page(t, 0.61f, 0.922f, -0.46f, -9f, 6, paper, ink);
        var mug = Shared("Vig_Mug");
        Turn(t, "Mug", Lathe("Mug", 0f, 0f, 0.038f, 0f, 0.040f, 0.095f, 0.0355f, 0.095f, 0.034f, 0.008f, 0f, 0.008f), mug, 0.33f, 0.742f, -0.30f);
        Turn(t, "Coffee", Lathe("Mug_Coffee", 0f, 0.06f, 0.0352f, 0.06f, 0f, 0.0605f), Shared("Vig_Coffee"), 0.33f, 0.742f, -0.30f);
        var handle = Turn(t, "MugHandle", Torus("Mug_Handle", 0.026f, 0.006f), mug, 0.33f, 0.792f, -0.352f);
        handle.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var cup = Lathe("PaperCup", 0f, 0f, 0.030f, 0f, 0.041f, 0.105f, 0.038f, 0.105f, 0.029f, 0.01f, 0f, 0.01f);
        Turn(t, "Cup", cup, paper, 0.56f, 0.742f, 0.40f);
        Turn(t, "Cup", cup, paper, 0.62f, 0.742f, 0.32f);
        Turn(t, "Cup", cup, paper, 0.40f, 0.785f, -0.78f).localRotation = Quaternion.Euler(0f, 30f, 90f);
        var pen = Flat("Open_Pen", 0.03f, 0.06f, 0.20f, 0.7f);
        var p = Cyl(t, "Pen", 0.25f, 0.752f, 0.44f, 0.009f, 0.14f, pen);
        p.localRotation = Quaternion.Euler(90f, 70f, 0f);
        var note = Flat("Open_Note", 0.90f, 0.78f, 0.22f, 0.1f);
        Cube(t, "Note", 0.535f, 1.19f, 0.20f, 0.003f, 0.06f, 0.06f, note);
        Cube(t, "Note", 0.10f, 0.744f, -0.44f, 0.07f, 0.003f, 0.07f, note, 14f);
        Ball(t, "Crumpled", 0.50f, 0.775f, 0.62f, 0.07f, 0.06f, 0.07f, paper);
        Ball(t, "Crumpled", 0.12f, 0.77f, 0.74f, 0.06f, 0.055f, 0.065f, paper);

        // הידיים נחות משני צדי המקלדת
        Place(t, "HandL", 0.19f, 0.757f, 0.235f, 0f, 104f, 6f);
        Place(t, "HandR", 0.19f, 0.757f, -0.195f, 0f, 78f, -6f);
        FirstPerson(Find(t, "Actor"));
        Tune(Find(t, "Actor"), 6f, 10f, 10f);
        return t;
    }

    static void Dim(Transform root, string light, float by) { foreach (var l in root.GetComponentsInChildren<Light>(true)) if (l.name == light) l.intensity *= by; }

    // העיר מעבר לחלון: צלליות עם חלונות דולקים
    static void Skyline(Transform t)
    {
        var rng = new System.Random(21);
        Material shell = Flat("Open_Tower", 0.02f, 0.028f, 0.055f, 0.1f), warm = Shared("Vig_CityLight"), cool = Shared("Vig_CityBlue"), dim = Glow("Open_CityDim", 1f, 0.6f, 0.3f, 0.5f);
        for (float x = -6.6f; x < 7.5f;)
        {
            float w = 0.7f + 0.7f * (float)rng.NextDouble(), h = 0.5f + 1.3f * (float)rng.NextDouble();
            Cube(t, "Tower", x + w * 0.5f, 0.7f + h * 0.5f, 6.93f, w - 0.05f, h, 0.03f, shell);
            for (float y = 0.85f; y < 0.65f + h; y += 0.115f)
                for (float a = 0.09f; a < w - 0.1f; a += 0.10f)
                {
                    double k = rng.NextDouble();
                    if (k < 0.26) Cube(t, "Lit", x + a, y, 6.91f, 0.045f, 0.055f, 0.01f, k < 0.06 ? warm : k < 0.09 ? cool : dim);
                }
            x += w;
        }
    }

    // ---------- בר ----------

    internal static Transform Bar(Transform parent, out OpeningGlass glass)
    {
        var t = Copy(parent, "Vignette_Bar");
        Remove(t, "ShadowAt", "Empty", "Dregs", "Glass", "Drink", "CamFrom", "CamTo", "LookFrom", "LookTo");
        // הבקבוק שעל הדלפק: במקומו אחד שמחזיק מקרוב
        foreach (var b in t.Cast<Transform>().Where(x => (x.name == "Bottle" || x.name == "BottleNeck") && x.localPosition.z < 1f).ToArray()) Object.DestroyImmediate(b.gameObject);

        Material wall = Shared("Vig_BarWall"), wood = Shared("Vig_BarWood"), top = Shared("Vig_BarTop"), brass = Shared("Vig_Brass"), glow = Shared("Vig_ShelfLight");
        Material amber = Shared("Vig_BottleAmber"), green = Shared("Vig_BottleGreen"), blue = Shared("Vig_BottleBlue");
        var label = Flat("Open_Label", 0.62f, 0.55f, 0.40f, 0.2f);
        var labelRed = Flat("Open_LabelRed", 0.45f, 0.07f, 0.06f, 0.2f);
        var wallGlass = Glass("Open_Glass", 0.85f, 0.92f, 1f, 0.22f);
        var thick = Glass("Open_GlassThick", 0.9f, 0.95f, 1f, 0.45f);
        frost = Glass("Open_GlassFrost", 0.62f, 0.60f, 0.58f, 0.86f);
        frost.SetFloat("_Smoothness", 0.55f);
        frost.SetFloat("_Cull", 0f);            // גם הקיר הרחוק, דרך הפתח
        var whisky = Glow("Open_Whisky", 0.75f, 0.30f, 0.04f, 0.55f);

        Cube(t, "WallNear", -0.4f, 1.8f, -2.6f, 6.6f, 3.6f, 0.2f, wall);
        Cube(t, "Ceiling", -0.4f, 3.55f, 1.8f, 6.6f, 0.1f, 9f, Flat("Open_BarCeiling", 0.05f, 0.025f, 0.025f, 0.1f));

        // מולו, מאחורי הדלפק: ארון נמוך ושלושה מדפים מוארים
        Cube(t, "BackBar", 2.42f, 0.46f, 1.25f, 0.44f, 0.92f, 3.4f, wood);
        Cube(t, "BackBarTop", 2.41f, 0.94f, 1.25f, 0.50f, 0.04f, 3.4f, top);
        Cube(t, "BackGlow", 2.62f, 1.62f, 1.25f, 0.04f, 1.25f, 2.9f, glow);
        foreach (float z in new[] { -0.24f, 2.74f }) Cube(t, "ShelfSide", 2.50f, 1.66f, z, 0.30f, 1.42f, 0.07f, wood);
        Cube(t, "ShelfTop", 2.49f, 2.39f, 1.25f, 0.34f, 0.07f, 3.05f, wood);
        var rng = new System.Random(12);
        float[] rows = { 0.96f, 1.36f, 1.78f };
        for (int r = 0; r < 3; r++)
        {
            if (r > 0) Cube(t, "ShelfRow", 2.49f, rows[r] - 0.02f, 1.25f, 0.26f, 0.03f, 2.9f, wood);
            for (float z = -0.08f; z < 2.62f; z += 0.115f + 0.05f * (float)rng.NextDouble())
            {
                double k = rng.NextDouble();
                BottleAt(t, 2.47f, rows[r], z, rng.NextDouble() < 0.6, k < 0.5 ? amber : k < 0.75 ? green : blue, rng.NextDouble() < 0.7 ? label : labelRed, 0.95f + 0.2f * (float)rng.NextDouble());
            }
        }
        Dim(t, "FaceLight", 0.12f);
        Lamp(t, "ShelfLight", 2.1f, 1.7f, 0.5f, 1f, 0.58f, 0.28f, 1.3f, 2.4f);
        Lamp(t, "ShelfLight", 2.1f, 1.7f, 2.0f, 1f, 0.58f, 0.28f, 1.3f, 2.4f);

        // על הדלפק. פחות מבריק מאשר בליל 7: מקרוב ההשתקפות של המנורה מסנוורת
        Find(t, "CounterTop").GetComponent<MeshRenderer>().sharedMaterial = Flat("Open_BarTop", 0.20f, 0.085f, 0.045f, 0.55f);
        BottleAt(t, 0.84f, 1.08f, 0.72f, false, amber, label, 1.15f);
        var mat = Flat("Open_BarMat", 0.03f, 0.03f, 0.035f, 0.2f);
        Cube(t, "BarMat", 0.90f, 1.086f, 1.55f, 0.18f, 0.012f, 0.5f, mat);
        Cube(t, "Napkin", 0.52f, 1.082f, 1.42f, 0.12f, 0.003f, 0.12f, label, 20f);
        Turn(t, "Coaster", Lathe("Coaster", 0f, 0f, 0.052f, 0f, 0.052f, 0.004f, 0f, 0.004f), labelRed, 0.465f, 1.08f, 1.075f);
        Turn(t, "Bowl", Lathe("Bowl", 0f, 0f, 0.04f, 0f, 0.075f, 0.045f, 0.070f, 0.045f, 0.036f, 0.008f, 0f, 0.008f), brass, 0.80f, 1.08f, 2.02f);

        // הריקות, מתווספות בעצימות
        float[,] at = { { 0.60f, 1.36f }, { 0.68f, 1.25f }, { 0.55f, 1.27f }, { 0.72f, 1.40f } };
        for (int i = 0; i < 4; i++) Tumbler(t, "Empty" + (i + 1), at[i, 0], 1.08f, at[i, 1], wallGlass, thick, whisky, 0.08f, out _).gameObject.SetActive(false);

        // הכוס ביד: הציר שלה לאורך X- של היד
        var hand = Find(t, "HandR");
        var g = Tumbler(hand, "Tumbler", 0.030f, -0.073f, -0.024f, wallGlass, thick, whisky, 1f, out var liquid);
        g.localRotation = Quaternion.Euler(0f, 0f, 90f);
        var ice = Glass("Open_Ice", 0.9f, 0.96f, 1f, 0.4f);
        var c1 = Cube(liquid, "Ice", 0.010f, 0.076f, 0.006f, 0.024f, 0.024f, 0.024f, ice, 25f);
        var c2 = Cube(liquid, "Ice", -0.012f, 0.078f, -0.008f, 0.022f, 0.022f, 0.022f, ice, 60f);
        c1.localRotation *= Quaternion.Euler(12f, 0f, 20f); c2.localRotation *= Quaternion.Euler(-15f, 0f, 8f);
        glass = t.gameObject.AddComponent<OpeningGlass>();
        glass.liquid = liquid;

        Place(t, "HandL", 0.44f, 1.095f, 1.50f, 0f, 72f, 5f);
        Place(t, "HandR", 0.42f, 1.115f, 1.06f, 0f, 80f, -90f);
        Place(t, "GlassDown", 0.42f, 1.115f, 1.06f, 0f, 80f, -90f);
        Place(t, "GlassMouth", 0.235f, 1.365f, 1.215f, -12f, 70f, -90f);
        Place(t, "GlassTilt", 0.215f, 1.405f, 1.225f, -30f, 70f, -90f);
        Place(t, "Waiter", 1.62f, 0f, 2.75f, 0f, 230f, 0f);
        FirstPerson(Find(t, "Actor"));
        Tune(Find(t, "Actor"), 8f, 12f, 24f);
        return t;
    }

    // ---------- מגרש החניה ----------

    // המכונית פונה ל--X. מולה: היציאה מהמגרש, והכביש שמתחיל מעבר לה
    internal static Transform CarPark(Transform parent)
    {
        var t = Copy(parent, "Vignette_CarPark");
        Remove(t, "ShadowAt", "Actor", "CamFrom", "CamTo", "LookFrom", "LookTo", "FrontFill");
        var at = Find(t, "CarAt");
        for (int i = at.childCount - 1; i >= 0; i--) Object.DestroyImmediate(at.GetChild(i).gameObject);

        Material dark = Shared("Vig_Dark"), post = Shared("Vig_Post"), brick = Flat("Open_Brick", 0.020f, 0.011f, 0.010f, 0.2f), line = Shared("Vig_ParkLine");
        // הרחוב
        for (int i = 0; i < 2; i++)
        {
            var road = Piece(t, i == 0 ? "Road_B" : "Road_C");
            road.localPosition = new Vector3(-16f - i * 50f, 0.03f, 0f);
            road.localRotation = Quaternion.Euler(0f, 270f, 0f);
        }
        for (int i = 0; i < 4; i++) SpotLight(t, "RoadLamp", -20f - i * 12.5f, 7.4f, i % 2 == 0 ? 4.3f : -4.3f, 90f, 0f, 104f, 1f, 0.76f, 0.46f, 130f, 20f);

        // חומה נמוכה משני צדי היציאה, ושלט שהפנסים מגלים
        Cube(t, "LowWall", -9.5f, 0.85f, 5.6f, 0.35f, 1.7f, 12.4f, brick);
        Cube(t, "LowWall", -9.5f, 0.75f, -11.3f, 0.35f, 1.5f, 11f, brick);
        foreach (float z in new[] { -0.8f, -5.6f }) Cube(t, "GatePost", -9.5f, 0.9f, z, 0.5f, 1.8f, 0.5f, brick);
        var board = Flat("Open_SignBoard", 0.23f, 0.23f, 0.20f, 0.1f);
                Cube(t, "SignBoard", -9.29f, 1.08f, 1.45f, 0.04f, 1.05f, 2.35f, board);
        Sign(t, "DRIVE HOME\n<b>SAFELY</b>", -9.26f, 1.08f, 1.45f, 0f, 270f, 0.225f, new Color(0.004f, 0.004f, 0.01f));
        // שכנים בחניה
        Put(t, "Cars/hatchback-sports", -6.4f, 0f, -7.2f, 84f, 1.85f, 1.4f, 4.2f);
        Put(t, "Cars/suv", -6.2f, 0f, 5.4f, 93f, 1.95f, 1.75f, 4.4f);
        foreach (float z in new[] { -4.0f, -2.9f + 0.4f }) Cube(t, "ParkLine", -5.6f, 0.008f, z, 3.4f, 0.012f, 0.12f, line);
        Put(t, "Cars/cone", -9.2f, 0f, -1.7f, 20f, 0.42f, 0.62f, 0.42f);
        var puddle = Find(t, "Rain");
        puddle.localPosition = new Vector3(-6f, 12f, 0f);
        return t;
    }

    // ---------- תא הנהג. הנסיעה ל-+Z, הנהג ב-x = -0.38, הרצפה של העולם ב-y = 0 ----------

    internal static OpeningCabin Cabin(Transform parent, bool driving = false)
    {
        var root = Point(parent, "Cabin", 0f, 0f, 0f);
        var t = Point(root, "Body", 0f, 0f, 0f);
        var cabin = root.gameObject.AddComponent<OpeningCabin>();
        cabin.body = t;

        var dash = Flat("Open_Dash", 0.055f, 0.057f, 0.066f, 0.35f);
        var dashTop = Flat("Open_DashTop", 0.035f, 0.036f, 0.042f, 0.15f);
        var trim = Flat("Open_Trim", 0.09f, 0.092f, 0.105f, 0.5f);
        var lining = Flat("Open_Lining", 0.10f, 0.10f, 0.115f, 0.05f);
        var seatMat = Flat("Open_Seat", 0.075f, 0.065f, 0.06f, 0.3f);
        var rubber = Flat("Open_Rubber", 0.02f, 0.02f, 0.022f, 0.3f);
        var leather = Flat("Open_Wheel", 0.045f, 0.043f, 0.045f, 0.55f);
        var chrome = Flat("Open_Chrome", 0.35f, 0.36f, 0.40f, 0.8f);
        var paint = Flat("Open_Paint", 0.36f, 0.03f, 0.022f, 0.7f);        // אדומה, כמו המכונית של ליל 7

        // מראות צד: זכוכית כהה ומטה, עם כמה פנסי רחוב מאחור. צוירו ביד: שום דבר לא באמת משתקף, גם לא הוא
        var mirrorFace = Flat("Open_MirrorFace", 0.075f, 0.095f, 0.14f, 0.2f);
        var mirrorRoad = Flat("Open_MirrorRoad", 0.018f, 0.020f, 0.026f, 0.2f);
        var mirrorLamp = Glow("Open_MirrorLamp", 1f, 0.72f, 0.42f, 0.8f);

        // דשבורד, קונסולה, רצפה
        Extrude(t, "DashBody", 0f, 1.5f, dash, 0.60f, 0.52f, 0.56f, 0.80f, 0.61f, 0.89f, 1.04f, 0.90f, 1.04f, 0.52f);
        Extrude(t, "DashPad", 0f, 1.5f, dashTop, 0.585f, 0.868f, 0.60f, 0.915f, 0.68f, 0.945f, 0.90f, 0.945f, 1.05f, 0.915f, 1.05f, 0.88f);
        Extrude(t, "Hood", -0.38f, 0.40f, dashTop, 0.49f, 1.0f, 0.52f, 1.022f, 0.72f, 1.005f, 0.84f, 0.93f, 0.60f, 0.984f);
        Cube(t, "HoodSide", -0.575f, 0.935f, 0.57f, 0.018f, 0.15f, 0.13f, dashTop);
        Cube(t, "HoodSide", -0.185f, 0.935f, 0.57f, 0.018f, 0.15f, 0.13f, dashTop);
        Cube(t, "TrimLine", 0.24f, 0.835f, 0.572f, 0.95f, 0.012f, 0.012f, chrome);
        Cube(t, "Glovebox", 0.46f, 0.72f, 0.572f, 0.44f, 0.15f, 0.02f, trim);
        Cube(t, "GloveLatch", 0.46f, 0.765f, 0.558f, 0.07f, 0.018f, 0.012f, chrome);
        for (int i = 0; i < 2; i++)
        {
            Cube(t, "Vent", -0.02f + i * 0.17f, 0.80f, 0.565f, 0.145f, 0.055f, 0.02f, rubber);
            for (int k = 0; k < 4; k++) Cube(t, "VentBlade", -0.02f + i * 0.17f, 0.782f + k * 0.012f, 0.553f, 0.135f, 0.003f, 0.012f, trim);
        }
        Cube(t, "Radio", 0.065f, 0.715f, 0.566f, 0.30f, 0.075f, 0.02f, rubber);
        Cyl(t, "Knob", -0.055f, 0.715f, 0.55f, 0.03f, 0.03f, chrome).localRotation = Quaternion.Euler(90f, 0f, 0f);
        Cyl(t, "Knob", 0.185f, 0.715f, 0.55f, 0.03f, 0.03f, chrome).localRotation = Quaternion.Euler(90f, 0f, 0f);
        Cube(t, "Console", 0f, 0.42f, 0.25f, 0.24f, 0.28f, 0.9f, dash);
        Cyl(t, "Stick", 0f, 0.64f, 0.30f, 0.022f, 0.17f, chrome).localRotation = Quaternion.Euler(-12f, 0f, 0f);
        Ball(t, "StickKnob", 0f, 0.73f, 0.28f, 0.055f, 0.06f, 0.055f, leather);
        Cube(t, "Floor", 0f, 0.22f, 0f, 1.5f, 0.05f, 2.2f, lining);
        Cube(t, "Firewall", 0f, 0.45f, 1.02f, 1.5f, 0.6f, 0.05f, rubber);

        // מושבים
        foreach (float x in new[] { -0.38f, 0.38f })
        {
            Cube(t, "SeatBase", x, 0.36f, -0.16f, 0.50f, 0.16f, 0.52f, seatMat);
            var back = Cube(t, "SeatBack", x, 0.74f, -0.50f, 0.50f, 0.72f, 0.14f, seatMat);
            back.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            Cube(t, "HeadRest", x, 1.20f, -0.62f, 0.27f, 0.17f, 0.09f, seatMat);
        }
        Cube(t, "RearWall", 0f, 0.8f, -1.15f, 1.5f, 1.3f, 0.05f, lining);

        // גג, עמודים, דלתות
        Vector3 al = new Vector3(-0.70f, 0.93f, 1.02f), bl = new Vector3(-0.60f, 1.40f, 0.36f), ar = new Vector3(0.70f, 0.93f, 1.02f), br = new Vector3(0.60f, 1.40f, 0.36f);
        Beam(t, "PillarA", al, bl, 0.07f, 0.05f, lining);
        Beam(t, "PillarA", ar, br, 0.07f, 0.05f, lining);
        Cube(t, "Header", 0f, 1.415f, 0.33f, 1.26f, 0.05f, 0.09f, lining);
        Cube(t, "Roof", 0f, 1.445f, -0.42f, 1.26f, 0.03f, 1.5f, lining);
        foreach (float s in new[] { -1f, 1f })
        {
            Cube(t, "VisorFlap", s * 0.32f, 1.385f, 0.27f, 0.46f, 0.02f, 0.16f, trim).localRotation = Quaternion.Euler(-10f, 0f, 0f);
            Cube(t, "Door", s * 0.75f, 0.60f, 0.12f, 0.06f, 0.62f, 1.75f, lining);
            Cube(t, "DoorTop", s * 0.735f, 0.915f, 0.12f, 0.09f, 0.03f, 1.75f, dashTop);
            Cube(t, "ArmRest", s * 0.69f, 0.70f, 0.02f, 0.09f, 0.05f, 0.46f, trim);
            Cube(t, "DoorHandle", s * 0.70f, 0.80f, 0.28f, 0.02f, 0.025f, 0.11f, chrome);
            Beam(t, "RoofRail", new Vector3(s * 0.61f, 1.41f, 0.38f), new Vector3(s * 0.61f, 1.41f, -1.1f), 0.05f, 0.05f, lining);
            Beam(t, "PillarB", new Vector3(s * 0.74f, 0.92f, -0.30f), new Vector3(s * 0.62f, 1.41f, -0.34f), 0.09f, 0.04f, lining);
            Beam(t, "PillarC", new Vector3(s * 0.74f, 0.92f, -1.0f), new Vector3(s * 0.62f, 1.41f, -0.9f), 0.20f, 0.05f, lining);
            // מראת צד: אטומה, בלי השתקפות
            var mirror = Point(t, "SideMirror", s * 0.90f, 0.985f, 0.70f, 0f, s * 22f, 0f);
            Cube(mirror, "Shell", 0f, 0f, 0.012f, 0.196f, 0.124f, 0.022f, paint);
            Cube(mirror, "Edge", 0f, 0f, -0.002f, 0.190f, 0.118f, 0.010f, rubber);
            Cube(mirror, "Glass", 0f, 0f, -0.0075f, 0.176f, 0.104f, 0.003f, mirrorFace);
            Cube(mirror, "GlassRoad", 0f, -0.032f, -0.0092f, 0.174f, 0.038f, 0.001f, mirrorRoad);
            foreach (var (mx, my, ms) in new[] { (-0.045f, 0.018f, 0.007f), (-0.022f, 0.004f, 0.005f), (-0.008f, -0.004f, 0.0035f), (0.030f, 0.014f, 0.006f), (0.052f, 0.028f, 0.008f) })
                Cube(mirror, "GlassLamp", mx, my, -0.0095f, ms, ms, 0.001f, mirrorLamp);
            Beam(t, "MirrorFoot", new Vector3(s * 0.76f, 0.93f, 0.72f), new Vector3(s * 0.85f, 0.95f, 0.715f), 0.03f, 0.02f, rubber);
        }
        Cube(t, "MirrorStem", 0f, 1.375f, 0.37f, 0.02f, 0.06f, 0.02f, rubber);
        Cube(t, "Mirror", 0f, 1.325f, 0.35f, 0.23f, 0.065f, 0.03f, rubber);

        // מכסה המנוע, כמו שרואים מעל הדשבורד
        Extrude(t, "Bonnet", 0f, 1.50f, paint, 1.04f, 0.70f, 1.06f, 0.925f, 1.45f, 0.905f, 1.95f, 0.845f, 2.12f, 0.78f, 2.12f, 0.70f);
        foreach (float x in new[] { -0.42f, 0.42f }) Extrude(t, x < 0f ? "BonnetRibL" : "BonnetRibR", x, 0.05f, paint, 1.08f, 0.90f, 1.10f, 0.935f, 1.45f, 0.915f, 1.93f, 0.855f, 1.95f, 0.83f);

        // הגה: עמוד שנוטה אל הנהג, וטבעת עם שלושה חישורים
        var column = Point(t, "Column", -0.38f, 0.885f, 0.40f, 24f, 0f, 0f);
        Cyl(column, "Shaft", 0f, 0f, 0.13f, 0.075f, 0.24f, dash).localRotation = Quaternion.Euler(90f, 0f, 0f);
        Cube(column, "Stalk", -0.13f, 0.02f, 0.07f, 0.16f, 0.016f, 0.02f, rubber);
        Cube(column, "Stalk", 0.13f, 0.02f, 0.07f, 0.16f, 0.016f, 0.02f, rubber);
        var wheel = Point(column, "Wheel", 0f, 0f, 0f);
        Turn(wheel, "Ring", Torus("Wheel_Ring", 0.185f, 0.0145f), leather, 0f, 0f, 0f);
        var hub = Ball(wheel, "Hub", 0f, -0.005f, 0.012f, 0.13f, 0.105f, 0.05f, leather);
        hub.name = "Hub";
        Cube(wheel, "Badge", 0f, -0.002f, -0.0125f, 0.035f, 0.02f, 0.006f, chrome);
        foreach (float a in new[] { 100f, -100f, 180f })
        {
            var dir = Quaternion.Euler(0f, 0f, -a) * Vector3.up;
            Beam(wheel, "Spoke", dir * 0.05f + Vector3.forward * 0.008f, dir * 0.18f, 0.034f, 0.012f, chrome == null ? leather : trim);
        }
        cabin.wheel = wheel;
        const float grip = 62f, R = 0.187f;
        foreach (float s in new[] { -1f, 1f })
        {
            var radial = Quaternion.Euler(0f, 0f, -s * grip) * Vector3.up;
            var h = Point(wheel, s < 0f ? "HandL" : "HandR", 0f, 0f, 0f);
            h.localRotation = Quaternion.LookRotation(Quaternion.AngleAxis(s * 14f, Vector3.up) * Quaternion.Euler(-18f, 0f, 0f) * Vector3.forward, radial);
            h.localPosition = radial * (R + 0.022f) + Vector3.back * 0.022f;
        }

        // לוח שעונים: שתי סקאלות, נדלק עם המנוע
        var face = Flat("Open_GaugeFace", 0.012f, 0.012f, 0.015f, 0.4f);
        var tick = Glow("Open_GaugeTick", 1f, 0.62f, 0.25f, 1.1f);
        var needle = Glow("Open_GaugeNeedle", 1f, 0.12f, 0.05f, 1.8f);
        var cluster = Point(t, "Cluster", -0.38f, 0.915f, 0.56f, 16f, 0f, 0f);
        Cube(cluster, "Plate", 0f, 0f, 0.012f, 0.37f, 0.13f, 0.01f, face);
        var on = Point(cluster, "GaugesOn", 0f, 0f, 0f);
        cabin.needles = new Transform[2];
        for (int g = 0; g < 2; g++)
        {
            float x = g == 0 ? -0.09f : 0.09f;
            for (int i = 0; i <= 10; i++)
            {
                var q = Quaternion.Euler(0f, 0f, 120f - i * 24f);
                var k = Cube(on, "Tick", 0f, 0f, 0f, i % 2 == 0 ? 0.0032f : 0.002f, i % 2 == 0 ? 0.012f : 0.007f, 0.003f, tick);
                k.localPosition = new Vector3(x, 0f, 0f) + q * Vector3.up * 0.052f;
                k.localRotation = q;
            }
            var pivot = Point(on, "Needle", x, 0f, -0.004f, 0f, 0f, 120f);
            Cube(pivot, "Hand", 0f, 0.022f, 0f, 0.003f, 0.05f, 0.002f, needle);
            Ball(pivot, "Cap", 0f, 0f, 0f, 0.014f, 0.014f, 0.006f, face);
            cabin.needles[g] = pivot;
        }
        Lamp(on, "GaugeLight", 0f, 0.0f, -0.12f, 1f, 0.6f, 0.3f, 0.10f, 0.7f);
        var radio = Point(t, "RadioOn", 0f, 0f, 0f);
        Sign(radio, "23:18", 0.065f, 0.715f, 0.553f, 0f, 0f, 0.034f, new Color(1f, 0.55f, 0.2f)).fontStyle = TMPro.FontStyles.Bold;
        Lamp(radio, "RadioLight", 0.065f, 0.74f, 0.46f, 1f, 0.5f, 0.2f, 0.05f, 0.6f);
        cabin.engineLights = new[] { on.gameObject, radio.gameObject };

        // שמשות עם טיפות, ומגבים על המישור של השמשה
        Vector3 slope = (bl - al).normalized; slope.x = 0f; slope.Normalize();
        var rain = RainGlass(driving ? "Open_RainFrontRoad" : "Open_RainFront", -0.50f, 0.04f, 0.05f, 0.04f, 0.56f, driving ? 0.42f : 0.6f, driving ? 0.6f : 1f);
        var side = RainGlass(driving ? "Open_RainSideRoad" : "Open_RainSide", 0f, 0f, 0f, 0f, 0f, driving ? 0.3f : 0.4f, driving ? 0.6f : 1f);
        var front = Pane(t, "Windscreen", rain, al, bl, br, ar);
        var left = Pane(t, "WindowLeft", side, new Vector3(-0.745f, 0.93f, -0.30f), new Vector3(-0.63f, 1.40f, -0.34f), new Vector3(-0.63f, 1.40f, 0.36f), new Vector3(-0.735f, 0.93f, 0.98f));
        var right = Pane(t, "WindowRight", side, new Vector3(0.735f, 0.93f, 0.98f), new Vector3(0.63f, 1.40f, 0.36f), new Vector3(0.63f, 1.40f, -0.34f), new Vector3(0.745f, 0.93f, -0.30f));
        cabin.glass = new Renderer[] { front, left, right };
        var plane = Point(t, "WiperPlane", 0f, (al.y + ar.y) * 0.5f, al.z);
        plane.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, slope), slope);
        cabin.wipers = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var w = Point(plane, "Wiper", i == 0 ? -0.50f : 0.05f, 0.04f, 0.014f, 0f, 0f, OpeningCabin.WiperFrom);
            Cube(w, "Arm", 0.14f, 0f, 0.006f, 0.28f, 0.012f, 0.008f, rubber);
            Cube(w, "Blade", 0.33f, 0f, 0f, 0.46f, 0.010f, 0.014f, rubber);
            cabin.wipers[i] = w;
        }

        // פנסים, אותם ערכים כמו של Car_Player
        var lights = Point(t, "Front", 0f, 0f, 0f);
        foreach (float s in new[] { -1f, 1f }) SpotLight(lights, "Beam", s * 0.627f, 0.72f, 2.25f, 3.5f, s * 2f, 66f, 1f, 0.95f, 0.84f, 260f, 70f);

        // מעט אור שמגיע מהרחוב, כדי שיקראו את הפנים של המכונית
        Lamp(t, "StreetFill", -0.15f, 1.25f, 0.12f, 0.55f, 0.65f, 1f, 0.13f, 1.7f);

        var actor = Point(t, "Driver", -0.38f, 0.23f, -0.10f);
        var seat = Point(t, "Seat", -0.38f, 0.40f, -0.09f);
        Transform fl = Point(t, "FootL", -0.50f, 0.27f, 0.62f, -25f, 0f, 0f), fr = Point(t, "FootR", -0.27f, 0.27f, 0.68f, -25f, 0f, 0f);
        FirstPerson(actor, ("seat", seat), ("handL", Find(wheel, "HandL")), ("handR", Find(wheel, "HandR")), ("footL", fl), ("footR", fr));
        Tune(actor, 3f, 62f, 62f);
        return cabin;
    }

    // ---------- הכביש והצומת של ליל 7 ----------

    const int CrossingAt = 5, Beyond = 4;   // קטעים של 50 מ'

    internal static OpeningDrive Road(Transform parent)
    {
        var drive = parent.gameObject.AddComponent<OpeningDrive>();
        for (int i = -1; i <= CrossingAt + Beyond; i++)
            if (i != CrossingAt) Piece(parent, "Road_" + "ABDCBADC"[(i + 8) % 8]).localPosition = new Vector3(0f, 0f, i * 50f);

        // הצומת, בלי הרצף של ליל 7 ובלי הנקודה שבה הוא עומד: אף אחד לא נמצא שם
        var crossing = Copy(parent, "Road_Crossing");
        crossing.localPosition = new Vector3(0f, 0f, CrossingAt * 50f);
        Object.DestroyImmediate(crossing.GetComponent<RedLight>());
        foreach (var a in crossing.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
        Remove(crossing, "FaceLight", "Himself", "Halt");
        var other = crossing.GetComponentInChildren<DriveCar>(true);
        other.transform.SetParent(parent, false);
        other.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        other.gameObject.SetActive(false);

        drive.other = other;
        drive.crossingZ = CrossingAt * 50f;
        drive.startZ = 5.4f;
        drive.cabin = Cabin(parent, true);
        drive.cabin.engineAt = drive.cabin.wipersAt = -20.3f;
        drive.beams = Find(drive.cabin.transform, "Front").GetComponentsInChildren<Light>(true);
        drive.rain = Piece(parent, "Drive_Rain");
        drive.lamps = new Transform[9];
        for (int i = 0; i < drive.lamps.Length; i++) drive.lamps[i] = Piece(parent, "Lamp_Light");

        // x, z בזמן 0, מהירות. המונית היא זו שכמעט נכנסים בה. ממול: אף אחד לא בצומת ברגע הפגיעה
        var list = new System.Collections.Generic.List<OpeningDrive.Mover>();
        void Add(string car, float x, float z, float speed)
        {
            var c = Piece(parent, car);
            if (speed < 0f) c.localRotation = Quaternion.Euler(0f, 180f, 0f);
            c.localPosition = new Vector3(x, 0f, z);
            list.Add(new OpeningDrive.Mover { car = c, lights = speed > 0f ? c.GetComponent<DriveCar>() : null, x = x, z = z, speed = speed });
        }
        Add("Traffic_Taxi", -3.2f, 61.5f, 9f);
        Add("Traffic_Van", 0f, 42f, 20f);
        Add("Traffic_Hatch", 3.2f, 27f, 18.5f);
        float[] ahead = { 60f, 135f, 190f, 262f, 330f, 405f, 590f, 660f };
        for (int i = 0; i < ahead.Length; i++) Add(i % 3 == 1 ? "Oncoming_Van" : "Oncoming_Sedan", i % 2 == 0 ? -10.4f : -13.6f, ahead[i], -14f);
        drive.traffic = list.ToArray();
        return drive;
    }

    static Material RainGlass(string name, float x1, float y1, float x2, float y2, float arm, float alpha, float fill)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var shader = Load<Shader>("Shaders/RainGlass.shader");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetVector("_Pivots", new Vector4(x1, y1, x2, y2));
        m.SetVector("_Arm", new Vector4(arm, OpeningCabin.WiperFrom, OpeningCabin.WiperSweep, OpeningCabin.WiperPeriod));
        m.SetFloat("_Alpha", alpha);
        m.SetFloat("_Fill", fill);
        EditorUtility.SetDirty(m);
        return m;
    }
}
