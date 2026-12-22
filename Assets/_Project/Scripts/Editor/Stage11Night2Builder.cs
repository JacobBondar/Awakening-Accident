using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// שלב 11, לילה 2 (1983): מכשולים, רחוב, מחסן, ערכת הנתיבים, ה-Mode והגדרות הלילה. אפשר להריץ שוב.
// צריך קודם: Build Assets And People (הנערים), Build Bike, Build Night 1 (העצים).
public static class Stage11Night2Builder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Lanes";
    const string ModePath = Root + "/Prefabs/Mode_Runner.prefab";
    const string ProfilePath = Root + "/Nights/Night2_80s.asset";
    const string Racing = Root + "/Art/Kenney/Racing", Cars = Root + "/Art/Kenney/Cars", Nature = Root + "/Art/Kenney/Nature";

    [MenuItem("AwakeningAccident/Stage 11/Build Night 2")]
    public static void Build()
    {
        Phase6Builder.Folder(Out);
        int props = Stage11LevelBuilder.EnsureLayer("LevelProps");

        var white = Flat("Lane_White", new Color(0.92f, 0.9f, 0.85f));
        var red = Flat("Lane_Red", new Color(0.8f, 0.12f, 0.1f));
        var yellow = Flat("Lane_Yellow", new Color(0.98f, 0.76f, 0.12f));
        var black = Flat("Lane_Black", new Color(0.08f, 0.08f, 0.09f));
        var wood = Flat("Lane_Wood", new Color(0.52f, 0.34f, 0.2f));
        var woodDark = Flat("Lane_WoodDark", new Color(0.34f, 0.21f, 0.13f));
        var bin = Flat("Lane_Dumpster", new Color(0.13f, 0.36f, 0.3f));

        // צהוב = קופצים, אדום או גבוה = עוקפים
        var low = new[] { Hurdle("Lane_LowHurdle", yellow, black), Log("Lane_LowPlanks", wood, yellow) };
        var blocked = new[] { Wall("Lane_Wall", red, white), Crates("Lane_Crates", wood, woodDark, red), Dumpster("Lane_Dumpster", bin, black, red) };

        var cover = new[] { Van("Side_Van", props), CratePile("Side_Crates", wood, woodDark, props) };
        var fence = Fence("Side_Fence", white);
        var lamp = Lamp("Side_Lamp");
        var shed = Shed("Goal_Shed", wood, woodDark, white, red);

        // ---------- ערכה ----------
        string kitPath = Root + "/TileKits/Lane_Suburb.asset";
        var kit = AssetDatabase.LoadAssetAtPath<LaneKit>(kitPath);
        if (kit == null) { kit = ScriptableObject.CreateInstance<LaneKit>(); AssetDatabase.CreateAsset(kit, kitPath); }
        kit.roadMaterial = Material("Ground_Asphalt"); kit.lineMaterial = Material("Road_Line");
        kit.sidewalkMaterial = Material("Ground_Sidewalk"); kit.vergeMaterial = Flat("Lane_Grass", new Color(0.36f, 0.5f, 0.27f));
        kit.lampGap = 18f;
        kit.low = low; kit.blocked = blocked;
        kit.cover = cover; kit.fence = fence; kit.lamp = lamp; kit.goal = shed;
        kit.trees = new[] { "tree_default", "tree_oak", "tree_detailed", "tree_fat" }.Select(Tree).ToArray();
        kit.houses = "abcdefgh".Select(c => Prefab("building-type-" + c)).ToArray();
        EditorUtility.SetDirty(kit);

        // ---------- Mode ----------
        var root = new GameObject("Mode_Runner");
        var mode = root.AddComponent<RunnerMode>();
        var mover = root.AddComponent<LaneMover>();
        var cam = root.AddComponent<FollowCam>();
        var pack = root.AddComponent<BullyPack>();
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        var so = new SerializedObject(pack);
        Array(so.FindProperty("prefabs"), new[] { "Npc_Bully1", "Npc_Bully2", "Npc_Bully3" }.Select(n => Load<GameObject>($"{Stage11AssetsBuilder.People}/{n}.prefab")).ToArray());
        Array(so.FindProperty("frames"), new Object[] { Flat("Bully_Frame1", new Color(0.1f, 0.1f, 0.12f)), Flat("Bully_Frame2", new Color(0.12f, 0.2f, 0.5f)), Flat("Bully_Frame3", new Color(0.35f, 0.12f, 0.4f)) });
        so.FindProperty("bikePrefab").objectReferenceValue = Load<GameObject>(Root + "/Prefabs/Art/Bike.prefab");
        so.FindProperty("locomotion").objectReferenceValue = Load<RuntimeAnimatorController>(Stage11AnimBuilder.ControllerPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        so = new SerializedObject(mode);
        so.FindProperty("kit").objectReferenceValue = kit;
        so.FindProperty("mover").objectReferenceValue = mover;
        so.FindProperty("follow").objectReferenceValue = cam;
        so.FindProperty("pack").objectReferenceValue = pack;
        so.FindProperty("source").objectReferenceValue = audio;
        so.ApplyModifiedPropertiesWithoutUndo();
        var modePrefab = PrefabUtility.SaveAsPrefabAsset(root, ModePath);
        Object.DestroyImmediate(root);

        // ---------- לילה ----------
        var n = Load<NightProfile>(ProfilePath);
        n.modePrefab = modePrefab.GetComponent<NightMode>();
        n.objective = "Get away!";
        n.characterHeight = 1.35f;
        n.jumpHeight = 1f;
        n.fieldOfView = 65f;
        n.fogDensity = 0.018f;
        n.lightColor = new Color(1f, 0.86f, 0.84f);
        n.lightIntensity = 1.1f;
        n.ambient = new Color(0.5f, 0.47f, 0.54f);
        n.fogColor = new Color(0.17f, 0.14f, 0.24f);
        if (n.volumeProfile.TryGet(out ColorAdjustments look)) { look.postExposure.value = 0.15f; look.colorFilter.value = new Color(1f, 0.87f, 0.94f); }
        // במהירות הזאת חייבים לראות את השורות הבאות: פחות שוליים צבעוניים, והטשטוש מתחיל רחוק
        if (n.volumeProfile.TryGet(out ChromaticAberration ca)) ca.intensity.value = 0.2f;
        if (n.volumeProfile.TryGet(out DepthOfField dof)) { dof.gaussianStart.value = 28f; dof.gaussianEnd.value = 90f; }
        EditorUtility.SetDirty(n.volumeProfile);
        n.shadowDistance = 35f;
        n.shadowClarity = 0.15f;
        n.tileKit = null;        // Kit_BikeTrack והסכנה האדומה כבר לא בשימוש
        n.levelPrefab = null;
        EditorUtility.SetDirty(n);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 night 2 built");
    }

    // ---------- עזרים ----------

    static T Load<T>(string path) where T : Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>(path);
        if (o == null) Debug.LogError("Missing " + path);
        return o;
    }

    static Material Material(string name) => Load<Material>($"{Root}/Materials/{name}.mat");
    static GameObject Prefab(string name) => Load<GameObject>($"{Root}/Prefabs/Art/{name}.prefab");

    static Material Flat(string name, Color c)
    {
        var m = Phase6Builder.Mat(name, c);
        m.SetFloat("_Smoothness", 0.12f);
        return m;
    }

    static Material Glow() => Phase6Builder.Emissive("Lane_LampGlow", new Color(1f, 0.8f, 0.5f), 4f);

    static void Array(SerializedProperty p, Object[] values)
    {
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static void Box(Transform t, string name, float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0f, float roll = 0f) =>
        Phase6Builder.Box(t, name, new Vector3(x, y, z), new Vector3(sx, sy, sz), Quaternion.Euler(0f, yaw, roll), m);

    static GameObject Save(GameObject root)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{root.name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static LaneObstacle SaveObstacle(GameObject root, Vector3 size)
    {
        root.AddComponent<LaneObstacle>().size = size;
        return Save(root).GetComponent<LaneObstacle>();
    }

    // מתאים מודל לתיבה כשהצד הארוך שלו לאורך Z
    static Transform FitAlongZ(GameObject fbx, Transform parent, Vector3 size)
    {
        var probe = Object.Instantiate(fbx);
        var b = Phase6Builder.Bounds(probe).size;
        Object.DestroyImmediate(probe);
        if (b.z >= b.x) return Phase6Builder.Fit(fbx, parent, size);
        var t = Phase6Builder.Fit(fbx, parent, new Vector3(size.z, size.y, size.x));
        t.localRotation = Quaternion.Euler(0f, 90f, 0f);
        return t;
    }

    // פסים מתחלפים לרוחב, בלי חפיפה
    static void Stripes(Transform t, float y, float z, float width, float height, float depth, int count, Material a, Material b)
    {
        float w = width / count;
        for (int i = 0; i < count; i++) Box(t, "Stripe", -width / 2f + w * (i + 0.5f), y, z, w, height, depth, i % 2 == 0 ? a : b);
    }

    // ---------- מכשולים. ברוחב 1.7-1.9 בנתיב של 2.3 ----------

    static LaneObstacle Hurdle(string name, Material a, Material b)
    {
        var root = new GameObject(name);
        Stripes(root.transform, 0.4f, 0f, 1.9f, 0.2f, 0.07f, 7, a, b);
        foreach (float x in new[] { -0.8f, 0.8f })
        {
            Box(root.transform, "Leg", x, 0.15f, 0.06f, 0.07f, 0.3f, 0.05f, b);
            Box(root.transform, "Foot", x, 0.03f, 0f, 0.1f, 0.06f, 0.5f, b);
        }
        return SaveObstacle(root, new Vector3(1.9f, 0.5f, 0.3f));
    }

    static LaneObstacle Log(string name, Material wood, Material paint)
    {
        var root = new GameObject(name);
        for (int i = 0; i < 3; i++)
        {
            var c = Phase6Builder.Prim(PrimitiveType.Cylinder, root.transform, "Log", wood);
            c.localPosition = i < 2 ? new Vector3(0f, 0.13f, i * 0.27f - 0.135f) : new Vector3(0f, 0.36f, 0f);
            c.localRotation = Quaternion.Euler(0f, 0f, 90f);
            c.localScale = new Vector3(0.26f, 0.9f, 0.26f);
        }
        foreach (float x in new[] { -0.92f, 0.92f }) Box(root.transform, "End", x, 0.24f, 0f, 0.06f, 0.48f, 0.56f, paint); // אותו צהוב: קופצים
        return SaveObstacle(root, new Vector3(1.9f, 0.5f, 0.5f));
    }

    static LaneObstacle Wall(string name, Material a, Material b)
    {
        var root = new GameObject(name);
        for (int i = 0; i < 3; i++) Stripes(root.transform, 0.45f + i * 0.45f, 0f, 1.8f, 0.34f, 0.08f, 6, i % 2 == 0 ? a : b, i % 2 == 0 ? b : a);
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            Box(root.transform, "Post", x, 0.8f, 0.08f, 0.1f, 1.6f, 0.08f, b);
            Box(root.transform, "Foot", x, 0.04f, 0f, 0.14f, 0.08f, 0.9f, a);
        }
        return SaveObstacle(root, new Vector3(1.8f, 1.6f, 0.5f));
    }

    static void Crate(Transform t, float x, float y, float z, float s, Material wood, Material dark, float yaw)
    {
        var c = new GameObject("Crate").transform;
        c.SetParent(t, false);
        c.localPosition = new Vector3(x, y, z);
        c.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Box(c, "Core", 0f, s / 2f, 0f, s * 0.94f, s * 0.94f, s * 0.94f, wood);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f }) Box(c, "Edge", sx * s * 0.46f, s / 2f, sz * s * 0.46f, s * 0.1f, s, s * 0.1f, dark);
        foreach (float sy in new[] { 0.05f, 0.95f })
            foreach (float sz in new[] { -1f, 1f }) Box(c, "Rim", 0f, sy * s, sz * s * 0.465f, s * 0.82f, s * 0.1f, s * 0.08f, dark);
    }

    static LaneObstacle Crates(string name, Material wood, Material dark, Material red)
    {
        var root = new GameObject(name);
        Crate(root.transform, -0.43f, 0f, 0f, 0.84f, wood, dark, 0f);
        Crate(root.transform, 0.45f, 0f, 0.03f, 0.84f, wood, dark, 0f);
        Crate(root.transform, 0.02f, 0.84f, 0f, 0.8f, wood, dark, 12f);
        Box(root.transform, "Mark", 0f, 0.42f, -0.47f, 1.6f, 0.14f, 0.05f, red);
        return SaveObstacle(root, new Vector3(1.75f, 1.6f, 0.95f));
    }

    static LaneObstacle Dumpster(string name, Material body, Material dark, Material red)
    {
        var root = new GameObject(name);
        Box(root.transform, "Body", 0f, 0.72f, 0f, 1.7f, 1.1f, 0.95f, body);
        Box(root.transform, "Lid", 0f, 1.31f, 0f, 1.78f, 0.08f, 1.03f, dark);
        for (int i = 0; i < 4; i++) Box(root.transform, "Rib", -0.63f + i * 0.42f, 0.72f, -0.5f, 0.07f, 1.0f, 0.06f, dark);
        Box(root.transform, "Mark", 0f, 1.12f, -0.55f, 1.7f, 0.14f, 0.05f, red);
        foreach (float x in new[] { -0.7f, 0.7f }) Box(root.transform, "Wheel", x, 0.09f, 0f, 0.1f, 0.18f, 0.7f, dark);
        return SaveObstacle(root, new Vector3(1.78f, 1.35f, 1.1f));
    }

    // ---------- צד הדרך ----------

    static GameObject WithBox(GameObject root, Vector3 size, int layer)
    {
        var box = root.AddComponent<BoxCollider>();
        box.size = size;
        box.center = Vector3.up * size.y / 2f;
        root.layer = layer;
        return Save(root);
    }

    static GameObject Van(string name, int layer)
    {
        var root = new GameObject(name);
        var size = new Vector3(2.1f, 2.35f, 4.7f);
        FitAlongZ(Phase6Builder.Load(Cars, "van"), root.transform, size);
        return WithBox(root, size, layer);
    }

    static GameObject CratePile(string name, Material wood, Material dark, int layer)
    {
        var root = new GameObject(name);
        for (int x = 0; x < 2; x++)
            for (int z = 0; z < 2; z++)
                for (int y = 0; y < 2; y++) Crate(root.transform, -0.52f + x * 1.04f, y * 1.03f, -0.52f + z * 1.04f, 1.03f, wood, dark, 0f);
        return WithBox(root, new Vector3(2.07f, 2.06f, 2.07f), layer);
    }

    static GameObject Fence(string name, Material white)
    {
        var root = new GameObject(name); // 3 מ' של גדר קרשים לבנה לאורך Z
        for (int i = 0; i < 8; i++) Box(root.transform, "Picket", 0f, 0.5f, -1.5f + 0.375f * (i + 0.5f), 0.04f, 1f, 0.16f, white);
        foreach (float y in new[] { 0.3f, 0.75f }) Box(root.transform, "Rail", 0.045f, y, 0f, 0.05f, 0.08f, 3f, white);
        return Save(root);
    }

    // העצים של הפארק, בירוק של קיץ
    static GameObject Tree(string name)
    {
        var root = Object.Instantiate(Load<GameObject>($"{Root}/Prefabs/Park/Park_{name}.prefab"));
        root.name = "Side_" + name;
        foreach (var c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var leaf = Flat("Lane_Leaf", new Color(0.3f, 0.47f, 0.25f));
        foreach (var r in root.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.StartsWith("Park_Leaf") ? leaf : m).ToArray();
        return Save(root);
    }

    static GameObject Lamp(string name)
    {
        var root = new GameObject(name); // הזרוע לכיוון Z, אל הכביש
        var dark = Flat("Lane_LampPost", new Color(0.18f, 0.18f, 0.22f));
        var glow = Glow();
        Box(root.transform, "Post", 0f, 2.3f, 0f, 0.12f, 4.6f, 0.12f, dark);
        Box(root.transform, "Arm", 0f, 4.55f, 0.5f, 0.08f, 0.08f, 1.0f, dark);
        Box(root.transform, "Head", 0f, 4.48f, 1.05f, 0.24f, 0.1f, 0.5f, dark);
        Box(root.transform, "Glow", 0f, 4.41f, 1.05f, 0.18f, 0.05f, 0.42f, glow);
        return Save(root);
    }

    // ---------- המחסן. הדלת ב-z = 0, הפנים ל-+Z ----------

    static GameObject Shed(string name, Material wood, Material dark, Material white, Material red)
    {
        const float W = 8.4f, H = 3.4f, D = 9.5f, DoorW = 3.4f, DoorH = 2.8f;
        var root = new GameObject(name);
        var t = root.transform;
        float side = (W - DoorW) / 2f;
        foreach (float s in new[] { -1f, 1f })
        {
            Box(t, "Front", s * (DoorW + side) / 2f, H / 2f, 0f, side, H, 0.2f, wood);
            Box(t, "Frame", s * (DoorW / 2f + 0.09f), DoorH / 2f, -0.13f, 0.18f, DoorH, 0.1f, white);
            Box(t, "Side", s * (W / 2f - 0.1f), H / 2f, D / 2f + 0.1f, 0.2f, H, D, wood);
            for (int i = 0; i < 4; i++) Box(t, "Plank", s * (DoorW / 2f + 0.55f + i * 0.55f), H / 2f, -0.12f, 0.04f, H - 0.1f, 0.05f, dark);
            // גג משופע
            float slope = Mathf.Atan2(1.7f, W / 2f) * Mathf.Rad2Deg, length = Mathf.Sqrt(W * W / 4f + 1.7f * 1.7f) + 0.5f;
            Box(t, "Roof", s * (W / 4f + 0.1f), H + 0.82f, D / 2f, length, 0.14f, D + 0.9f, red, 0f, -s * slope);
        }
        Box(t, "Lintel", 0f, (H + DoorH) / 2f, 0f, DoorW, H - DoorH, 0.2f, wood);
        Box(t, "FrameTop", 0f, DoorH + 0.09f, -0.13f, DoorW + 0.36f, 0.18f, 0.1f, white);
        for (int i = 0; i < 14; i++) Box(t, "Gable", 0f, H + 0.06f + i * 0.12f, 0f, W * (1f - (i + 0.9f) / 14.2f), 0.12f, 0.18f, wood);
        Box(t, "Back", 0f, H / 2f, D + 0.1f, W, H, 0.2f, wood);
        Box(t, "Beam", 0f, H - 0.12f, D * 0.45f, W - 0.4f, 0.2f, 0.2f, dark);
        Box(t, "Floor", 0f, 0.01f, D / 2f, W - 0.4f, 0.03f, D, dark);

        var slat = Flat("Shed_Slat", new Color(0.66f, 0.64f, 0.62f));
        // דלת גלילה: שלבים אופקיים, Pivot מתחת למשקוף
        var door = new GameObject("Door").transform;
        door.SetParent(t, false);
        door.localPosition = new Vector3(0f, DoorH + 0.02f, 0.2f);
        for (int i = 0; i < 8; i++) Box(door, "Slat", 0f, -(DoorH + 0.02f) / 8f * (i + 0.5f), 0f, DoorW + 0.2f, (DoorH + 0.02f) / 8f, 0.08f, i % 2 == 0 ? white : slat);

        // Crates, שולחן עבודה
        Crate(t, -3f, 0f, 2.2f, 1f, wood, dark, 10f);
        Crate(t, -3.1f, 1f, 2.2f, 0.7f, wood, dark, -8f);
        Crate(t, 3.1f, 0f, 1.6f, 0.9f, wood, dark, -12f);
        Box(t, "Bench", 3.3f, 0.85f, 5.5f, 1.1f, 0.1f, 2.6f, dark);
        foreach (float z in new[] { 4.4f, 6.6f }) Box(t, "BenchLeg", 3.3f, 0.4f, z, 0.9f, 0.8f, 0.1f, wood);

        // אור חם: רואים את הפתח מרחוק
        var bulb = Phase6Builder.Prim(PrimitiveType.Sphere, t, "Bulb", Glow());
        bulb.localPosition = new Vector3(0f, 2.95f, 3.4f);
        bulb.localScale = Vector3.one * 0.2f;
        AddLight(t, "ShedLight", new Vector3(0f, 2.7f, 3.4f), new Color(1f, 0.78f, 0.48f), 9f, 11f);
        AddLight(t, "PorchLight", new Vector3(0f, 3.1f, -1.6f), new Color(1f, 0.82f, 0.55f), 6f, 10f);

        var goal = root.AddComponent<ShedGoal>();
        goal.stopPoint = Point(t, "Stop", new Vector3(0f, 0f, 3.6f));
        goal.cameraPoint = Point(t, "CameraPoint", new Vector3(1.35f, 1.55f, 7.1f));
        goal.cameraLook = Point(t, "CameraLook", new Vector3(-0.15f, 1f, 1.5f));
        var so = new SerializedObject(goal);
        so.FindProperty("door").objectReferenceValue = door;
        so.ApplyModifiedPropertiesWithoutUndo();
        return Save(root);
    }

    static Transform Point(Transform parent, string name, Vector3 pos)
    {
        var p = new GameObject(name).transform;
        p.SetParent(parent, false);
        p.localPosition = pos;
        return p;
    }

    static void AddLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var l = Point(parent, name, pos).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }
}
