using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// שלב 11, לילה 3 (1991): רחוב, שער, שטח כינוס, חיילים, מתגייסים ואוטובוס צבאי. אפשר להריץ שוב.
// צריך קודם: Build Assets And People, Import Phase B-C Clips.
// כל אביזר נבנה מתיבות, גלילים ושקים, ונאפה ל-Mesh אחד (Art/Generated/Night3) כדי שהשלב יישאר קל.
public static class Stage11Night3Builder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Enlist";
    const string Meshes = Root + "/Art/Generated/Night3";
    const string Kits = Root + "/TileKits";
    const string Q = Root + "/Art/Quaternius", Cars = Root + "/Art/Kenney/Cars", Nature = Root + "/Art/Kenney/Nature";
    const string ControllerPath = Root + "/Animation/Npc_Basic.controller";
    const float Cell = 2f, SandbagWall = 1.45f, SoldierHeight = 1.8f;

    static int props, walls;
    static Material sand, sandDark, olive, oliveDark, canvas, canvasDark, wood, woodDark, metal, black, white, concrete, red, yellow, blue, greenBin;
    static RuntimeAnimatorController npc;

    [MenuItem("AwakeningAccident/Stage 11/Build Night 3")]
    public static void Build()
    {
        foreach (var f in new[] { Out, Root + "/Art/Generated", Meshes }) Phase6Builder.Folder(f);
        props = Stage11LevelBuilder.EnsureLayer("LevelProps");
        walls = Stage11LevelBuilder.EnsureLayer("LevelWalls");

        sand = Flat("Army_Sand", new Color(0.72f, 0.62f, 0.43f)); sandDark = Flat("Army_SandDark", new Color(0.6f, 0.5f, 0.34f));
        olive = Flat("Army_Olive", new Color(0.35f, 0.38f, 0.21f)); oliveDark = Flat("Army_OliveDark", new Color(0.23f, 0.25f, 0.14f));
        canvas = Flat("Army_Canvas", new Color(0.47f, 0.47f, 0.31f)); canvasDark = Flat("Army_CanvasDark", new Color(0.11f, 0.11f, 0.08f));
        wood = Flat("Army_Wood", new Color(0.55f, 0.4f, 0.25f)); woodDark = Flat("Army_WoodDark", new Color(0.38f, 0.27f, 0.17f));
        metal = Flat("Army_Metal", new Color(0.5f, 0.52f, 0.53f)); black = Flat("Army_Black", new Color(0.07f, 0.07f, 0.08f));
        white = Flat("Army_White", new Color(0.9f, 0.89f, 0.84f)); concrete = Flat("Army_Concrete", new Color(0.66f, 0.65f, 0.61f));
        red = Flat("Army_Red", new Color(0.72f, 0.16f, 0.12f)); yellow = Flat("Army_Yellow", new Color(0.92f, 0.72f, 0.16f));
        blue = Flat("Army_FlagBlue", new Color(0.1f, 0.28f, 0.62f)); greenBin = Flat("Army_BinGreen", new Color(0.16f, 0.38f, 0.26f));
        var dirt = Flat("Ground_ArmyDirt", new Color(0.62f, 0.53f, 0.39f));
        var dirtPath = Flat("Ground_ArmyGate", new Color(0.55f, 0.52f, 0.46f));
        var lawn = Flat("Ground_StreetYard", new Color(0.4f, 0.48f, 0.3f));

        npc = Controller();

        // ---------- קירות. כולם 2 מ' לאורך X, ונמוכים: הצל מציץ מעליהם ----------
        var sandWall = SandWall("Enlist_SandbagWall", Cell, 6);
        var hoarding = Hoarding("Enlist_Hoarding");
        var gateWall = GateWall("Enlist_GateWall");

        // ---------- מכשולים, עד 1.75 מ' בתוך משבצת של 2 ----------
        var crates = Crates("Enlist_Crates");
        var duffels = Duffels("Enlist_Duffels");
        var nest = SandWall("Enlist_SandbagNest", 1.7f, 4);
        var barrels = Barrels("Enlist_Barrels");
        var pup = Tent("Enlist_PupTent", 1.55f, 1.7f, 1.25f, 0f, true);
        var guard = Guard("Enlist_Guard", "Npc_SoldierM", false);
        var guardF = Guard("Enlist_GuardF", "Npc_SoldierF", true);

        var booth = PhoneBooth("Enlist_PhoneBooth");
        var bins = Bins("Enlist_Bins");
        var works = RoadWorks("Enlist_RoadWorks");
        var planter = Planter("Enlist_Planter");

        // ---------- שוליים ----------
        var streetFence = StreetFence("Enlist_StreetFence");
        var baseFence = BaseFence("Enlist_BaseFence");
        var lamp = Lamp("Enlist_Lamp");
        var cars = new[] { Car("Enlist_CarSedan", "sedan", 1.45f, 4.1f), Car("Enlist_CarVan", "van", 1.9f, 4.2f), Car("Enlist_CarTaxi", "taxi", 1.5f, 4.1f), Car("Enlist_CarSuv", "suv", 1.6f, 4.1f) };
        var tents = new[] { Tent("Enlist_TentBig", 4.6f, 6f, 3f, 1.5f, false), Tent("Enlist_TentWide", 5.2f, 5f, 3.2f, 1.7f, false) };
        var truck = Truck("Enlist_Truck");
        var flag = Flagpole("Enlist_Flag");
        var post = GatePost("Enlist_GatePost");
        var beam = GateBeam("Enlist_GateBeam");
        var sign = GateSign("Enlist_GateSign");
        var pebble = Decor("Enlist_Pebble", "rock_smallA", new Vector3(0.24f, 0.1f, 0.2f));
        var tuft = Decor("Enlist_Tuft", "grass", new Vector3(0.35f, 0.22f, 0.35f));

        // ---------- אנשים ----------
        var recruits = new[]
        {
            RecruitPrefab("Enlist_Recruit1", "ModularMen/Casual2", 1.72f, blue, ("LightBrown", new Color(0.62f, 0.26f, 0.2f)), ("LightBlue", new Color(0.25f, 0.32f, 0.45f))),
            RecruitPrefab("Enlist_Recruit2", "ModularWomen/Casual", 1.62f, red, ("Orange", new Color(0.2f, 0.42f, 0.42f)), ("White", new Color(0.86f, 0.84f, 0.78f)), ("Hair_Brown", new Color(0.24f, 0.15f, 0.09f)), ("Hair_Blond", new Color(0.24f, 0.15f, 0.09f)), ("Brown", new Color(0.18f, 0.11f, 0.07f)), ("Grey", new Color(0.3f, 0.3f, 0.32f))),
            RecruitPrefab("Enlist_Recruit3", "ModularMen/Casual", 1.76f, olive, ("Purple", new Color(0.85f, 0.8f, 0.7f)), ("LightBlue", new Color(0.22f, 0.24f, 0.3f))),
        };
        var patrols = new[] { Patrol("Enlist_PatrolOne", 1, "Npc_SoldierM"), Patrol("Enlist_PatrolPair", 2, "Npc_SoldierM", "Npc_SoldierF") };
        var busGoal = Bus("Goal_ArmyBus", recruits);

        // ---------- ערכות ----------
        var pit = Load<Material>(Root + "/Materials/Pit_Dark.mat");
        var asphalt = Load<Material>(Root + "/Materials/Ground_Asphalt.mat");
        var pavement = Load<Material>(Root + "/Materials/Ground_Sidewalk.mat");
        var army = Kit("Kit_Army", dirt, new[] { crates, duffels, nest, barrels, pup, crates, duffels, nest, barrels, pup, guard, guardF }, sandWall, pit);
        army.goalPrefab = busGoal; army.hazardPrefab = null;    // הסיורים נבנים ב-EnlistYard
        army.decor = new[] { pebble, pebble, tuft }; army.decorPerCell = 0.6f;
        var gate = Kit("Kit_ArmyGate", dirtPath, new[] { crates, barrels, nest }, gateWall, pit);
        var street = Kit("Kit_EnlistStreet", asphalt, new[] { works, works, bins, crates }, hoarding, pit);
        var sidewalk = Kit("Kit_EnlistSidewalk", pavement, new[] { booth, bins, planter, planter }, hoarding, pit);
        var streetEdge = Kit("Kit_EnlistStreetEdge", pavement, new GameObject[0], null, pit);
        var baseEdge = Kit("Kit_ArmyEdge", dirt, new GameObject[0], null, pit);

        string path = Kits + "/Enlist.asset";
        var kit = AssetDatabase.LoadAssetAtPath<EnlistKit>(path);
        if (kit == null) { kit = ScriptableObject.CreateInstance<EnlistKit>(); AssetDatabase.CreateAsset(kit, path); }
        kit.street = street; kit.sidewalk = sidewalk; kit.gate = gate; kit.streetEdge = streetEdge; kit.baseEdge = baseEdge;
        kit.patrols = patrols; kit.guard = guard; kit.recruits = recruits;
        kit.streetFence = streetFence; kit.cars = cars; kit.streetProps = new[] { bins, lamp, lamp, planter };
        kit.houses = "abcdefgh".Select(c => Load<GameObject>($"{Root}/Prefabs/Art/building-type-{c}.prefab")).ToArray();
        kit.roadLine = Load<Material>(Root + "/Materials/Road_Line.mat"); kit.streetOutside = lawn;
        kit.baseFence = baseFence; kit.yardProps = new[] { crates, duffels, duffels, nest, barrels, guard, guardF };
        kit.tents = tents; kit.truck = truck; kit.flag = flag;
        kit.trees = new[] { "tree_default", "tree_oak", "tree_detailed", "tree_fat" }.Select(t => Load<GameObject>($"{Root}/Prefabs/Lanes/Side_{t}.prefab")).ToArray();
        kit.baseOutside = dirt;
        kit.gatePost = post; kit.gateBeam = beam; kit.gateSign = sign;
        EditorUtility.SetDirty(kit);

        // ---------- Mode ----------
        var root = new GameObject("Mode_Enlist");
        var mode = root.AddComponent<EnlistMode>();
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        var so = new SerializedObject(mode);
        so.FindProperty("kit").objectReferenceValue = kit;
        so.FindProperty("source").objectReferenceValue = audio;
        so.FindProperty("rule").intValue = (int)OpenRule.AllDangersBlocked;
        var p = so.FindProperty("open");
        p.FindPropertyRelative("width").intValue = 10; p.FindPropertyRelative("length").intValue = 48;
        p.FindPropertyRelative("obstacleRate").floatValue = 0.16f;
        p.FindPropertyRelative("pois").intValue = 0; p.FindPropertyRelative("holes").intValue = 3;
        p.FindPropertyRelative("patrols").intValue = 6; p.FindPropertyRelative("wallRows").intValue = 6;
        p.FindPropertyRelative("minPath").intValue = 52; p.FindPropertyRelative("maxAttempts").intValue = 500;
        so.ApplyModifiedPropertiesWithoutUndo();
        var modePrefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Mode_Enlist.prefab");
        Object.DestroyImmediate(root);

        // ---------- לילה ----------
        var n = Load<NightProfile>(Root + "/Nights/Night3_90s.asset");
        n.modePrefab = modePrefab.GetComponent<NightMode>();
        n.objective = "Catch the bus to the induction centre";
        n.tileKit = army; n.levelPrefab = null;          // Kit_School כבר לא בשימוש
        n.shirtMaterial = BlueShirt(); // אזרח בין חיילים בזית
        n.moveSpeed = 4f; n.sprintSpeed = 6.5f; n.jumpHeight = 1f;
        n.lightColor = new Color(1f, 0.93f, 0.78f); n.lightIntensity = 1.45f;
        n.fogColor = new Color(0.76f, 0.86f, 0.82f); n.fogDensity = 0.011f; // הגוון הירקרק של 1991, בבוקר בהיר
        n.ambient = new Color(0.56f, 0.6f, 0.58f);
        // בוקר: בהיר יותר, ופחות סטיית צבע כדי שהשלטים ייקראו
        var vol = n.volumeProfile;
        if (vol.TryGet(out ColorAdjustments grade)) { grade.postExposure.Override(0.35f); grade.saturation.Override(4f); }
        if (vol.TryGet(out ChromaticAberration ca)) ca.intensity.Override(0.1f);
        if (vol.TryGet(out Vignette vig)) vig.intensity.Override(0.22f);
        if (vol.TryGet(out DepthOfField dof)) { dof.gaussianStart.Override(28f); dof.gaussianEnd.Override(85f); }
        foreach (var c in vol.components) EditorUtility.SetDirty(c);
        EditorUtility.SetDirty(vol);
        n.shadowDistance = 12f; n.shadowClarity = 0.3f;
        EditorUtility.SetDirty(n);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 night 3 built");
    }

    // ---------- עזרים ----------

    static T Load<T>(string path) where T : Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>(path);
        if (o == null) Debug.LogError("Missing " + path);
        return o;
    }

    static Material Flat(string name, Color c)
    {
        var m = Phase6Builder.Mat(name, c);
        m.SetFloat("_Smoothness", 0.08f);
        return m;
    }

    static TileKit Kit(string name, Material ground, GameObject[] blockers, GameObject wall, Material pit)
    {
        string path = $"{Kits}/{name}.asset";
        var k = AssetDatabase.LoadAssetAtPath<TileKit>(path);
        if (k == null) { k = ScriptableObject.CreateInstance<TileKit>(); AssetDatabase.CreateAsset(k, path); }
        k.cellSize = Cell; k.groundMaterial = ground; k.blockers = blockers; k.wallPrefab = wall; k.pitMaterial = pit;
        k.borderPrefabs = null; k.decor = null; k.ceilingMaterial = null;
        EditorUtility.SetDirty(k);
        return k;
    }

    // אותה חולצה (מרקם וקפלים) של Hero_Shirt_Olive, בתכלת
    static Material BlueShirt()
    {
        const string path = Root + "/Materials/Hero_Shirt_Blue.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Load<Material>(Root + "/Materials/Hero_Shirt_Olive.mat")); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(Load<Material>(Root + "/Materials/Hero_Shirt_Olive.mat"));
        m.SetColor("_BaseColor", new Color(0.45f, 0.62f, 0.8f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // מצבים לפי שם, נכנסים מהקוד. Salute חוזר לבד ל-Idle
    static AnimatorController Controller()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var sm = c.layers[0].stateMachine;
        AnimatorState State(string name, string clip)
        {
            var st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            if (st == null) st = sm.AddState(name);
            st.motion = Stage11AnimBuilder.Clip(clip);
            foreach (var t in st.transitions) st.RemoveTransition(t);
            return st;
        }
        var idle = State("Idle", "Idle");
        State("Walk", "Walking"); State("Run", "Running"); State("Clap", "Clapping");
        var back = State("Salute", "Salute").AddTransition(idle);
        back.hasExitTime = true; back.exitTime = 0.92f; back.hasFixedDuration = true; back.duration = 0.25f;
        sm.defaultState = idle;
        EditorUtility.SetDirty(c);
        return c;
    }

    static void Box(Transform t, float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0f, float roll = 0f, float pitch = 0f) =>
        Phase6Builder.Box(t, "Box", new Vector3(x, y, z), new Vector3(sx, sy, sz), Quaternion.Euler(pitch, yaw, roll), m);

    // גליל: axis = לאורך איזה ציר
    static void Cylinder(Transform t, Vector3 pos, float radius, float length, Vector3 axis, Material m)
    {
        var c = Phase6Builder.Prim(PrimitiveType.Cylinder, t, "Cylinder", m);
        c.localPosition = pos;
        c.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
        c.localScale = new Vector3(radius * 2f, length / 2f, radius * 2f);
    }

    static GameObject Save(GameObject root)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{root.name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // אופה, מוסיף תיבת התנגשות ושומר
    static GameObject Prop(GameObject root, Vector3 size, Vector3 center, int layer)
    {
        Bake(root);
        var box = root.AddComponent<BoxCollider>();
        box.size = size; box.center = center;
        root.layer = layer;
        return Save(root);
    }

    static GameObject Prop(GameObject root, Vector3 size) => Prop(root, size, Vector3.up * size.y / 2f, props);

    // מאחד את כל הפרימיטיביים שמתחת ל-root ל-Mesh אחד, Submesh לכל חומר. מדלג על מודלים מיובאים, דמויות וטקסט
    static void Bake(GameObject root)
    {
        var parts = root.GetComponentsInChildren<MeshFilter>()
            .Where(f => f.sharedMesh != null && f.sharedMesh.isReadable && f.TryGetComponent(out MeshRenderer _) && !(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f.sharedMesh)) is ModelImporter)
                && f.GetComponentInParent<Animator>() == null && f.GetComponent<TMPro.TMP_Text>() == null).ToList();
        if (parts.Count == 0) return;
        var mats = parts.Select(f => f.GetComponent<MeshRenderer>().sharedMaterial).Distinct().ToArray();
        var toRoot = root.transform.worldToLocalMatrix;
        var groups = mats.Select(m =>
        {
            var g = new Mesh();
            g.CombineMeshes(parts.Where(f => f.GetComponent<MeshRenderer>().sharedMaterial == m)
                .Select(f => new CombineInstance { mesh = f.sharedMesh, transform = toRoot * f.transform.localToWorldMatrix }).ToArray(), true, true);
            return g;
        }).ToArray();
        // כותבים לתוך הנכס הקיים: אותו GUID בהרצה חוזרת. CopySerialized השאיר את הצורה הישנה בזיכרון
        string path = $"{Meshes}/{root.name}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh { name = root.name }; AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear();
        mesh.CombineMeshes(groups.Select(g => new CombineInstance { mesh = g, transform = Matrix4x4.identity }).ToArray(), false, false);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);

        foreach (var g in groups) Object.DestroyImmediate(g);
        foreach (var f in parts) if (f != null) Object.DestroyImmediate(f.gameObject);
        // המחזיקים שהתרוקנו
        foreach (var e in root.GetComponentsInChildren<Transform>().Reverse())
            if (e != root.transform && e.childCount == 0 && e.GetComponents<Component>().Length == 1) Object.DestroyImmediate(e.gameObject);
        var baked = new GameObject("Baked");
        baked.transform.SetParent(root.transform, false);
        baked.AddComponent<MeshFilter>().sharedMesh = mesh;
        baked.AddComponent<MeshRenderer>().sharedMaterials = mats;
    }

    static void Part(Transform parent, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material m)
    {
        var go = new GameObject("Part");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    // ---------- שק: תיבה מנופחת בגודל 1 ----------

    static Mesh bag;

    static Mesh Bag()
    {
        if (bag != null) return bag;
        const int U = 10, V = 6;
        const float E = 0.55f; // 1 = אליפסואיד, 0 = תיבה
        float P(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), E);
        var verts = new List<Vector3>(); var tris = new List<int>(); var uv = new List<Vector2>();
        for (int j = 0; j <= V; j++)
            for (int i = 0; i <= U; i++)
            {
                float lat = Mathf.PI * (j / (float)V - 0.5f), lon = 2f * Mathf.PI * i / U;
                verts.Add(new Vector3(P(Mathf.Cos(lat)) * P(Mathf.Cos(lon)), P(Mathf.Sin(lat)), P(Mathf.Cos(lat)) * P(Mathf.Sin(lon))) * 0.5f);
                uv.Add(new Vector2(i / (float)U, j / (float)V));
            }
        for (int j = 0; j < V; j++)
            for (int i = 0; i < U; i++)
            {
                int a = j * (U + 1) + i, b = a + 1, c = a + U + 1, d = c + 1;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        bag = new Mesh { name = "Bag" };
        bag.SetVertices(verts); bag.SetUVs(0, uv); bag.SetTriangles(tris, 0);
        bag.RecalculateNormals();
        return bag;
    }

    // ---------- קירות ----------

    // שורות שקים מוסטות זו מזו. התיבה בדיוק ברוחב הקטע
    static GameObject SandWall(string name, float width, int rows)
    {
        var root = new GameObject(name);
        var rng = new System.Random(name.Length * 31 + rows);
        float height = rows * (SandbagWall / 6f), h = height / rows;
        int n = Mathf.RoundToInt(width / 0.5f);
        float w = width / n;
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < n + r % 2; i++)
            {
                bool odd = r % 2 == 1, edge = odd && (i == 0 || i == n); // בשורה מוסטת: חצי שק בכל קצה
                float x = odd ? (i == 0 ? w * 0.25f : i == n ? width - w * 0.25f : i * w) : (i + 0.5f) * w;
                float depth = Mathf.Lerp(0.62f, 0.44f, rows > 1 ? r / (rows - 1f) : 0f);
                Part(root.transform, Bag(), new Vector3(x - width / 2f, (r + 0.5f) * h, ((float)rng.NextDouble() - 0.5f) * 0.04f),
                    Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 5f, 0f), new Vector3(edge ? w * 0.52f : w * 1.02f, h * 1.12f, depth), rng.Next(3) == 0 ? sandDark : sand);
            }
        return Prop(root, new Vector3(width, height, 0.56f));
    }

    // גדר עץ של אתר עבודות, עם פס אדום-לבן
    static GameObject Hoarding(string name)
    {
        var root = new GameObject(name);
        for (int i = 0; i < 5; i++) Box(root.transform, -0.8f + i * 0.4f, 0.75f, 0f, 0.385f, 1.3f, 0.06f, i % 2 == 0 ? wood : woodDark);
        for (int i = 0; i < 6; i++) Box(root.transform, -Cell / 2f + Cell / 6f * (i + 0.5f), 1.38f, -0.02f, Cell / 6f, 0.17f, 0.14f, i % 2 == 0 ? red : white);
        foreach (float x in new[] { -0.7f, 0.7f })
        {
            Box(root.transform, x, 0.7f, 0.09f, 0.09f, 1.4f, 0.1f, woodDark);
            Box(root.transform, x, 0.05f, 0.05f, 0.24f, 0.1f, 0.46f, concrete);
        }
        return Prop(root, new Vector3(Cell, 1.465f, 0.3f));
    }

    // חומת הבסיס: בטון, פס צבע ומדף עליון
    static GameObject GateWall(string name)
    {
        var root = new GameObject(name);
        Box(root.transform, 0f, 0.74f, 0f, Cell, 1.48f, 0.3f, concrete);
        Box(root.transform, 0f, 1.54f, 0f, Cell, 0.12f, 0.42f, white);
        Box(root.transform, 0f, 1.0f, -0.16f, Cell, 0.22f, 0.03f, olive);
        Box(root.transform, 0f, 0.1f, 0f, Cell, 0.2f, 0.38f, oliveDark);
        return Prop(root, new Vector3(Cell, 1.6f, 0.42f));
    }

    // ---------- מכשולים ----------

    static void Crate(Transform t, float x, float y, float z, float sx, float sy, float sz, Material a, Material b, float yaw)
    {
        var c = new GameObject("Crate").transform;
        c.SetParent(t, false);
        c.localPosition = new Vector3(x, y, z); c.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Box(c, 0f, sy / 2f, 0f, sx * 0.95f, sy * 0.95f, sz * 0.95f, a);
        foreach (float px in new[] { -1f, 1f })
            foreach (float pz in new[] { -1f, 1f }) Box(c, px * (sx / 2f - 0.04f), sy / 2f, pz * (sz / 2f - 0.04f), 0.08f, sy, 0.08f, b);
        foreach (float py in new[] { 0.05f, sy - 0.05f })
            foreach (float pz in new[] { -1f, 1f }) Box(c, 0f, py, pz * (sz / 2f - 0.03f), sx - 0.17f, 0.09f, 0.055f, b);
    }

    static GameObject Crates(string name)
    {
        var root = new GameObject(name);
        Crate(root.transform, -0.4f, 0f, 0.05f, 0.8f, 0.62f, 1.1f, olive, oliveDark, 0f);
        Crate(root.transform, 0.42f, 0f, 0f, 0.78f, 0.62f, 1.05f, olive, oliveDark, 0f);
        Crate(root.transform, 0.02f, 0.62f, 0.04f, 1.1f, 0.58f, 0.8f, wood, woodDark, 6f);
        Box(root.transform, 0f, 0.36f, -0.55f, 0.34f, 0.16f, 0.03f, yellow);
        return Prop(root, new Vector3(1.62f, 1.2f, 1.14f));
    }

    static void Duffel(Transform t, Vector3 pos, float yaw, float size, Material m, float pitch = 0f)
    {
        var d = new GameObject("Duffel").transform;
        d.SetParent(t, false);
        d.localPosition = pos; d.localRotation = Quaternion.Euler(pitch, yaw, 0f); d.localScale = Vector3.one * size;
        Part(d, Bag(), Vector3.zero, Quaternion.identity, new Vector3(0.38f, 0.38f, 0.95f), m);
        foreach (float z in new[] { -0.2f, 0.2f }) Part(d, Bag(), new Vector3(0f, 0f, z), Quaternion.identity, new Vector3(0.405f, 0.405f, 0.06f), black);
        Box(d, 0f, 0.215f, 0f, 0.05f, 0.05f, 0.42f, black);
    }

    static GameObject Duffels(string name)
    {
        var root = new GameObject(name);
        Duffel(root.transform, new Vector3(-0.48f, 0.19f, 0f), 4f, 1f, olive);
        Duffel(root.transform, new Vector3(-0.03f, 0.19f, 0.1f), -6f, 1f, oliveDark);
        Duffel(root.transform, new Vector3(0.45f, 0.19f, -0.04f), 8f, 1f, olive);
        Duffel(root.transform, new Vector3(-0.24f, 0.51f, 0.04f), 12f, 1f, canvas);
        Duffel(root.transform, new Vector3(0.24f, 0.51f, 0f), -10f, 0.95f, blue);
        Duffel(root.transform, new Vector3(0f, 0.82f, 0.02f), 80f, 0.95f, olive);
        return Prop(root, new Vector3(1.45f, 0.95f, 1.1f));
    }

    static GameObject Barrels(string name)
    {
        var root = new GameObject(name);
        foreach (var (x, z, m) in new[] { (-0.42f, 0.3f, olive), (0.36f, 0.34f, oliveDark), (-0.02f, -0.36f, olive) })
        {
            Cylinder(root.transform, new Vector3(x, 0.47f, z), 0.34f, 0.94f, Vector3.up, m);
            foreach (float y in new[] { 0.04f, 0.33f, 0.63f, 0.92f }) Cylinder(root.transform, new Vector3(x, y, z), 0.365f, 0.05f, Vector3.up, black);
        }
        Box(root.transform, 0.56f, 0.24f, -0.42f, 0.2f, 0.46f, 0.34f, olive); // ג'ריקן
        Box(root.transform, 0.56f, 0.5f, -0.42f, 0.06f, 0.06f, 0.22f, black);
        return Prop(root, new Vector3(1.52f, 0.96f, 1.42f));
    }

    // אוהל: רכס לאורך Z, הפתח ל-+Z. wall = גובה הדפנות הישרות (0 = אוהל סיירים)
    static GameObject Tent(string name, float width, float length, float height, float wall, bool small)
    {
        var root = new GameObject(name);
        float x = width / 2f, z = length / 2f;
        Vector3 V(float px, float py, float pz) => new Vector3(px, py, pz);
        var faces = new List<Vector3[]>();
        if (wall > 0f)
        {
            faces.Add(new[] { V(-x, 0, -z), V(-x, 0, z), V(-x, wall, z), V(-x, wall, -z) });
            faces.Add(new[] { V(x, 0, z), V(x, 0, -z), V(x, wall, -z), V(x, wall, z) });
            faces.Add(new[] { V(x, 0, -z), V(-x, 0, -z), V(-x, wall, -z), V(x, wall, -z) });
            faces.Add(new[] { V(-x, 0, z), V(x, 0, z), V(x, wall, z), V(-x, wall, z) });
        }
        faces.Add(new[] { V(-x, wall, z), V(x, wall, z), V(0, height, z) });
        faces.Add(new[] { V(x, wall, -z), V(-x, wall, -z), V(0, height, -z) });
        Part(root.transform, Shape(faces, new Vector3(0f, height * 0.4f, 0f)), Vector3.zero, Quaternion.identity, Vector3.one, canvas);

        // הגג: שני לוחות שבולטים מעט, ולכן אין פאות חופפות
        float rise = height - wall, slope = Mathf.Atan2(rise, x) * Mathf.Rad2Deg, side = Mathf.Sqrt(rise * rise + x * x), over = small ? 0.02f : 0.3f;
        foreach (float s in new[] { -1f, 1f })
        {
            var dir = new Vector3(s * x, -rise, 0f).normalized;
            var normal = new Vector3(s * rise, x, 0f).normalized;
            Vector3 mid = new Vector3(0f, height, 0f) + dir * (side + over) / 2f + normal * 0.02f;
            Box(root.transform, mid.x, mid.y, 0f, side + over, 0.05f, length + (small ? 0.06f : 0.4f), olive, 0f, -s * slope);
        }
        // הפתח: כהה, ושני יריעות פתוחות בצדדים
        float dw = small ? 0.5f : 1.5f, dh = small ? 0.75f : 2.05f;
        var door = small
            ? new List<Vector3[]> { new[] { V(-dw / 2f, 0.02f, 0), V(dw / 2f, 0.02f, 0), V(0, dh, 0) } }
            : new List<Vector3[]> { new[] { V(-dw / 2f, 0.02f, 0), V(dw / 2f, 0.02f, 0), V(dw / 2f, dh, 0), V(-dw / 2f, dh, 0) } };
        Part(root.transform, Shape(door, new Vector3(0f, 0.3f, -1f)), new Vector3(0f, 0f, z + 0.015f), Quaternion.identity, Vector3.one, canvasDark);
        if (!small)
        {
            foreach (float s in new[] { -1f, 1f }) Box(root.transform, s * (dw / 2f + 0.12f), dh / 2f, z + 0.06f, 0.24f, dh, 0.08f, canvas);
            foreach (float s in new[] { -1f, 1f }) Cylinder(root.transform, new Vector3(s * (x + 0.3f), wall / 2f, z + 0.2f), 0.04f, wall, Vector3.up, woodDark);
        }
        return Prop(root, small ? new Vector3(width * 0.8f, height, length) : new Vector3(width, height, length));
    }

    // פאות שטוחות. הכיוון נקבע מ-inside: כל פאה פונה ממנו והלאה
    static Mesh Shape(List<Vector3[]> faces, Vector3 inside)
    {
        var verts = new List<Vector3>(); var tris = new List<int>();
        foreach (var f in faces)
        {
            bool flip = Vector3.Dot(Vector3.Cross(f[1] - f[0], f[2] - f[0]), f[0] - inside) < 0f;
            int at = verts.Count;
            verts.AddRange(flip ? f.Reverse() : f);
            for (int i = 1; i < f.Length - 1; i++) tris.AddRange(new[] { at, at + i, at + i + 1 });
        }
        var m = new Mesh();
        m.SetVertices(verts); m.SetUVs(0, verts.Select(v => new Vector2(v.x + v.z, v.y)).ToList()); m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    static GameObject PhoneBooth(string name)
    {
        var root = new GameObject(name);
        Box(root.transform, 0f, 0.06f, 0f, 1.0f, 0.12f, 1.0f, concrete);
        Box(root.transform, 0f, 2.2f, 0f, 1.04f, 0.24f, 1.04f, yellow);
        foreach (float x in new[] { -0.44f, 0.44f })
            foreach (float z in new[] { -0.44f, 0.44f }) Box(root.transform, x, 1.1f, z, 0.08f, 2f, 0.08f, metal);
        Box(root.transform, 0f, 1.1f, 0.44f, 0.8f, 1.96f, 0.04f, blue);
        foreach (float x in new[] { -0.44f, 0.44f }) Box(root.transform, x, 0.5f, 0f, 0.04f, 0.76f, 0.8f, blue);
        Box(root.transform, 0f, 1.3f, 0.32f, 0.34f, 0.5f, 0.2f, black);
        Box(root.transform, -0.12f, 1.32f, 0.2f, 0.07f, 0.3f, 0.06f, red);
        return Prop(root, new Vector3(1.04f, 2.32f, 1.04f));
    }

    static GameObject Bins(string name)
    {
        var root = new GameObject(name);
        foreach (float x in new[] { -0.4f, 0.4f })
        {
            Box(root.transform, x, 0.56f, 0f, 0.68f, 0.96f, 0.76f, greenBin);
            Box(root.transform, x, 1.08f, 0f, 0.74f, 0.08f, 0.84f, black);
            Cylinder(root.transform, new Vector3(x, 0.1f, 0.34f), 0.1f, 0.6f, Vector3.right, black);
        }
        Part(root.transform, Bag(), new Vector3(0.1f, 0.24f, -0.58f), Quaternion.Euler(0f, 20f, 0f), new Vector3(0.55f, 0.48f, 0.42f), black);
        return Prop(root, new Vector3(1.54f, 1.12f, 1.2f), new Vector3(0f, 0.56f, -0.18f), props);
    }

    // עבודות בכביש: מחסום, ערמת חול ושני קונוסים
    static GameObject RoadWorks(string name)
    {
        var root = new GameObject(name);
        for (int r = 0; r < 2; r++)
            for (int i = 0; i < 6; i++) Box(root.transform, -0.7f + i * 0.28f, 0.55f + r * 0.36f, -0.5f, 0.28f, 0.22f, 0.05f, (i + r) % 2 == 0 ? red : white);
        foreach (float x in new[] { -0.7f, 0.7f }) { Box(root.transform, x, 0.52f, -0.46f, 0.07f, 1.04f, 0.05f, metal); Box(root.transform, x, 0.03f, -0.46f, 0.1f, 0.06f, 0.5f, metal); }
        Mound(root.transform, new Vector3(0.05f, 0f, 0.25f), 0.78f, 0.85f, sandDark);
        Mound(root.transform, new Vector3(-0.3f, 0f, 0.42f), 0.5f, 0.5f, sand);
        Cylinder(root.transform, new Vector3(0.12f, 0.95f, 0.2f), 0.025f, 1.0f, new Vector3(0.25f, 1f, -0.1f), wood); // את חפירה
        Box(root.transform, 0.27f, 1.46f, 0.14f, 0.2f, 0.05f, 0.05f, black, 0f, -14f);
        var cone = Phase6Builder.Fit(Phase6Builder.Load(Cars, "cone"), root.transform, new Vector3(0.36f, 0.6f, 0.36f));
        cone.localPosition = new Vector3(-0.62f, 0f, -0.2f);
        return Prop(root, new Vector3(1.7f, 1.02f, 1.5f), new Vector3(0f, 0.51f, 0.03f), props);
    }

    // ערמת עפר: חרוט עם צלעות לא סדירות
    static void Mound(Transform t, Vector3 pos, float radius, float height, Material m)
    {
        const int N = 9;
        var faces = new List<Vector3[]>();
        var rng = new System.Random(Mathf.RoundToInt(radius * 100f));
        Vector3[] low = new Vector3[N], mid = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            var d = Quaternion.Euler(0f, i * 360f / N, 0f) * Vector3.forward;
            low[i] = d * radius * (0.9f + (float)rng.NextDouble() * 0.12f);
            mid[i] = d * radius * (0.45f + (float)rng.NextDouble() * 0.12f) + Vector3.up * height * (0.6f + (float)rng.NextDouble() * 0.1f);
        }
        for (int i = 0; i < N; i++)
        {
            int j = (i + 1) % N;
            faces.Add(new[] { low[i], low[j], mid[j] }); faces.Add(new[] { low[i], mid[j], mid[i] });
            faces.Add(new[] { mid[i], mid[j], Vector3.up * height });
        }
        Part(t, Shape(faces, Vector3.up * height * 0.2f), pos, Quaternion.identity, Vector3.one, m);
    }

    static GameObject Planter(string name)
    {
        var root = new GameObject(name);
        Box(root.transform, 0f, 0.28f, 0f, 1.5f, 0.56f, 1.1f, concrete);
        Box(root.transform, 0f, 0.55f, 0f, 1.34f, 0.06f, 0.94f, woodDark);
        foreach (float x in new[] { -0.36f, 0.36f })
        {
            var b = Phase6Builder.Fit(Phase6Builder.Load(Nature, "plant_bushDetailed"), root.transform, new Vector3(0.8f, 0.7f, 0.85f));
            b.localPosition = new Vector3(x, 0.52f, 0f);
            Paint(b, Load<Material>(Root + "/Materials/Park_Leaf.mat"));
        }
        return Prop(root, new Vector3(1.5f, 1.2f, 1.1f));
    }

    // ---------- שוליים ----------

    static GameObject StreetFence(string name)
    {
        var root = new GameObject(name); // גדר חצר: בסיס אבן ולוחות לבנים
        Box(root.transform, 0f, 0.25f, 0f, Cell, 0.5f, 0.12f, concrete);
        for (int i = 0; i < 6; i++) Box(root.transform, -0.835f + i * 0.334f, 0.85f, 0f, 0.2f, 0.72f, 0.04f, white);
        Box(root.transform, 0f, 1.05f, 0.035f, Cell, 0.07f, 0.03f, white);
        return Prop(root, new Vector3(Cell, 1.21f, 0.1f));
    }

    static GameObject BaseFence(string name)
    {
        var root = new GameObject(name); // עמוד ברזל וחוטי תיל: רואים דרכו את האוהלים
        Cylinder(root.transform, new Vector3(-Cell / 2f, 1.2f, 0f), 0.05f, 2.4f, Vector3.up, oliveDark);
        Box(root.transform, -Cell / 2f, 2.5f, 0.12f, 0.06f, 0.4f, 0.06f, oliveDark, 0f, 0f, 40f);
        for (int i = 0; i < 7; i++) Box(root.transform, 0f, 0.3f + i * 0.33f, 0f, Cell, 0.018f, 0.018f, metal);
        foreach (float x in new[] { -0.5f, 0f, 0.5f }) Box(root.transform, x, 1.29f, 0f, 0.014f, 2f, 0.014f, metal);
        for (int i = 0; i < 5; i++) Box(root.transform, -0.8f + i * 0.4f, 2.62f, 0.2f, 0.24f, 0.02f, 0.02f, metal, 0f, i % 2 == 0 ? 35f : -35f);
        Box(root.transform, 0f, 2.62f, 0.2f, Cell, 0.02f, 0.02f, metal);
        return Prop(root, new Vector3(Cell, 2.4f, 0.1f));
    }

    static GameObject Lamp(string name)
    {
        var root = new GameObject(name); // הזרוע ל-+Z, אל הכביש
        Cylinder(root.transform, new Vector3(0f, 2.4f, -0.5f), 0.07f, 4.8f, Vector3.up, metal);
        Box(root.transform, 0f, 4.75f, 0.1f, 0.08f, 0.08f, 1.2f, metal);
        Box(root.transform, 0f, 4.7f, 0.7f, 0.26f, 0.1f, 0.5f, black);
        return Prop(root, new Vector3(0.2f, 4.8f, 0.2f), new Vector3(0f, 2.4f, -0.5f), props);
    }

    static GameObject Car(string name, string model, float height, float length)
    {
        var root = new GameObject(name);
        var fbx = Phase6Builder.Load(Cars, model);
        var size = new Vector3(1.65f, height, length);
        var probe = Object.Instantiate(fbx);
        var b = Phase6Builder.Bounds(probe).size;
        Object.DestroyImmediate(probe);
        if (b.z >= b.x) Phase6Builder.Fit(fbx, root.transform, size);
        else Phase6Builder.Fit(fbx, root.transform, new Vector3(length, height, 1.65f)).localRotation = Quaternion.Euler(0f, 90f, 0f);
        return Prop(root, size);
    }

    static void Wheel(Transform t, float x, float y, float z, float r, float width)
    {
        Cylinder(t, new Vector3(x, y, z), r, width, Vector3.right, black);
        Cylinder(t, new Vector3(x, y, z), r * 0.5f, width + 0.03f, Vector3.right, metal);
    }

    // משאית צבאית, החזית ל-+Z
    static GameObject Truck(string name)
    {
        var root = new GameObject(name); var t = root.transform;
        Box(t, 0f, 0.95f, 0f, 2.1f, 0.25f, 6f, black);
        Box(t, 0f, 1.75f, 1.75f, 2.2f, 1.4f, 1.3f, olive);
        Box(t, 0f, 1.45f, 2.75f, 1.9f, 0.8f, 0.8f, olive);
        Box(t, 0f, 2.05f, 2.42f, 1.9f, 0.55f, 0.06f, black);
        foreach (float x in new[] { -1.11f, 1.11f }) Box(t, x, 2.05f, 1.85f, 0.03f, 0.5f, 0.7f, black);
        Box(t, 0f, 1.35f, 3.17f, 1.2f, 0.45f, 0.05f, black);
        foreach (float x in new[] { -0.78f, 0.78f }) Box(t, x, 1.35f, 3.17f, 0.24f, 0.24f, 0.06f, white);
        Box(t, 0f, 1.4f, -1.05f, 2.3f, 0.7f, 3.9f, oliveDark);
        Box(t, 0f, 2.15f, -1.05f, 2.24f, 0.9f, 3.8f, canvas);
        foreach (float s in new[] { -1f, 1f }) Box(t, s * 0.57f, 2.66f, -1.05f, 1.2f, 0.16f, 3.9f, canvas, 0f, -s * 8f);
        Box(t, 0f, 2.1f, -2.97f, 1.7f, 0.9f, 0.05f, canvasDark);
        foreach (float x in new[] { -0.95f, 0.95f })
            foreach (float z in new[] { 2.4f, -1.1f, -2.2f }) Wheel(t, x, 0.55f, z, 0.55f, 0.36f);
        return Prop(root, new Vector3(2.3f, 2.9f, 6.2f), new Vector3(0f, 1.45f, 0.1f), props);
    }

    // דגל ישראל על תורן
    static GameObject Flagpole(string name)
    {
        var root = new GameObject(name); var t = root.transform;
        Box(t, 0f, 0.15f, 0f, 0.7f, 0.3f, 0.7f, white);
        Cylinder(t, new Vector3(0f, 3.6f, 0f), 0.05f, 7.2f, Vector3.up, metal);
        const float W = 2.2f, H = 1.5f, Y = 6.3f;
        float cx = W / 2f + 0.06f;
        Box(t, cx, Y, 0f, W, H, 0.03f, white);
        foreach (float s in new[] { -1f, 1f }) Box(t, cx, Y + s * 0.52f, 0f, W, 0.22f, 0.04f, blue);
        const float R = 0.3f; // המגן: שני משולשים, שלוש צלעות לכל אחד
        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f; var mid = Quaternion.Euler(0f, 0f, a) * Vector3.up * R * 0.5f;
            Box(t, cx + mid.x, Y + mid.y, 0f, R * 1.78f, 0.045f, 0.04f + k * 0.002f, blue, 0f, a);
        }
        return Prop(root, new Vector3(0.7f, 0.3f, 0.7f));
    }

    static GameObject GatePost(string name)
    {
        var root = new GameObject(name);
        Box(root.transform, 0f, 1.7f, 0f, 0.4f, 3.4f, 0.5f, concrete);
        Box(root.transform, 0f, 3.46f, 0f, 0.52f, 0.12f, 0.62f, white);
        for (int i = 0; i < 3; i++) Box(root.transform, 0f, 0.35f + i * 0.5f, 0f, 0.43f, 0.24f, 0.53f, i % 2 == 0 ? red : white);
        return Prop(root, new Vector3(0.42f, 3.5f, 0.52f));
    }

    static GameObject GateBeam(string name)
    {
        var root = new GameObject(name); // מטר אחד לאורך X, נמתח לרוחב הפתח. בלי Collider: גבוה מהשחקן
        foreach (float y in new[] { 3.3f, 3.95f }) Box(root.transform, 0f, y, 0f, 1f, 0.1f, 0.12f, oliveDark);
        Bake(root);
        return Save(root);
    }

    static GameObject GateSign(string name)
    {
        var root = new GameObject(name);
        Box(root.transform, 0f, 3.62f, 0f, 3.5f, 0.62f, 0.08f, olive);
        Bake(root);
        Text(root.transform, "ARMY ASSEMBLY AREA", new Vector3(0f, 3.62f, -0.05f), new Vector2(3.4f, 0.55f), 2.9f, new Color(0.95f, 0.93f, 0.85f), 0f);
        return Save(root);
    }

    // קוראים אותו כשמסתכלים לכיוון +Z שלו
    static void Text(Transform parent, string text, Vector3 pos, Vector2 size, float fontSize, Color color, float yaw)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TMPro.TextMeshPro>();
        t.text = text; t.fontSize = fontSize; t.color = color; t.alignment = TMPro.TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = size;
        t.rectTransform.localPosition = pos;
        t.rectTransform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // מודלי הטבע של Kenney מגיעים בטורקיז ואפרסק
    static void Paint(Transform t, Material m)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray();
    }

    static GameObject Decor(string name, string model, Vector3 size)
    {
        var root = new GameObject(name);
        Paint(Phase6Builder.Fit(Phase6Builder.Load(Nature, model), root.transform, size), model.StartsWith("rock") ? concrete : canvas);
        foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return Save(root);
    }

    // ---------- אנשים ----------

    // דמות בגובה נתון, הרגליים על הקרקע, פונה ל-+Z, עם הבקר Npc_Basic
    static GameObject Body(GameObject source, Transform parent, float height, Vector3 pos)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        go.transform.position = Vector3.zero;
        var b = Phase6Builder.Bounds(go);
        go.transform.localScale *= height / Mathf.Max(0.001f, b.size.y);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.identity;
        if (!go.TryGetComponent(out Animator anim)) anim = go.GetComponentInChildren<Animator>();
        anim.runtimeAnimatorController = npc;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        return go;
    }

    static GameObject Soldier(string prefab) => Load<GameObject>($"{Stage11AssetsBuilder.People}/{prefab}.prefab");

    static GameObject Guard(string name, string soldier, bool withBag)
    {
        var root = new GameObject(name);
        if (withBag) { Duffel(root.transform, new Vector3(0.62f, 0.19f, 0.1f), 15f, 0.95f, olive); Bake(root); }
        Body(Soldier(soldier), root.transform, SoldierHeight, Vector3.zero);
        var col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.32f; col.height = SoldierHeight; col.center = Vector3.up * SoldierHeight / 2f;
        root.layer = props;
        root.AddComponent<SoldierGuard>();
        return Save(root);
    }

    static GameObject Patrol(string name, int count, params string[] soldiers)
    {
        var root = new GameObject(name);
        for (int i = 0; i < count; i++) Body(Soldier(soldiers[i]), root.transform, SoldierHeight, new Vector3((i - (count - 1) / 2f) * 0.84f, 0f, 0f));
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(count == 1 ? 0.7f : 1.5f, 1.8f, 0.7f); box.center = Vector3.up * 0.9f;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        var so = new SerializedObject(root.AddComponent<SoldierPatrol>());
        so.FindProperty("radius").floatValue = count == 1 ? 0.95f : 1.25f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return Save(root);
    }

    static GameObject RecruitPrefab(string name, string fbx, float height, Material duffel, params (string mat, Color c)[] colors)
    {
        var root = new GameObject(name);
        var body = Body(Load<GameObject>($"{Q}/{fbx}.fbx"), root.transform, height, Vector3.zero);
        foreach (var r in body.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null) continue;
                string mat = ms[i].name;
                foreach (var (m, c) in colors) if (m == mat) ms[i] = Flat($"{name}_{m}", c);
                if (mat == "Skin") ms[i] = Flat("People_Recruit_Skin", new Color(0.86f, 0.66f, 0.53f));
            }
            r.sharedMaterials = ms;
        }
        // קיטבג על הגב, זקוף, מחובר לעצם החזה. נאפה בנפרד כי הוא זז עם הגוף
        var chest = body.GetComponentsInChildren<Transform>().First(t => t.name == "Chest");
        var pack = new GameObject(name + "_Bag");
        Duffel(pack.transform, Vector3.zero, 0f, 0.78f, duffel, 90f);
        Bake(pack);
        pack.transform.position = new Vector3(0f, chest.position.y - 0.02f, chest.position.z - 0.26f);
        pack.transform.SetParent(chest, true);
        root.AddComponent<Recruit>();
        return Save(root);
    }

    // ---------- האוטובוס ----------

    // הדלת ב-x = 0. ‏OpenLevelBuilder מסובב את היעד ב-180, ולכן +Z המקומי הוא הצד של השחקן,
    // וחזית האוטובוס ב--X המקומי: בעולם היא פונה ל-+X והדלת בצד ימין שלו, כמו שצריך.
    static GameObject Bus(string name, GameObject[] recruits)
    {
        const float L = 8.6f, H = 3.2f, W = 2.6f, FaceZ = -1.2f, CenterX = 1.7f;
        float cz = FaceZ - W / 2f;
        var root = new GameObject(name); var t = root.transform;
        var trigger = root.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true; trigger.radius = 1.15f; trigger.height = 2.8f; trigger.center = new Vector3(0f, 1f, -0.25f);
        root.AddComponent<GoalTrigger>();

        var body = new GameObject("Body").transform;
        body.SetParent(t, false);
        body.localPosition = new Vector3(CenterX, 0f, cz);
        var model = Phase6Builder.Fit(Load<GameObject>(Q + "/PublicTransport/Bus.fbx"), body, new Vector3(L, H, W));
        var rs = model.GetComponentsInChildren<Renderer>();
        var glass = Flat("Bus_Glass", new Color(0.13f, 0.18f, 0.2f)); glass.SetFloat("_Smoothness", 0.7f);
        var colors = new Dictionary<string, Material> { ["Top"] = white, ["Bottom"] = olive, ["Windows"] = glass, ["Details"] = oliveDark, ["Bumper"] = black, ["Lights"] = yellow, ["Material"] = black };
        foreach (var r in rs)
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && colors.TryGetValue(ms[i].name, out var m)) ms[i] = m;
            r.sharedMaterials = ms;
        }
        // איפה החזית: הצד של הגלגלים הקדמיים. מסובבים כך שתהיה ב--X
        var front = rs.FirstOrDefault(r => r.name.Contains("Front"));
        if (front == null) Debug.LogError("Bus.fbx: no FrontWheels");
        else if (front.bounds.center.x > Phase6Builder.Bounds(model.gameObject).center.x) model.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // הדלת פתוחה ומוארת, שתי כנפיים, מדרגה ושלט יעד. בקואורדינטות של Body
        var glow = Phase6Builder.Emissive("Bus_DoorGlow", new Color(0.95f, 0.62f, 0.3f), 0.55f);
        var parts = new GameObject("Goal_ArmyBus_Parts").transform;
        parts.SetParent(body, false);
        float dx = -CenterX, face = W / 2f;
        Box(parts, dx, 1.5f, face + 0.015f, 1.0f, 2.2f, 0.05f, glow);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(parts, dx + s * 0.55f, 1.5f, face + 0.03f, 0.1f, 2.32f, 0.1f, black);
            Box(parts, dx + s * 0.62f, 1.5f, face + 0.26f, 0.05f, 2.15f, 0.42f, glass);
        }
        Box(parts, dx, 2.65f, face + 0.03f, 1.2f, 0.1f, 0.1f, black);
        Box(parts, dx, 0.38f, face + 0.1f, 0.96f, 0.08f, 0.36f, black);
        Box(parts, dx, 0.6f, face + 0.05f, 0.96f, 0.08f, 0.2f, metal);
        Box(parts, 1.6f, H - 0.3f, face + 0.05f, 3.6f, 0.46f, 0.08f, black);
        Bake(parts.gameObject);
        Text(body, "INDUCTION CENTRE", new Vector3(1.6f, H - 0.3f, face + 0.1f), new Vector2(3.5f, 0.42f), 2.7f, new Color(1f, 0.72f, 0.2f), 180f);

        // מהבהבים בצד שהשחקן רואה, ופנסים שמהבהבים עם הצופר
        var amber = Phase6Builder.Emissive("Bus_Blinker", new Color(1f, 0.5f, 0.08f), 3f);
        var beam = Phase6Builder.Emissive("Bus_Headlight", new Color(1f, 0.96f, 0.82f), 4f);
        Renderer Light(string n, float x, float y, float z, Vector3 size, Material m)
        {
            var l = Phase6Builder.Prim(PrimitiveType.Cube, body, n, m);
            l.localPosition = new Vector3(x, y, z); l.localScale = size;
            return l.GetComponent<Renderer>();
        }
        var blinkers = new[]
        {
            Light("Blinker", -L / 2f + 0.55f, 0.95f, face + 0.03f, new Vector3(0.26f, 0.16f, 0.06f), amber),
            Light("Blinker", L / 2f - 0.2f, 0.95f, face + 0.03f, new Vector3(0.26f, 0.16f, 0.06f), amber),
            Light("Blinker", L / 2f - 0.2f, H - 0.12f, face + 0.03f, new Vector3(0.24f, 0.12f, 0.06f), amber),
        };
        var heads = new[]
        {
            Light("Headlight", -L / 2f - 0.03f, 0.85f, face - 0.4f, new Vector3(0.08f, 0.26f, 0.34f), beam),
            Light("Headlight", -L / 2f - 0.03f, 0.85f, -face + 0.4f, new Vector3(0.08f, 0.26f, 0.34f), beam),
            Light("HeadlightSide", -L / 2f + 0.2f, 0.7f, face + 0.03f, new Vector3(0.2f, 0.2f, 0.06f), beam),
        };

        var hull = new GameObject("Hull") { layer = walls };
        hull.transform.SetParent(t, false);
        var box = hull.AddComponent<BoxCollider>();
        box.size = new Vector3(L, H, W); box.center = new Vector3(CenterX, H / 2f, cz);

        var lamp = new GameObject("DoorLight").AddComponent<Light>();
        lamp.transform.SetParent(t, false);
        lamp.transform.localPosition = new Vector3(0f, 2.2f, FaceZ + 0.8f);
        lamp.type = LightType.Point; lamp.color = new Color(1f, 0.82f, 0.55f); lamp.intensity = 3f; lamp.range = 6f; lamp.shadows = LightShadows.None;

        // אגזוז מאחור
        var smoke = Flat("Bus_Smoke", new Color(0.62f, 0.62f, 0.6f));
        var puffs = new Transform[5];
        for (int i = 0; i < puffs.Length; i++)
        {
            puffs[i] = Phase6Builder.Prim(PrimitiveType.Sphere, t, "Puff", smoke);
            puffs[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puffs[i].localScale = Vector3.zero;
        }

        // התור ליד הדלת, והסמל שמאיץ בהם במחיאות כפיים
        var queue = new Recruit[3];
        for (int i = 0; i < queue.Length; i++)
        {
            var r = (GameObject)PrefabUtility.InstantiatePrefab(recruits[i]);
            r.transform.SetParent(t, false);
            r.transform.localPosition = new Vector3(1.15f + i * 0.72f, 0f, -0.72f);
            r.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); // אל הדלת
            queue[i] = r.GetComponent<Recruit>();
        }
        var sergeant = Body(Soldier("Npc_SoldierM"), t, SoldierHeight, new Vector3(-1.35f, 0f, -0.65f));
        sergeant.name = "Sergeant";
        sergeant.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        sergeant.AddComponent<StartState>().state = "Clap";

        Transform Point(string n, Vector3 pos) { var p = new GameObject(n).transform; p.SetParent(t, false); p.localPosition = pos; return p; }
        AudioSource Source(string n)
        {
            var a = Point(n, new Vector3(-CenterX, 1f, cz)).gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 6f; a.maxDistance = 70f; a.rolloffMode = AudioRolloffMode.Linear;
            return a;
        }
        var so = new SerializedObject(root.AddComponent<ArmyBus>());
        so.FindProperty("body").objectReferenceValue = body;
        so.FindProperty("doorFront").objectReferenceValue = Point("DoorFront", new Vector3(0f, 0f, FaceZ + 0.45f));
        so.FindProperty("doorInside").objectReferenceValue = Point("DoorInside", new Vector3(0f, 0.65f, FaceZ - 1.1f));
        so.FindProperty("engine").objectReferenceValue = Source("Engine");
        so.FindProperty("horn").objectReferenceValue = Source("Horn");
        so.FindProperty("puffFrom").vector3Value = new Vector3(CenterX + L / 2f + 0.1f, 0.4f, FaceZ - 0.3f);
        Array(so.FindProperty("queue"), queue);
        Array(so.FindProperty("blinkers"), blinkers);
        Array(so.FindProperty("headlights"), heads);
        Array(so.FindProperty("puffs"), puffs);
        so.ApplyModifiedPropertiesWithoutUndo();
        return Save(root);
    }

    static void Array(SerializedProperty p, Object[] values)
    {
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
