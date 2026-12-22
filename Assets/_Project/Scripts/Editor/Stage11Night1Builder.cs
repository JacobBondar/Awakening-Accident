using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// שלב 11, לילה 1 (1977, הפארק): התינוק (מודל וקליפים משלנו, Docs/tools/baby.py), עכביש, ליצן, מתקני פארק, הורים, ערכה ופרופיל.
// אפשר להריץ שוב. נוגע רק בנכסים של לילה 1.
public static class Stage11Night1Builder
{
    const string Root = "Assets/_Project";
    const string Baby = Root + "/Art/Baby";
    const string Out = Root + "/Prefabs/Park";
    const string Nature = Root + "/Art/Kenney/Nature", Furniture = Root + "/Art/Kenney/Furniture";

    static int props;
    static Material leaf, leafDark, grass, bark, stone, wood, metal, red, dirt, lampGlow, cloth, cloth2, dark;

    [MenuItem("AwakeningAccident/Stage 11/Build Night 1")]
    public static void Build()
    {
        props = Stage11LevelBuilder.EnsureLayer("LevelProps");
        Phase6Builder.Folder(Out);
        wood = Flat("Park_Wood", new Color(0.3f, 0.2f, 0.12f)); metal = Flat("Park_Metal", new Color(0.35f, 0.36f, 0.36f)); red = Flat("Park_RedPaint", new Color(0.5f, 0.13f, 0.08f));
        dirt = Flat("Park_Dirt", new Color(0.33f, 0.28f, 0.2f)); cloth = Flat("Park_Cloth", new Color(0.6f, 0.16f, 0.13f)); cloth2 = Flat("Park_Cloth2", new Color(0.8f, 0.76f, 0.66f)); dark = Flat("Park_Dark", new Color(0.06f, 0.06f, 0.07f));
        lampGlow = Phase6Builder.Emissive("Park_LampGlow", new Color(1f, 0.78f, 0.45f), 4f);

        // הצבעים של Kenney (טורקיז ואפרסק) לא מתאימים לזיכרון ישן: ירוק זית, חום ואפור
        leaf = Flat("Park_Leaf", new Color(0.25f, 0.29f, 0.11f)); leafDark = Flat("Park_LeafDark", new Color(0.13f, 0.17f, 0.08f)); grass = Flat("Park_Grass", new Color(0.31f, 0.34f, 0.14f));
        bark = Flat("Park_Bark", new Color(0.23f, 0.16f, 0.11f)); stone = Flat("Park_Stone", new Color(0.36f, 0.33f, 0.29f));

        var hero = Hero(out var babyCtrl);
        var spider = Spider();
        var clown = Clown();
        var lamp = Lamp();
        var stroller = Stroller();
        var goal = Parents();

        // ---------- הערכה ----------
        var kitPath = Root + "/TileKits/Kit_Park1977.asset";
        var kit = AssetDatabase.LoadAssetAtPath<TileKit>(kitPath);
        if (kit == null) { kit = ScriptableObject.CreateInstance<TileKit>(); AssetDatabase.CreateAsset(kit, kitPath); }
        var old = AssetDatabase.LoadAssetAtPath<TileKit>(Root + "/TileKits/Kit_Park.asset");
        kit.cellSize = 2f;
        kit.groundMaterial = old.groundMaterial; kit.pitMaterial = old.pitMaterial;
        var trees = old.blockers.Where(b => b.name.StartsWith("tree")).Select(Tree).ToArray();
        var bushA = Bush("Park_BushA", 1); var bushB = Bush("Park_BushB", 2); var bushC = Bush("Park_BushC", 3);
        kit.blockers = trees.Concat(trees).Concat(new[] { bushA, bushB, bushC, bushA, bushB, Bench(), Log(), Rock(), Swing(), Slide(), Seesaw() }).ToArray();
        kit.borderPrefabs = new[] { Border("Park_Border1", 1), Border("Park_Border2", 2), Border("Park_Border3", 3) };
        kit.decor = new[] { "grass", "grass_large", "grass_leafs", "grass", "grass_large", "grass_leafs", "mushroom_redGroup", "plant_flatShort", "plant_flatShort" }.Select(Tuft).ToArray();
        kit.decorPerCell = 2.5f;
        kit.goalPrefab = goal; kit.hazardPrefab = null;
        EditorUtility.SetDirty(kit);

        // ---------- Mode ----------
        var modeGo = new GameObject("Mode_Crawl");
        var src = modeGo.AddComponent<AudioSource>(); src.playOnAwake = false;
        var so = new SerializedObject(modeGo.AddComponent<CrawlMode>());
        var op = so.FindProperty("open");
        void I(string n, int v) => op.FindPropertyRelative(n).intValue = v;
        I("width", 12); I("length", 20); I("pois", 8); I("minPoiDistance", 3); I("holes", 4); I("patrols", 0); I("wallRows", 0); I("minPath", 25); I("maxAttempts", 500);
        op.FindPropertyRelative("obstacleRate").floatValue = 0.22f;
        so.FindProperty("rule").intValue = (int)OpenRule.AnyOneSpotBlocked;
        void Ref(string n, Object v) => so.FindProperty(n).objectReferenceValue = v;
        Ref("babyController", babyCtrl); Ref("source", src); Ref("spiderPrefab", spider.GetComponent<SpiderBrain>()); Ref("clownPrefab", clown);
        Ref("clownController", AssetDatabase.LoadAssetAtPath<AnimatorController>(Stage11AnimBuilder.ControllerPath)); Ref("lampPrefab", lamp); Ref("pathMaterial", dirt); Ref("startProp", stroller);
        so.ApplyModifiedPropertiesWithoutUndo();
        var mode = Save(modeGo, Root + "/Prefabs/Mode_Crawl.prefab");

        // ---------- פרופיל ----------
        var n1 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night1_70s.asset");
        n1.modePrefab = mode.GetComponent<NightMode>(); n1.objective = "Find your parents"; n1.tileKit = kit;
        n1.characterPrefab = hero; n1.shirtMaterial = null; n1.characterHeight = 0.85f;
        n1.moveSpeed = 0.85f; n1.sprintSpeed = 1.45f; n1.jumpHeight = 0f; n1.rotationSpeed = 0.8f;
        n1.cameraDistance = 1.9f; n1.shoulderOffset = 0.2f; n1.fieldOfView = 58f;
        n1.fogDensity = 0.045f; n1.fogColor = new Color(0.16f, 0.105f, 0.065f);
        n1.lightIntensity = 0.65f; n1.lightColor = new Color(1f, 0.74f, 0.5f); n1.ambient = new Color(0.27f, 0.225f, 0.19f, 1f);
        n1.shadowDistance = 10f; n1.shadowClarity = 0f;
        EditorUtility.SetDirty(n1);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 night 1 built");
    }

    // ---------- התינוק ----------

    static GameObject Hero(out AnimatorController ctrl)
    {
        string path = Baby + "/Baby.fbx";
        var bi = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!bi.isReadable) { bi.isReadable = true; bi.SaveAndReimport(); } // לבדיקות המגע עם הקרקע
        Stage11AssetsBuilder.HumanModel(path, Stage11AssetsBuilder.Map);
        ImportClips();
        var crawl = Clip("BabyCrawl"); var idle = Clip("BabyIdle"); var cry = Clip("BabyCry"); var fall = Clip("BabyFall");

        var cp = Root + "/Animation/Baby.controller";
        ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(cp);
        // אותם פרמטרים כמו PlayerLocomotion, כדי ש-ThirdPersonController ו-NightManager יעבדו בלי תנאים
        foreach (var (n, t) in new[] { ("Speed", AnimatorControllerParameterType.Float), ("Grounded", AnimatorControllerParameterType.Bool), ("Airborne", AnimatorControllerParameterType.Bool), ("Riding", AnimatorControllerParameterType.Bool), ("JumpTime", AnimatorControllerParameterType.Float) })
            if (ctrl.parameters.All(p => p.name != n)) ctrl.AddParameter(n, t);
        var layers = ctrl.layers; layers[0].iKPass = true; ctrl.layers = layers;
        var sm = ctrl.layers[0].stateMachine;
        foreach (var s in sm.states) sm.RemoveState(s.state);
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(cp).OfType<BlendTree>().ToArray()) Object.DestroyImmediate(o, true);
        var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree);
        tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f); tree.AddChild(crawl, 0.3f); tree.AddChild(crawl, 0.85f); tree.AddChild(crawl, 1.45f);
        var ch = tree.children; ch[1].timeScale = 1f; ch[2].timeScale = 1.7f; ch[3].timeScale = 2.5f; tree.children = ch;
        sm.defaultState = loco;
        sm.AddState("Agony").motion = cry;
        sm.AddState("Death").motion = fall;
        EditorUtility.SetDirty(ctrl);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.name = "Hero_Crawler";
        var colors = new (string, Color, float)[] { ("Baby_Skin", new Color(0.87f, 0.65f, 0.55f), 0.3f), ("Baby_Shirt", new Color(0.3f, 0.56f, 0.8f), 0.1f), ("Baby_Diaper", new Color(1f, 1f, 1f), 0.1f),
            ("Baby_Hair", new Color(0.24f, 0.14f, 0.085f), 0.3f), ("Baby_EyeWhite", new Color(0.93f, 0.93f, 0.92f), 0.7f), ("Baby_Eye", new Color(0.07f, 0.045f, 0.035f), 0.85f), ("Baby_Mouth", new Color(0.62f, 0.27f, 0.25f), 0.3f) };
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => { var (n, c, s) = colors.First(x => m.name.StartsWith(x.Item1) && (x.Item1 != "Baby_Eye" || !m.name.StartsWith("Baby_EyeW"))); var mat = Phase6Builder.Mat(n, c); mat.SetFloat("_Smoothness", s); return mat; }).ToArray();
        return Save(go, Root + "/Prefabs/Hero/Hero_Crawler.prefab");
    }

    // הקליפים ב-BabyClips.fbx, על השלד של Baby.fbx (שהוא ב-T-pose, בשביל ה-Avatar)
    static void ImportClips()
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(Baby + "/BabyClips.fbx");
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        imp.sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(Baby + "/Baby.fbx").OfType<Avatar>().First();
        imp.importAnimation = true;
        imp.SaveAndReimport(); // רק אחרי הייבוא יש רשימת קליפים
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
            c.loopTime = c.name != "BabyFall";
            c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            c.heightFromFeet = false;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
        Debug.Log("[N1] baby clips " + string.Join(", ", clips.Select(c => $"{c.name} {c.firstFrame}-{c.lastFrame}")));
    }

    static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath(Baby + "/BabyClips.fbx").OfType<AnimationClip>().First(c => c.name == name);

    // ---------- עכביש וליצן ----------

    static GameObject Spider()
    {
        string fbx = Root + "/Art/Quaternius/EasyEnemy/Spider.fbx";
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
        var cp = Root + "/Animation/Spider.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(cp);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var s in sm.states) sm.RemoveState(s.state);
        foreach (var n in new[] { "Idle", "Walk", "Attack" }) { var st = sm.AddState(n); st.motion = clips.First(c => c.name.EndsWith(n)); if (n == "Idle") sm.defaultState = st; }
        EditorUtility.SetDirty(ctrl);

        var root = new GameObject("Spider");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform);
        inst.transform.localScale *= 2.3f / Phase6Builder.Bounds(inst).size.x;
        var b = Phase6Builder.Bounds(inst);
        inst.transform.localPosition = new Vector3(0f, -b.min.y, 0f);
        if (!inst.TryGetComponent(out Animator anim)) anim = inst.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var body = Flat("Spider_Body", new Color(0.15f, 0.12f, 0.11f)); body.SetFloat("_Smoothness", 0.55f);
        var eyes = Phase6Builder.Emissive("Spider_Eyes", new Color(1f, 0.06f, 0.02f), 9f);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select((m, i) => m.name == "Material" ? body : eyes).ToArray();
        var glow = new GameObject("PaleLight").AddComponent<Light>(); glow.transform.SetParent(root.transform, false); glow.transform.localPosition = new Vector3(0f, 1.7f, -0.2f);
        glow.type = LightType.Point; glow.color = new Color(0.72f, 0.85f, 0.7f); glow.range = 3.4f; glow.intensity = 4f; glow.shadows = LightShadows.None; // כתם אור חיוור סביבו: צללית כהה על קרקע בהירה
        var src = root.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 1f; src.maxDistance = 15f; src.rolloffMode = AudioRolloffMode.Linear;
        var so = new SerializedObject(root.AddComponent<SpiderBrain>());
        so.FindProperty("anim").objectReferenceValue = anim; so.FindProperty("source").objectReferenceValue = src;
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[N1] spider {b.size}, materials {string.Join(",", inst.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Select(m => m.name))}");
        return Save(root);
    }

    // הליצן של S1 עם בלון אדום ביד
    static GameObject Clown()
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Stage11AssetsBuilder.People + "/Npc_Clown.prefab"));
        go.name = "Clown_Balloon";
        var hand = go.GetComponentsInChildren<Transform>().First(t => t.name == "Hand.R");
        float h = Phase6Builder.Bounds(go).size.y;
        var balloon = Flat("Park_Balloon", new Color(0.75f, 0.04f, 0.03f)); balloon.SetFloat("_Smoothness", 0.8f);
        Vector3 at = go.transform.position + new Vector3(-0.27f, 0.45f, 0.05f) * h;
        var str = Phase6Builder.Prim(PrimitiveType.Cylinder, go.transform, "String", cloth2);
        str.position = at + Vector3.up * 0.33f * h; str.localScale = new Vector3(0.004f * h, 0.33f * h, 0.004f * h);
        var bal = Phase6Builder.Prim(PrimitiveType.Sphere, go.transform, "Balloon", balloon);
        bal.position = at + Vector3.up * 0.75f * h; bal.localScale = new Vector3(0.17f, 0.21f, 0.17f) * h;
        return Save(go);
    }

    // ---------- הפארק. כל מכשול: עד 1.8 מ' (משבצת של 2), עם Collider כמו מה שרואים ----------

    static GameObject Load(string folder, string file) => AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{file}.fbx");

    static Transform Put(Transform root, string folder, string file, Vector3 size, Vector3 pos, float yaw = 0f)
    {
        var t = Phase6Builder.Fit(Load(folder, file), root, size);
        t.localPosition = pos; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Paint(t.gameObject, file);
        return t;
    }

    static void Paint(GameObject go, string file)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string n = m.name.ToLowerInvariant();
                if (n.Contains("leaf") || n.Contains("grass") || n.Contains("plant")) return file.StartsWith("grass") || file.StartsWith("flower") ? grass : n.Contains("dark") || file.Contains("dark") ? leafDark : leaf;
                if (n.Contains("wood") || n.Contains("bark")) return bark;
                if (n.Contains("stone") || n.Contains("rock") || n.Contains("dirt")) return stone;
                return m;
            }).ToArray();
    }

    // עץ קיים (גזע עם Collider וצמרת) בצבעים של הלילה
    static GameObject Tree(GameObject source)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        go.name = "Park_" + source.name;
        Paint(go, source.name);
        return Save(go);
    }

    static GameObject Box(GameObject go, Vector3 center, Vector3 size)
    {
        var b = go.AddComponent<BoxCollider>(); b.center = center; b.size = size;
        go.layer = props;
        return go;
    }

    static GameObject Bush(string name, int seed)
    {
        var rng = new System.Random(seed); var root = new GameObject(name);
        string[] m = { "plant_bushLarge", "plant_bushDetailed", "plant_bush" };
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 90f + rng.Next(40), 0) * Vector3.forward * 0.48f;
            float w = i == 0 ? 1.05f : 0.8f + (float)rng.NextDouble() * 0.2f;
            Put(root.transform, Nature, m[rng.Next(3)], new Vector3(w, (i == 0 ? 1.05f : 0.75f) + (float)rng.NextDouble() * 0.15f, w), p, rng.Next(360));
        }
        return Save(Box(root, Vector3.up * 0.5f, new Vector3(1.5f, 1f, 1.5f)));
    }

    static GameObject Tuft(string file)
    {
        var root = new GameObject("Park_" + file);
        bool tall = file.StartsWith("grass_l"); float w = tall ? 0.4f : 0.28f;
        Put(root.transform, Nature, file, new Vector3(w, file.StartsWith("plant") ? 0.12f : tall ? 0.24f : 0.18f, w), Vector3.zero);
        foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return Save(root);
    }

    static GameObject Bench()
    {
        var root = new GameObject("Park_Bench"); var t = root.transform;
        for (int i = 0; i < 3; i++) Phase6Builder.Box(t, "Seat", new Vector3(0f, 0.45f, -0.18f + i * 0.16f), new Vector3(1.7f, 0.05f, 0.13f), Quaternion.identity, wood);
        for (int i = 0; i < 2; i++) Phase6Builder.Box(t, "Back", new Vector3(0f, 0.66f + i * 0.18f, 0.27f + i * 0.03f), new Vector3(1.7f, 0.13f, 0.04f), Quaternion.Euler(10f, 0f, 0f), wood);
        for (int s = -1; s <= 1; s += 2) { Phase6Builder.Box(t, "Leg", new Vector3(s * 0.7f, 0.22f, -0.12f), new Vector3(0.06f, 0.44f, 0.06f), Quaternion.identity, dark); Phase6Builder.Box(t, "Leg", new Vector3(s * 0.7f, 0.45f, 0.24f), new Vector3(0.06f, 0.92f, 0.06f), Quaternion.Euler(6f, 0f, 0f), dark); }
        return Save(Box(root, new Vector3(0f, 0.45f, 0.05f), new Vector3(1.72f, 0.9f, 0.62f)));
    }

    static GameObject Log()
    {
        var root = new GameObject("Park_Log");
        Put(root.transform, Nature, "log", new Vector3(1.7f, 0.5f, 0.6f), Vector3.zero);
        Put(root.transform, Nature, "stump_old", new Vector3(0.7f, 0.5f, 0.7f), new Vector3(0.45f, 0f, 0.6f), 40f);
        Put(root.transform, Nature, "mushroom_redGroup", new Vector3(0.35f, 0.28f, 0.35f), new Vector3(-0.35f, 0f, 0.5f));
        Box(root, new Vector3(0f, 0.25f, 0f), new Vector3(1.7f, 0.5f, 0.6f));
        return Save(Box(root, new Vector3(0.45f, 0.25f, 0.6f), new Vector3(0.6f, 0.5f, 0.6f)));
    }

    static GameObject Rock()
    {
        var root = new GameObject("Park_Rock");
        Put(root.transform, Nature, "rock_largeA", new Vector3(1.5f, 0.95f, 1.3f), Vector3.zero);
        return Save(Box(root, Vector3.up * 0.45f, new Vector3(1.35f, 0.9f, 1.15f)));
    }

    static GameObject Border(string name, int seed)
    {
        var rng = new System.Random(seed * 7); var root = new GameObject(name);
        string[] bush = { "plant_bush", "plant_bushLarge", "plant_bushDetailed" }, trees = { "tree_default_dark", "tree_oak_dark", "tree_detailed_dark", "tree_thin_dark" };
        for (int i = 0; i < 4; i++) Put(root.transform, Nature, bush[rng.Next(3)], new Vector3(0.85f, 0.8f + (float)rng.NextDouble() * 0.35f, 0.85f), new Vector3(-0.75f + i * 0.5f, 0f, 0.6f), rng.Next(360));
        for (int i = 0; i < 2; i++)
        {
            float h = 5f + (float)rng.NextDouble() * 1.8f;
            Put(root.transform, Nature, trees[rng.Next(4)], new Vector3(2.3f, h, 2.3f), new Vector3(-0.4f + (float)rng.NextDouble() * 0.8f, 0f, -0.4f - i * 1.9f), rng.Next(360));
        }
        return Save(Box(root, new Vector3(0f, 0.5f, 0.6f), new Vector3(2.02f, 1f, 0.6f)));
    }

    static void Bar(Transform t, Vector3 a, Vector3 b, float d, Material m)
    {
        var c = Phase6Builder.Prim(PrimitiveType.Cylinder, t, "Bar", m);
        c.localPosition = (a + b) / 2f; c.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); c.localScale = new Vector3(d, (b - a).magnitude / 2f, d);
    }

    static GameObject Swing()
    {
        var root = new GameObject("Park_Swing"); var t = root.transform;
        for (int s = -1; s <= 1; s += 2) { Bar(t, new Vector3(s * 0.9f, 0f, -0.75f), new Vector3(s * 0.85f, 2.2f, 0f), 0.07f, red); Bar(t, new Vector3(s * 0.9f, 0f, 0.75f), new Vector3(s * 0.85f, 2.2f, 0f), 0.07f, red); }
        Bar(t, new Vector3(-0.95f, 2.2f, 0f), new Vector3(0.95f, 2.2f, 0f), 0.08f, red);
        for (int s = -1; s <= 1; s += 2)
        {
            var pivot = new GameObject("Seat").transform; pivot.SetParent(t, false); pivot.localPosition = new Vector3(s * 0.42f, 2.2f, 0f);
            for (int k = -1; k <= 1; k += 2) Bar(pivot, Vector3.right * k * 0.19f, new Vector3(k * 0.19f, -1.72f, 0f), 0.02f, metal);
            Phase6Builder.Box(pivot, "Board", new Vector3(0f, -1.73f, 0f), new Vector3(0.46f, 0.04f, 0.2f), Quaternion.identity, wood);
            var sway = pivot.gameObject.AddComponent<Sway>(); sway.degrees = s < 0 ? 16f : 5f; sway.period = s < 0 ? 2.7f : 3.1f;
        }
        return Save(Box(root, new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.8f, 1.5f)));
    }

    static GameObject Slide()
    {
        var root = new GameObject("Park_Slide"); var t = root.transform;
        Phase6Builder.Box(t, "Chute", new Vector3(0f, 0.75f, 0.12f), new Vector3(0.46f, 0.04f, 1.85f), Quaternion.Euler(42f, 0f, 0f), metal);
        for (int s = -1; s <= 1; s += 2)
        {
            Phase6Builder.Box(t, "Side", new Vector3(s * 0.25f, 0.82f, 0.12f), new Vector3(0.04f, 0.16f, 1.85f), Quaternion.Euler(42f, 0f, 0f), red);
            Bar(t, new Vector3(s * 0.25f, 0f, -0.85f), new Vector3(s * 0.25f, 1.95f, -0.58f), 0.05f, red);
        }
        for (int i = 0; i < 5; i++) Bar(t, new Vector3(-0.25f, 0.28f + i * 0.27f, -0.81f + i * 0.037f), new Vector3(0.25f, 0.28f + i * 0.27f, -0.81f + i * 0.037f), 0.035f, metal);
        return Save(Box(root, new Vector3(0f, 0.6f, 0f), new Vector3(0.62f, 1.2f, 1.7f)));
    }

    static GameObject Seesaw()
    {
        var root = new GameObject("Park_Seesaw"); var t = root.transform;
        Phase6Builder.Box(t, "Plank", new Vector3(0f, 0.42f, 0f), new Vector3(0.22f, 0.05f, 1.9f), Quaternion.Euler(14f, 0f, 0f), red);
        Bar(t, new Vector3(-0.18f, 0f, 0f), new Vector3(0f, 0.42f, 0f), 0.06f, metal); Bar(t, new Vector3(0.18f, 0f, 0f), new Vector3(0f, 0.42f, 0f), 0.06f, metal);
        for (int s = -1; s <= 1; s += 2) Bar(t, new Vector3(-0.15f, 0.55f - s * 0.17f, s * 0.68f), new Vector3(0.15f, 0.55f - s * 0.17f, s * 0.68f), 0.03f, metal);
        return Save(Box(root, new Vector3(0f, 0.35f, 0f), new Vector3(0.4f, 0.7f, 1.85f)));
    }

    static GameObject Lamp()
    {
        var root = new GameObject("Park_Lamp"); var t = root.transform;
        Bar(t, Vector3.zero, Vector3.up * 2.5f, 0.07f, dark);
        Bar(t, Vector3.zero, Vector3.up * 0.25f, 0.16f, dark);
        var bulb = Phase6Builder.Prim(PrimitiveType.Sphere, t, "Bulb", lampGlow); bulb.localPosition = Vector3.up * 2.62f; bulb.localScale = Vector3.one * 0.3f;
        bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Phase6Builder.Box(t, "Cap", Vector3.up * 2.79f, new Vector3(0.34f, 0.04f, 0.34f), Quaternion.identity, dark);
        PointLight(t, new Vector3(0f, 2.3f, 0.2f), 5.5f, 5f);
        var c = root.AddComponent<CapsuleCollider>(); c.radius = 0.07f; c.height = 2.5f; c.center = Vector3.up * 1.25f; root.layer = props;
        return Save(root);
    }

    static void PointLight(Transform t, Vector3 pos, float range, float intensity)
    {
        var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = pos;
        l.type = LightType.Point; l.color = new Color(1f, 0.74f, 0.42f); l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
    }

    static GameObject Stroller()
    {
        var root = new GameObject("Park_Stroller"); var t = root.transform;
        Phase6Builder.Box(t, "Basket", new Vector3(0f, 0.55f, 0f), new Vector3(0.42f, 0.24f, 0.72f), Quaternion.identity, cloth);
        Phase6Builder.Box(t, "Inside", new Vector3(0f, 0.675f, 0f), new Vector3(0.36f, 0.01f, 0.66f), Quaternion.identity, cloth2);
        var hood = Phase6Builder.Prim(PrimitiveType.Sphere, t, "Hood", cloth); hood.localPosition = new Vector3(0f, 0.68f, 0.2f); hood.localScale = new Vector3(0.44f, 0.56f, 0.44f);
        for (int s = -1; s <= 1; s += 2)
        {
            Bar(t, new Vector3(s * 0.2f, 0.16f, 0.3f), new Vector3(s * 0.2f, 0.95f, -0.55f), 0.025f, metal);
            Bar(t, new Vector3(s * 0.2f, 0.16f, -0.3f), new Vector3(s * 0.2f, 0.5f, 0.25f), 0.025f, metal);
            for (int z = -1; z <= 1; z += 2) Bar(t, new Vector3(s * 0.22f, 0.16f, z * 0.3f), new Vector3(s * 0.26f, 0.16f, z * 0.3f), 0.32f, dark);
        }
        Bar(t, new Vector3(-0.2f, 0.95f, -0.55f), new Vector3(0.2f, 0.95f, -0.55f), 0.035f, dark);
        return Save(Box(root, new Vector3(0f, 0.5f, -0.05f), new Vector3(0.5f, 1f, 0.85f)));
    }

    // ---------- ההורים: בני אדם, מנופפים, על שמיכת פיקניק באור חם ----------

    static GameObject Parents()
    {
        var root = new GameObject("Goal_Parents1977"); var t = root.transform;
        var col = root.AddComponent<CapsuleCollider>(); col.isTrigger = true; col.center = Vector3.up; col.radius = 1.35f; col.height = 3f;
        root.AddComponent<GoalTrigger>();
        root.layer = LayerMask.NameToLayer("Ignore Raycast");
        var wave = AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Mixamo/Leonard_Waving.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        Person(t, Root + "/Prefabs/Art/Leonard_Waving.prefab", new Vector3(-0.5f, 0f, -0.15f), 8f, 1.82f, Phase6Builder.SingleClipController("Leonard_Waving", "Waving", wave));
        var momCtrl = Phase6Builder.SingleClipController("Mom_Waving", "Waving", HumanWave());
        momCtrl.layers[0].stateMachine.defaultState.cycleOffset = 0.45f; EditorUtility.SetDirty(momCtrl); // לא מנופפים בדיוק יחד
        Person(t, Root + "/Art/Mixamo/Characters/Hazard_Martha.fbx", new Vector3(0.45f, 0f, -0.1f), -8f, 1.68f, momCtrl);
        Phase6Builder.Box(t, "Blanket", new Vector3(0f, 0.012f, 0.1f), new Vector3(2.2f, 0.02f, 1.7f), Quaternion.Euler(0f, 6f, 0f), cloth);
        for (int i = -2; i <= 2; i++) { Phase6Builder.Box(t, "Stripe", new Vector3(i * 0.42f, 0.0235f, 0.1f), new Vector3(0.09f, 0.004f, 1.7f), Quaternion.Euler(0f, 6f, 0f), cloth2); }
        Phase6Builder.Box(t, "PicnicBasket", new Vector3(0.95f, 0.16f, -0.35f), new Vector3(0.45f, 0.28f, 0.3f), Quaternion.Euler(0f, 20f, 0f), wood);
        PointLight(t, new Vector3(0f, 2.3f, 1.4f), 10f, 16f);
        var src = root.AddComponent<AudioSource>(); src.playOnAwake = true; src.loop = true; src.spatialBlend = 1f; src.maxDistance = 25f; src.rolloffMode = AudioRolloffMode.Linear; // clip ריק: ההורים קוראים לו
        return Save(root);
    }

    // הקליפ של Leonard הוא Generic ומתאים רק לשלד שלו. כאן אותו נפנוף כ-Humanoid (עותק של YBot_Waving.fbx)
    static AnimationClip HumanWave()
    {
        string path = Root + "/Art/Mixamo/Anim/Waving.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp.animationType != ModelImporterAnimationType.Human)
        {
            imp.animationType = ModelImporterAnimationType.Human; imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; imp.importAnimation = true;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips) { c.loopTime = true; c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true; c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true; }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }
        return Stage11AnimBuilder.Clip("Waving");
    }

    static void Person(Transform parent, string path, Vector3 pos, float yaw, float height, RuntimeAnimatorController ctrl)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
        go.transform.localScale *= height / Phase6Builder.Bounds(go).size.y;
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var a = go.GetComponentInChildren<Animator>();
        a.runtimeAnimatorController = ctrl; a.applyRootMotion = false;
    }

    static Material Flat(string name, Color c) { var m = Phase6Builder.Mat(name, c); m.SetFloat("_Smoothness", 0.1f); return m; }

    static GameObject Save(GameObject go, string path = null)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(go, path ?? $"{Out}/{go.name}.prefab");
        Object.DestroyImmediate(go);
        return p;
    }
}
