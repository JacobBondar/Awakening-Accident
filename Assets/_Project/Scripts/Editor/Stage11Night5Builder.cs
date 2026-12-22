using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stage11Props;

// שלב 11, לילה 5 (2014, הפקק): מכוניות עם Colliders לפי הצללית, אופנוע ורוכב, בור ביוב, דוכן סושי, משטרה, רחוב, ערכה, Mode ופרופיל.
// אפשר להריץ שוב. נוגע רק בנכסים של לילה 5. צריך את Stage11Props (לילה 4), Build Assets And People.
public static class Stage11Night5Builder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Jam", Meshes = Out + "/Meshes";
    const string Cars = Root + "/Art/Kenney/Cars", City = Root + "/Art/Kenney/CityCommercial", People = Root + "/Prefabs/People";

    static Material black, dark, steel, white, red, orange, wood, headGlow, tailGlow, glass, amber;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static GameObject Npc(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{People}/Npc_{n}.prefab");
    static GameObject New(string name, out Transform t) { var go = new GameObject("Jam_" + name); t = go.transform; return go; }
    static GameObject Done(GameObject go) => Save(go, Out);

    [MenuItem("AwakeningAccident/Stage 11/Build Night 5")]
    public static void Build()
    {
        Phase6Builder.Folder(Out);
        black = Flat("Jam_Black", new Color(0.05f, 0.05f, 0.055f), 0.3f); dark = Flat("Jam_Dark", new Color(0.13f, 0.14f, 0.16f), 0.3f); steel = Flat("Jam_Steel", new Color(0.5f, 0.52f, 0.55f), 0.6f);
        white = Flat("Jam_White", new Color(0.88f, 0.88f, 0.86f)); red = Flat("Jam_Red", new Color(0.62f, 0.06f, 0.05f), 0.5f); orange = Flat("Jam_Orange", new Color(0.9f, 0.36f, 0.05f)); wood = Flat("Jam_Wood", new Color(0.36f, 0.21f, 0.12f));
        headGlow = Glow("Jam_HeadGlow", new Color(1f, 0.93f, 0.75f), 4f); tailGlow = Glow("Jam_TailGlow", new Color(1f, 0.08f, 0.04f), 3f); amber = Glow("Jam_Amber", new Color(1f, 0.5f, 0.05f), 5f);
        glass = Clear("Jam_Glass", new Color(0.55f, 0.7f, 0.8f, 0.35f), 0f, 0.9f);

        var kit = Asset<JamKit>(Root + "/TileKits/Kit_Jam2014.asset");
        kit.road = Flat("Jam_Road", new Color(0.17f, 0.175f, 0.19f), 0.25f); kit.line = Flat("Jam_Line", new Color(0.75f, 0.76f, 0.78f));
        kit.pavement = Flat("Jam_Pavement", new Color(0.44f, 0.45f, 0.48f)); kit.curb = Flat("Jam_Curb", new Color(0.62f, 0.63f, 0.65f));
        kit.buildings = "abcdefghijklmn".Select((c, i) => Building(c, 13f + (i * 5) % 7)).ToArray();
        kit.signs = new[] { Sign("PIZZA", new Color(1f, 0.25f, 0.15f)), Sign("HOTEL", new Color(0.3f, 0.7f, 1f)), Sign("24 H", new Color(0.3f, 1f, 0.5f)), Sign("BOOKS", new Color(1f, 0.75f, 0.3f)), Sign("PHARMACY", new Color(0.4f, 1f, 0.7f)) };
        kit.lamp = Lamp(); kit.fences = new[] { Fence(), Scaffold(), Dumpster() }; kit.manhole = Manhole(); kit.bus = Bus();
        kit.bikeMark = Mark();

        // הצבעים: עותקים של חומר המכוניות עם גוון
        var tints = new (string, Color)[] { ("", Color.white), ("Blue", new Color(0.55f, 0.7f, 1f)), ("Sand", new Color(1f, 0.86f, 0.62f)), ("Grey", new Color(0.55f, 0.56f, 0.6f)) };
        kit.cars = JamGenerator.Types.Select((type, i) => new JamKit.Variants
        {
            prefabs = tints.Where((c, k) => k == 0 || type.name != "taxi" && type.name != "garbage-truck").Select(c => Car(type, c.Item1, c.Item2)).ToArray()
        }).ToArray();
        kit.truck = kit.cars[System.Array.FindIndex(JamGenerator.Types, c => c.name == "delivery")].prefabs[0];

        kit.sushiStand = Sushi(); kit.police = Police().GetComponent<PoliceCar>(); kit.officer = Officer(); kit.barrier = Barrier();
        kit.bike = Bike().GetComponent<JamBike>(); kit.goal = Goal();
        EditorUtility.SetDirty(kit);

        // ---------- Mode ----------
        var modeGo = new GameObject("Mode_Jam");
        AudioSource Source() { var s = modeGo.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }
        var so = new SerializedObject(modeGo.AddComponent<JamMode>());
        void Ref(string n, Object v) => so.FindProperty(n).objectReferenceValue = v;
        var sfx = Source();
        Ref("itemSource", sfx); Ref("source", sfx); Ref("hornsSource", Source()); Ref("kit", kit);
        so.ApplyModifiedPropertiesWithoutUndo();
        var mode = PrefabUtility.SaveAsPrefabAsset(modeGo, Root + "/Prefabs/Mode_Jam.prefab");
        Object.DestroyImmediate(modeGo);

        // ---------- פרופיל ----------
        var n5 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night5_10s.asset");
        n5.modePrefab = mode.GetComponent<NightMode>(); n5.tileKit = null; n5.levelPrefab = null;
        n5.objective = "Get the sushi for her";
        n5.moveSpeed = 3.8f; n5.sprintSpeed = 5.8f; n5.jumpHeight = 1f;
        n5.cameraDistance = 3f; n5.shoulderOffset = 0.3f; n5.fieldOfView = 62f;
        n5.lightIntensity = 1f; n5.fogDensity = 0.008f;
        n5.shadowDistance = 0f;             // JamShadow במקום ShadowFigure: תמיד מאחור
        n5.shadowClarity = 0.6f;
        EditorUtility.SetDirty(n5);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 night 5 built");
    }

    // ---------- מכוניות ----------

    // הצללית של כל מודל, נמדדה מה-mesh: (z מאחור קדימה, גובה), ביחס לאורך ולגובה. width: רוחב הגוף ביחס למודל עם המראות.
    // body עד קו החלונות, cabin מעליו; low ו-top: הרוחב של התא למטה ולמעלה
    struct Shape2 { public string name; public float height, width, belt, low, top; public float[] body, cabin; }

    static readonly Shape2[] Shapes =
    {
        new Shape2 { name = "sedan", height = 1.45f, width = 0.87f, belt = 0.62f, low = 0.72f, top = 0.62f, body = new[] { -0.50f, 0.25f, -0.47f, 0.54f, -0.28f, 0.62f, 0.22f, 0.62f, 0.45f, 0.54f, 0.50f, 0.25f }, cabin = new[] { -0.27f, 0.70f, -0.22f, 0.95f, -0.18f, 1.00f, 0.07f, 1.00f, 0.20f, 0.68f } },
        new Shape2 { name = "taxi", height = 1.55f, width = 0.87f, belt = 0.55f, low = 0.71f, top = 0.55f, body = new[] { -0.50f, 0.22f, -0.47f, 0.47f, -0.28f, 0.55f, 0.23f, 0.55f, 0.45f, 0.47f, 0.50f, 0.22f }, cabin = new[] { -0.28f, 0.61f, -0.23f, 0.83f, -0.18f, 0.88f, 0.06f, 0.88f, 0.12f, 0.83f, 0.22f, 0.60f } },
        new Shape2 { name = "hatchback-sports", height = 1.3f, width = 1f, belt = 0.74f, low = 0.83f, top = 0.73f, body = new[] { -0.50f, 0.39f, -0.43f, 0.74f, 0.20f, 0.74f, 0.45f, 0.56f, 0.50f, 0.29f }, cabin = new[] { -0.40f, 0.79f, -0.32f, 1.00f, 0.07f, 1.00f, 0.18f, 0.78f } },
        new Shape2 { name = "sedan-sports", height = 1.3f, width = 1f, belt = 0.76f, low = 0.85f, top = 0.73f, body = new[] { -0.50f, 0.29f, -0.45f, 0.76f, 0.20f, 0.76f, 0.37f, 0.68f, 0.45f, 0.56f, 0.50f, 0.29f }, cabin = new[] { -0.45f, 0.82f, -0.20f, 1.00f, 0.07f, 1.00f, 0.18f, 0.80f } },
        new Shape2 { name = "suv", height = 1.7f, width = 0.87f, belt = 0.65f, low = 0.70f, top = 0.62f, body = new[] { -0.50f, 0.65f, 0.22f, 0.65f, 0.40f, 0.61f, 0.42f, 0.60f, 0.50f, 0.33f }, cabin = new[] { -0.50f, 0.73f, -0.35f, 1.00f, 0.10f, 0.99f, 0.15f, 0.93f, 0.20f, 0.72f } },
        new Shape2 { name = "suv-luxury", height = 1.7f, width = 0.87f, belt = 0.65f, low = 0.70f, top = 0.62f, body = new[] { -0.50f, 0.63f, -0.48f, 0.65f, 0.22f, 0.65f, 0.40f, 0.61f, 0.42f, 0.59f, 0.50f, 0.25f }, cabin = new[] { -0.48f, 0.71f, -0.43f, 0.97f, -0.40f, 1.00f, 0.13f, 0.99f, 0.22f, 0.69f } },
        new Shape2 { name = "van", height = 2.1f, width = 0.87f, belt = 0.64f, low = 0.70f, top = 0.60f, body = new[] { -0.50f, 0.24f, -0.47f, 0.64f, 0.30f, 0.64f, 0.45f, 0.52f, 0.50f, 0.24f }, cabin = new[] { -0.45f, 0.76f, -0.42f, 0.92f, -0.40f, 0.96f, -0.33f, 1.00f, 0.17f, 1.00f, 0.25f, 0.94f, 0.30f, 0.69f } },
        new Shape2 { name = "delivery", height = 2.9f, width = 0.87f, belt = 0.53f, low = 0.87f, top = 0.84f, body = new[] { -0.50f, 0.26f, -0.48f, 0.53f, 0.33f, 0.53f, 0.47f, 0.43f, 0.50f, 0.20f }, cabin = new[] { -0.48f, 0.97f, -0.20f, 1.00f, 0.13f, 0.97f, 0.28f, 0.79f, 0.32f, 0.63f } },
        new Shape2 { name = "garbage-truck", height = 3f, width = 1f, belt = 0.52f, low = 1f, top = 0.9f, body = new[] { -0.50f, 0.10f, -0.43f, 0.52f, 0.42f, 0.52f, 0.45f, 0.44f, 0.50f, 0.20f }, cabin = new[] { -0.43f, 0.58f, -0.22f, 0.87f, -0.03f, 0.96f, 0.15f, 1.00f, 0.28f, 0.81f, 0.42f, 0.58f } },
        new Shape2 { name = "police", height = 1.55f, width = 0.87f, belt = 0.62f, low = 0.72f, top = 0.58f, body = new[] { -0.50f, 0.33f, -0.48f, 0.58f, -0.47f, 0.61f, 0.22f, 0.62f, 0.42f, 0.54f, 0.47f, 0.46f, 0.50f, 0.28f }, cabin = new[] { -0.27f, 0.73f, -0.23f, 0.89f, -0.20f, 0.92f, 0.08f, 0.92f, 0.12f, 0.88f, 0.20f, 0.68f } },
    };

    static Vector2[] Scale(float[] p, float length, float height) => Enumerable.Range(0, p.Length / 2).Select(i => new Vector2(p[i * 2] * length, p[i * 2 + 1] * height)).ToArray();

    // המודל במידות אמיתיות, שני Colliders קמורים על השורש (גוף ותא), פנסים דולקים
    static GameObject CarBody(string name, string prefabName, float length, bool tall, out Transform t, out Shape2 s)
    {
        s = Shapes.First(x => x.name == name);
        var go = New(prefabName, out t);
        float width = new JamParams().carWidth;
        Phase6Builder.Fit(Phase6Builder.Load(Cars, name), t, V(width / s.width, s.height, length));
        void Hull(Mesh m) { var c = go.AddComponent<MeshCollider>(); c.sharedMesh = m; c.convex = true; }
        Hull(Prism(Meshes, $"Body_{name}", Scale(s.body, length, s.height), 0f, width, width * 0.97f));
        Hull(Prism(Meshes, $"Cabin_{name}", Scale(s.cabin, length, s.height), s.belt * s.height - 0.04f, width / s.width * s.low, width / s.width * s.top));
        go.layer = Stage11LevelBuilder.EnsureLayer(tall ? "LevelWalls" : "LevelProps"); // נמוכות לא מזיזות את המצלמה
        float y = Mathf.Min(0.4f * s.height, 0.8f);
        for (int k = -1; k <= 1; k += 2)
        {
            NoShadow(Box(t, V(k * width * 0.34f, y, length * 0.487f), V(0.3f, 0.11f, 0.07f), headGlow, default, "Headlight"));
            NoShadow(Box(t, V(k * width * 0.36f, y, -length * 0.487f), V(0.24f, 0.11f, 0.07f), tailGlow, default, "Taillight"));
        }
        return go;
    }

    static GameObject Car(JamCarType type, string tint, Color c)
    {
        var go = CarBody(type.name, $"Car_{type.name}{tint}", type.length, type.tall, out var t, out _);
        if (tint != "")
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m == headGlow || m == tailGlow ? m : Tinted(m, tint, c)).ToArray();
        return Done(go);
    }

    static Material Tinted(Material source, string tint, Color c)
    {
        string path = $"{Root}/Materials/Jam_{source.name}_{tint}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(source); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Police()
    {
        const float length = 4.7f;
        var go = CarBody("police", "Police", length, false, out var t, out var s);
        var r = Glow("Jam_PoliceRed", new Color(1f, 0.05f, 0.05f), 9f); var b = Glow("Jam_PoliceBlue", new Color(0.08f, 0.25f, 1f), 10f);
        float y = s.height * 0.97f, z = length * 0.05f;
        Box(t, V(0f, y - 0.05f, z), V(1.05f, 0.06f, 0.34f), black);
        var lampR = Box(t, V(-0.28f, y + 0.05f, z), V(0.46f, 0.17f, 0.3f), r); var lampB = Box(t, V(0.28f, y + 0.05f, z), V(0.46f, 0.17f, 0.3f), b);
        var backR = Box(t, V(-0.5f, 0.85f, -length * 0.485f), V(0.2f, 0.08f, 0.07f), r); var backB = Box(t, V(0.5f, 0.85f, -length * 0.485f), V(0.2f, 0.08f, 0.07f), b);
        foreach (var l in new[] { lampR, lampB, backR, backB }) NoShadow(l);
        Text(t, "POLICE", V(0.95f, 0.66f, -0.1f), -90f, 0.26f, new Color(0.1f, 0.2f, 0.6f)); Text(t, "POLICE", V(-0.95f, 0.66f, -0.1f), 90f, 0.26f, new Color(0.1f, 0.2f, 0.6f));
        var lightR = Point(t, V(-0.5f, y + 0.6f, z), new Color(1f, 0.1f, 0.08f), 13f, 16f); var lightB = Point(t, V(0.5f, y + 0.6f, z), new Color(0.15f, 0.3f, 1f), 13f, 20f);
        var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 1f; src.maxDistance = 60f; src.rolloffMode = AudioRolloffMode.Linear;
        var so = new SerializedObject(go.AddComponent<PoliceCar>());
        List(so, "red", lampR, backR); List(so, "blue", lampB, backB);
        so.FindProperty("redLight").objectReferenceValue = lightR; so.FindProperty("blueLight").objectReferenceValue = lightB; so.FindProperty("source").objectReferenceValue = src;
        so.ApplyModifiedPropertiesWithoutUndo();
        return Done(go);
    }

    static void List(SerializedObject so, string name, params Transform[] parts)
    {
        var p = so.FindProperty(name);
        p.arraySize = parts.Length;
        for (int i = 0; i < parts.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = name == "wheels" ? parts[i] : (Object)parts[i].GetComponent<Renderer>();
    }

    // ---------- אופנוע ורוכב ----------

    static GameObject Bike()
    {
        var go = New("Motorbike", out var t);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        var hit = go.AddComponent<BoxCollider>(); hit.isTrigger = true; hit.center = V(0f, 0.9f, 0f); hit.size = V(0.7f, 1.8f, 2.05f);
        var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;

        var body = Node(t, "Body", Vector3.zero);
        var paint = Flat("Jam_BikePaint", new Color(0.8f, 0.12f, 0.04f), 0.7f);
        var tire = Torus(Meshes, "BikeTire", 0.25f, 0.06f, 28, 10); var rim = Torus(Meshes, "BikeRim", 0.17f, 0.02f, 24, 6);
        var wheels = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var w = wheels[i] = Node(body, "Wheel", V(0f, 0.31f, i == 0 ? -0.68f : 0.7f));
            Shape(w, "Tire", tire, black, default, V(0f, 0f, 90f)); Shape(w, "Rim", rim, steel, default, V(0f, 0f, 90f));
            Bar(w, V(-0.07f, 0f, 0f), V(0.07f, 0f, 0f), 0.1f, steel);
            for (int k = 0; k < 3; k++) { Vector3 d = Quaternion.Euler(k * 60f, 0f, 0f) * Vector3.up * 0.18f; Bar(w, -d, d, 0.02f, steel); }
        }
        Ball(body, V(0f, 0.82f, 0.2f), V(0.34f, 0.3f, 0.6f), paint);                                                     // מיכל
        Box(body, V(0f, 0.8f, -0.32f), V(0.26f, 0.1f, 0.62f), black, V(6f, 0f, 0f));                                     // מושב
        Box(body, V(0f, 0.88f, -0.68f), V(0.18f, 0.1f, 0.26f), paint, V(18f, 0f, 0f)); Box(body, V(0f, 0.86f, -0.82f), V(0.16f, 0.07f, 0.03f), tailGlow);
        Box(body, V(0f, 0.46f, 0.05f), V(0.28f, 0.36f, 0.44f), dark); Box(body, V(0f, 0.62f, -0.05f), V(0.2f, 0.18f, 0.7f), dark);
        Bar(body, V(0f, 0.55f, -0.1f), V(0f, 0.32f, -0.68f), 0.07f, steel);
        for (int k = -1; k <= 1; k += 2)
        {
            Bar(body, V(k * 0.1f, 0.31f, 0.7f), V(k * 0.1f, 1.0f, 0.44f), 0.045f, steel);                                // מזלג
            Bar(body, V(k * 0.02f, 1.02f, 0.44f), V(k * 0.35f, 1.04f, 0.34f), 0.035f, black);                           // כידון
            Bar(body, V(k * 0.22f, 1.04f, 0.4f), V(k * 0.3f, 1.22f, 0.42f), 0.015f, black); Ball(body, V(k * 0.31f, 1.24f, 0.42f), V(0.13f, 0.08f, 0.03f), steel);
            Bar(body, V(k * 0.08f, 0.38f, -0.12f), V(k * 0.24f, 0.38f, -0.12f), 0.03f, black);                          // רגליות
        }
        Bar(body, V(0.16f, 0.3f, 0.1f), V(0.19f, 0.42f, -0.75f), 0.09f, steel);
        Box(body, V(0f, 0.63f, 0.72f), V(0.13f, 0.03f, 0.4f), paint, V(-4f, 0f, 0f));
        Ball(body, V(0f, 0.98f, 0.52f), V(0.36f, 0.38f, 0.3f), paint);
        Ball(body, V(0f, 0.97f, 0.63f), V(0.23f, 0.23f, 0.12f), headGlow);
        Box(body, V(0f, 1.2f, 0.5f), V(0.28f, 0.22f, 0.02f), glass, V(-35f, 0f, 0f));
        // אלומה: רואים אותה גם כשהאופנוע עוד רחוק
        NoShadow(Shape(body, "Beam", Lathe(Meshes, "BikeBeam", 20, new[] { (0.1f, 0f), (0.62f, 7f) }), Clear("Jam_Beam", new Color(1f, 0.93f, 0.7f, 0.05f), 0.05f), V(0f, 0.97f, 0.68f), V(93f, 0f, 0f)));
        var spot = Node(body, "Headlight", V(0f, 0.97f, 0.7f)).gameObject.AddComponent<Light>();
        spot.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        spot.type = LightType.Spot; spot.spotAngle = 42f; spot.innerSpotAngle = 18f; spot.range = 28f; spot.intensity = 90f; spot.color = new Color(1f, 0.93f, 0.75f); spot.shadows = LightShadows.None;

        var rig = body.gameObject.AddComponent<BikeRig>();
        rig.seat = Node(body, "Seat", V(0f, 0.86f, -0.24f)); rig.crank = Node(body, "Crank", V(0f, 0.38f, -0.12f));
        rig.gripL = Node(body, "GripL", V(-0.3f, 1.05f, 0.35f)); rig.gripR = Node(body, "GripR", V(0.3f, 1.05f, 0.35f));
        rig.pedalL = Node(body, "PedalL", V(-0.18f, 0.39f, -0.12f)); rig.pedalR = Node(body, "PedalR", V(0.18f, 0.39f, -0.12f));

        var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 1f; src.minDistance = 4f; src.maxDistance = 45f; src.rolloffMode = AudioRolloffMode.Linear;
        var so = new SerializedObject(go.AddComponent<JamBike>());
        void Ref(string n, Object v) => so.FindProperty(n).objectReferenceValue = v;
        Ref("body", body); List(so, "wheels", wheels); Ref("rig", rig); Ref("riderPrefab", Rider()); Ref("headlight", spot); Ref("source", src);
        Ref("locomotion", AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Stage11AnimBuilder.ControllerPath));
        Ref("markIdle", MarkIdle); Ref("markWarn", Glow("Jam_MarkWarn", new Color(1f, 0.38f, 0.02f), 6f));
        so.ApplyModifiedPropertiesWithoutUndo();
        return Done(go);
    }

    static Material MarkIdle => Flat("Jam_MarkIdle", new Color(0.62f, 0.58f, 0.4f));

    static GameObject Rider()
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Npc("Bully3"));
        go.name = "Jam_Rider";
        var head = Bone(go, "Head");
        var hb = go.GetComponentsInChildren<Renderer>().First(r => r.name.Contains("Head")).bounds;
        float w = hb.size.x;
        void On(Vector3 offset, Vector3 size, Material m) { var b = Ball(null, hb.center + offset * w, size * w, m, "Helmet"); b.SetParent(head, true); }
        On(V(0f, 0.08f, -0.03f), V(1.45f, 1.6f, 1.6f), white);
        On(V(0f, 0.02f, 0.3f), V(1.2f, 0.62f, 1.1f), black);
        On(V(0f, 0.55f, -0.03f), V(0.4f, 0.72f, 1.45f), red);
        return Done(go);
    }

    static GameObject Mark()
    {
        var go = New("BikeMark", out var t);
        NoShadow(Shape(t, "Arrow", Chevron(Meshes, "BikeChevron", 0.95f, 1.1f, 0.38f), MarkIdle));
        return Done(go);
    }

    // ---------- בור ביוב פתוח ----------

    static GameObject Manhole()
    {
        var go = New("Manhole", out var t);
        const float r = JamGenerator.HoleRadius, size = JamKit.HoleTile;
        var plate = Shape(t, "Ground", HolePlate(Meshes, "ManholePlate", size, r), Flat("Jam_Road", new Color(0.17f, 0.175f, 0.19f), 0.25f));
        plate.gameObject.AddComponent<MeshCollider>();
        var pit = Flat("Jam_Pit", new Color(0.02f, 0.02f, 0.025f), 0f);
        var wall = Shape(t, "PitWall", Lathe(Meshes, "ManholeWall", 32, new[] { (r, 0f), (r, -3.4f) }), pit); // מלמעלה למטה: הפנים אל תוך הבור
        wall.gameObject.AddComponent<MeshCollider>();
        Cyl(t, V(0f, -3.45f, 0f), r * 2.1f, 0.05f, pit, "PitFloor");
        Shape(t, "Rim", Torus(Meshes, "ManholeRim", r + 0.045f, 0.045f, 36, 8), steel).localScale = V(1f, 0.6f, 1f);
        var yellow = Glow("Jam_HoleYellow", new Color(0.95f, 0.65f, 0.05f), 0.7f);
        for (int i = 0; i < 4; i++) NoShadow(Box(Node(t, "Paint", Vector3.zero, i * 90f), V(0f, 0.004f, size / 2f - 0.05f), V(size - 0.02f, 0.012f, 0.09f), yellow));
        // קונוס עם פנס מהבהב בפינה, והמכסה שוכב ליד
        var cone = Node(t, "Cone", V(0.53f, 0f, 0.53f));
        Box(cone, V(0f, 0.015f, 0f), V(0.28f, 0.03f, 0.28f), orange); Shape(cone, "Body", Lathe(Meshes, "Cone", 16, new[] { (0.11f, 0.03f), (0.025f, 0.52f), (0f, 0.52f) }), orange);
        Shape(cone, "Stripe", Lathe(Meshes, "ConeStripe", 16, new[] { (0.082f, 0.22f), (0.056f, 0.36f) }), white); Ball(cone, V(0f, 0.57f, 0f), Vector3.one * 0.12f, amber);
        var lid = Cyl(t, V(-0.1f, 0.01f, 1.2f), 0.98f, 0.04f, steel, "Lid"); Cyl(lid.parent, V(-0.1f, 0.052f, 1.2f), 0.8f, 0.008f, dark, "Lid"); Box(t, V(-0.1f, 0.062f, 1.2f), V(0.6f, 0.012f, 0.05f), steel); Box(t, V(-0.1f, 0.062f, 1.2f), V(0.05f, 0.012f, 0.6f), steel);

        var kill = Node(t, "Hole", V(0f, -1.9f, 0f));
        kill.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        var box = kill.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = V(1.1f, 2.4f, 1.1f);
        kill.gameObject.AddComponent<KillZone>().cause = DeathCause.Hole;
        return Done(go);
    }

    // ---------- דוכן הסושי. +Z אל הרחוב, עומק 1.5, רוחב 2.6 ----------

    static GameObject Sushi()
    {
        var go = New("SushiStand", out var t);
        var cloth = Flat("Jam_Noren", new Color(0.65f, 0.07f, 0.06f)); var lantern = Glow("Jam_Lantern", new Color(1f, 0.18f, 0.08f), 2.5f);
        var counter = Node(t, "Counter", Vector3.zero);
        Box(counter, V(0f, 0.48f, 0.42f), V(2.5f, 0.96f, 0.6f), wood); Box(counter, V(0f, 0.99f, 0.42f), V(2.6f, 0.06f, 0.68f), Flat("Jam_WoodLight", new Color(0.62f, 0.42f, 0.24f)));
        for (int i = -2; i <= 2; i++) Box(counter, V(i * 0.5f, 0.48f, 0.725f), V(0.42f, 0.7f, 0.02f), Flat("Jam_WoodDark", new Color(0.2f, 0.11f, 0.07f)));
        Solid(counter, V(0f, 0.51f, 0f), V(2.6f, 1.02f, 1.5f));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(t, V(s * 1.22f, 1.35f, 0.66f), V(0.09f, 2.7f, 0.09f), wood); Box(t, V(s * 1.22f, 1.35f, -0.62f), V(0.09f, 2.7f, 0.09f), wood);
            Ball(t, V(s * 1.0f, 1.95f, 0.82f), V(0.3f, 0.4f, 0.3f), lantern); Cyl(t, V(s * 1.0f, 2.13f, 0.82f), 0.16f, 0.04f, black); Cyl(t, V(s * 1.0f, 1.73f, 0.82f), 0.16f, 0.04f, black);
        }
        Box(t, V(0f, 2.72f, 0.05f), V(2.9f, 0.1f, 1.9f), cloth, V(8f, 0f, 0f)); Box(t, V(0f, 1.5f, -0.68f), V(2.5f, 2.4f, 0.06f), Flat("Jam_WoodDark", new Color(0.2f, 0.11f, 0.07f)));
        for (int i = 0; i < 5; i++) Box(t, V(-0.96f + i * 0.48f, 2.32f, 0.72f), V(0.45f, 0.46f, 0.02f), i % 2 == 0 ? cloth : white);
        Box(t, V(0f, 3.15f, 0.6f), V(2.4f, 0.75f, 0.12f), black);
        Text(t, "SUSHI", V(0f, 3.15f, 0.68f), 180f, 0.62f, new Color(1f, 0.85f, 0.6f));
        Person(t, Npc("Waiter"), V(0.65f, 0f, -0.25f), 0f, 1.72f, Loop("GuestIdle", "Idle"));

        // המגש: גדול מהמציאות, שיראו מה זה
        var model = Node(t, "Model", V(0f, 1.2f, 0.45f));
        Box(model, V(0f, 0f, 0f), V(0.85f, 0.05f, 0.5f), black); Box(model, V(0f, 0.035f, 0f), V(0.79f, 0.02f, 0.44f), red);
        var salmon = Flat("Jam_Salmon", new Color(1f, 0.42f, 0.2f), 0.5f); var tuna = Flat("Jam_Tuna", new Color(0.75f, 0.08f, 0.12f), 0.5f); var nori = Flat("Jam_Nori", new Color(0.04f, 0.09f, 0.05f)); var green = Flat("Jam_Wasabi", new Color(0.4f, 0.7f, 0.2f));
        for (int i = 0; i < 4; i++)
        {
            float x = -0.29f + i * 0.19f;
            Ball(model, V(x, 0.09f, 0.11f), V(0.15f, 0.11f, 0.2f), white); Ball(model, V(x, 0.14f, 0.11f), V(0.155f, 0.06f, 0.23f), i % 2 == 0 ? salmon : tuna);
            if (i % 2 == 1) Box(model, V(x, 0.115f, 0.11f), V(0.158f, 0.13f, 0.035f), nori);
            Cyl(model, V(x, 0.045f, -0.11f), 0.15f, 0.11f, nori); Cyl(model, V(x, 0.05f, -0.11f), 0.125f, 0.112f, white); Cyl(model, V(x, 0.055f, -0.11f), 0.06f, 0.113f, i % 2 == 0 ? salmon : green);
        }
        Ball(model, V(0.37f, 0.06f, 0.15f), V(0.07f, 0.06f, 0.07f), green);
        for (int k = 0; k < 2; k++) Bar(model, V(-0.36f, 0.07f, -0.215f + k * 0.03f), V(0.3f, 0.07f, -0.225f + k * 0.03f), 0.014f, wood);
        var item = Item(t, Meshes, "sushi", "the sushi", model, new Color(1f, 0.62f, 0.3f), 1.2f);
        // הטבעת וה-Trigger לפני הדלפק; המגש נשאר עליו
        item.localPosition = V(0f, 0f, 1.1f);
        model.localPosition -= V(0f, 0f, 1.1f);
        return Done(go);
    }

    // ---------- משטרה בקצה ----------

    static GameObject Officer()
    {
        var go = New("Officer", out var t);
        Person(t, Npc("Police"), Vector3.zero, 0f, 1.82f, Loop("Police_Waving", "Waving"));
        SolidCapsule(t, Vector3.zero, 0.3f, 1.8f);
        return Done(go);
    }

    static GameObject Barrier()
    {
        var go = New("Barrier", out var t);
        var blue = Flat("Jam_Blue", new Color(0.08f, 0.16f, 0.5f));
        for (int k = 0; k < 2; k++)
            for (int i = 0; i < 5; i++) Box(t, V(-0.78f + i * 0.39f, 0.6f + k * 0.45f, 0f), V(0.39f, 0.26f, 0.05f), (i + k) % 2 == 0 ? white : blue);
        for (int s = -1; s <= 1; s += 2) { Bar(t, V(s * 0.85f, 0f, -0.25f), V(s * 0.85f, 1.25f, 0f), 0.05f, steel); Bar(t, V(s * 0.85f, 0f, 0.25f), V(s * 0.85f, 1.25f, 0f), 0.05f, steel); }
        Ball(t, V(0.85f, 1.3f, 0f), Vector3.one * 0.14f, Glow("Jam_PoliceBlue", new Color(0.08f, 0.25f, 1f), 10f));
        Solid(t, V(0f, 0.62f, 0f), V(2f, 1.24f, 0.3f));
        return Done(go);
    }

    static GameObject Goal()
    {
        var go = New("Goal_Police", out var t);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        var c = go.AddComponent<SphereCollider>(); c.isTrigger = true; c.center = V(0f, 1f, 0.4f); c.radius = 1.8f;
        go.AddComponent<GoalTrigger>();
        NoShadow(Shape(t, "FloorRing", Torus(Meshes, "GoalRing", 1.3f, 0.035f, 48, 6), Glow("Jam_GoalRing", new Color(0.12f, 0.35f, 1f), 1.6f), V(0f, 0.03f, 0f)));
        return Done(go);
    }

    // ---------- רחוב ----------

    // הראשית על קו הבתים, הפנים אל +Z (ב-FBX הן אל -Z). ה-Collider: קיר אחד ארוך ב-JamStreet
    static GameObject Building(char c, float height)
    {
        var go = New("Building_" + c, out var t);
        var b = Phase6Builder.Fit(Phase6Builder.Load(City, "building-" + c), t, V(9.98f, height, 8f));
        b.localPosition = V(0f, 0f, -4f); b.localRotation = Quaternion.Euler(0f, 180f, 0f);
        return Done(go);
    }

    static GameObject Sign(string text, Color c)
    {
        var go = New("Sign_" + text.Replace(" ", ""), out var t);
        float w = 0.7f + text.Length * 0.42f;
        Box(t, V(0f, 0f, 0.1f), V(w, 0.8f, 0.14f), black);
        var glow = Glow("Jam_Sign_" + text.Replace(" ", ""), c, 3f);
        for (int s = -1; s <= 1; s += 2) { Box(t, V(0f, s * 0.38f, 0.18f), V(w, 0.04f, 0.03f), glow); Box(t, V(s * (w / 2f - 0.02f), 0f, 0.18f), V(0.04f, 0.76f, 0.03f), glow); }
        Text(t, text, V(0f, 0f, 0.19f), 180f, 0.5f, c);
        NoShadow(t);
        return Done(go);
    }

    static GameObject Lamp()
    {
        var go = New("StreetLamp", out var t);
        Cyl(t, V(0f, 0f, 0.08f), 0.12f, 6f, dark); Bar(t, V(0f, 5.8f, 0.08f), V(0f, 6.1f, 2.4f), 0.08f, dark);
        Box(t, V(0f, 6.05f, 2.5f), V(0.26f, 0.09f, 0.6f), dark); NoShadow(Box(t, V(0f, 5.995f, 2.5f), V(0.2f, 0.03f, 0.5f), headGlow));
        return Done(go);
    }

    // מחסומים לכל רוחב המדרכה: 3.8 מ' לאורך X, עומק כמו ב-JamGenerator.FenceDepth, הפנים אל +Z

    const float FenceWidth = 3.8f;

    static GameObject Fence()
    {
        var go = New("Fence", out var t);
        for (int k = 0; k < 4; k++)
            for (int i = 0; i < 6; i++) Box(t, V(-FenceWidth / 2f + (i + 0.5f) * FenceWidth / 6f, 0.4f + k * 0.45f, 0f), V(FenceWidth / 6f, 0.32f, 0.05f), (i + k) % 2 == 0 ? white : orange);
        for (int i = 0; i < 3; i++) { float x = -FenceWidth / 2f + 0.06f + i * (FenceWidth - 0.12f) / 2f; Box(t, V(x, 0.98f, -0.03f), V(0.09f, 1.96f, 0.09f), steel); Box(t, V(x, 0.08f, 0f), V(0.24f, 0.16f, 0.4f), dark); if (i != 1) Ball(t, V(x, 2.05f, 0f), Vector3.one * 0.16f, amber); }
        Solid(t, V(0f, 0.98f, 0f), V(FenceWidth, 1.96f, 0.4f));
        return Done(go);
    }

    static GameObject Scaffold()
    {
        var go = New("Scaffold", out var t);
        float w = FenceWidth, d = JamGenerator.FenceDepth(1);
        var board = Flat("Jam_Hoarding", new Color(0.16f, 0.3f, 0.42f));
        for (int s = -1; s <= 1; s += 2)
        {
            Box(t, V(0f, 1.2f, s * (d / 2f - 0.05f)), V(w, 2.4f, 0.08f), board); Box(t, V(s * (w / 2f - 0.05f), 1.2f, 0f), V(0.08f, 2.4f, d - 0.12f), board);
            Box(t, V(0f, 1.6f, s * (d / 2f + 0.002f)), V(w - 0.1f, 0.22f, 0.02f), orange);
        }
        Box(t, V(0f, 2.43f, 0f), V(w, 0.06f, d), wood); Box(t, V(0f, 4.5f, 0f), V(w, 0.06f, d - 0.3f), wood);
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z += 2) Bar(t, V(x * (w / 2f - 0.12f), 2.4f, z * (d / 2f - 0.15f)), V(x * (w / 2f - 0.12f), 6.4f, z * (d / 2f - 0.15f)), 0.06f, steel);
        for (int z = -1; z <= 1; z += 2) { foreach (float y in new[] { 3.4f, 5.5f, 6.3f }) Bar(t, V(-w / 2f, y, z * (d / 2f - 0.15f)), V(w / 2f, y, z * (d / 2f - 0.15f)), 0.05f, steel); Bar(t, V(-w / 2f + 0.12f, 2.5f, z * (d / 2f - 0.15f)), V(w / 2f - 0.12f, 6.3f, z * (d / 2f - 0.15f)), 0.04f, steel); }
        Solid(t, V(0f, 1.23f, 0f), V(w, 2.46f, d), "LevelWalls");
        return Done(go);
    }

    static GameObject Dumpster()
    {
        var go = New("Dumpster", out var t);
        float w = FenceWidth, d = JamGenerator.FenceDepth(2);
        var paint = Flat("Jam_Dumpster", new Color(0.75f, 0.52f, 0.08f)); var rubble = Flat("Jam_Rubble", new Color(0.42f, 0.38f, 0.34f));
        Box(t, V(0f, 0.85f, 0f), V(w, 1.4f, d), paint); Box(t, V(0f, 1.56f, 0f), V(w, 0.1f, d + 0.04f), dark);
        for (int i = 0; i < 6; i++) for (int s = -1; s <= 1; s += 2) Box(t, V(-w / 2f + 0.3f + i * (w - 0.6f) / 5f, 0.85f, s * d / 2f), V(0.1f, 1.3f, 0.08f), dark);
        Box(t, V(0f, 0.08f, 0f), V(w - 0.6f, 0.16f, d - 0.3f), black);
        var rng = new System.Random(4);
        for (int i = 0; i < 14; i++) Box(t, V(((float)rng.NextDouble() - 0.5f) * (w - 0.8f), 1.62f, ((float)rng.NextDouble() - 0.5f) * (d - 0.6f)), V(0.5f, 0.22f, 0.34f), i % 4 == 0 ? wood : rubble, V(rng.Next(-15, 15), rng.Next(360), rng.Next(-15, 15)));
        Solid(t, V(0f, 0.82f, 0f), V(w, 1.64f, d));
        return Done(go);
    }

    // האורך על Z, כמו המכוניות. למודל אין צבעים
    static GameObject Bus()
    {
        var go = New("Bus", out var t);
        var b = Phase6Builder.Fit(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Art/Quaternius/PublicTransport/Bus.fbx"), t, V(10.1f, 3.1f, 2.5f));
        b.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var green = Flat("Jam_BusGreen", new Color(0.1f, 0.38f, 0.26f), 0.5f); var window = Flat("Jam_BusWindow", new Color(0.06f, 0.08f, 0.1f), 0.85f);
        foreach (var r in b.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => m == null ? dark : m.name.Contains("Windows") ? window : m.name.Contains("Lights") ? headGlow : m.name.Contains("Top") ? white : m.name.Contains("Bottom") ? green : dark).ToArray();
        Solid(t, V(0f, 1.55f, 0f), V(2.5f, 3.1f, 10.1f), "LevelWalls");
        return Done(go);
    }
}
