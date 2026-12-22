using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// תפריט AwakeningAccident > Build Phase 6 (Nights 3-6)
// תיקוני הצל (shader בלי ערפל, מרחק 15 בלילה 1), דמויות Mixamo, ערכות Kenney, יעדים, סכנות מונפשות,
// Volume Profiles, ‏4 לילות חדשים, ורשימת 6 הלילות ב-NightManager.
public static class Phase6Builder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";
    const string Art = Root + "/Art";
    const string CharDir = Art + "/Mixamo/Characters";
    const string AnimDir = Art + "/Mixamo/Anim";
    const string Out = Root + "/Prefabs/Art";
    const string Furniture = Art + "/Kenney/Furniture";
    const string Commercial = Art + "/Kenney/CityCommercial";
    const string Suburban = Art + "/Kenney/CitySuburban";
    const float Ceiling = 3f; // LevelBuilder.CeilingHeight

    [MenuItem("AwakeningAccident/Build Phase 6 (Nights 3-6)", false, -2)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Out);
        Folder(Root + "/Animation");

        // --- תיקוני שלב 5: צל שחור בלי ערפל, ובלילה 1 קרוב יותר ---
        var shadowMat = Phase5Builder.ShadowMaterial();
        var n1 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night1_70s.asset");
        n1.shadowDistance = 15f;
        EditorUtility.SetDirty(n1);
        var n2 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night2_80s.asset");

        // --- דמויות Mixamo (Humanoid) ---
        var teen = Character("Teen_Bryce");
        var young = Character("YoungMan_Remy");
        var adult = Character("Adult_Brian");
        var monitor = Character("Hazard_Martha");
        var suit = Character("Hazard_Suit");
        var rider = Character("Hazard_Ty");

        var walkCtrl = SingleClipController("HazardWalk", "Walk", Clip("Walking"));
        var idleCtrl = SingleClipController("HazardIdle", "Idle", Clip("Idle"));

        // --- חומרים ---
        var schoolFloor = Mat("Ground_SchoolFloor", new Color(0.55f, 0.6f, 0.52f));
        var schoolCeiling = Mat("Ceiling_School", new Color(0.82f, 0.82f, 0.76f));
        var officeFloor = Mat("Ground_OfficeCarpet", new Color(0.32f, 0.36f, 0.42f));
        var officeCeiling = Mat("Ceiling_Office", new Color(0.9f, 0.9f, 0.92f));
        var asphalt = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Ground_Asphalt.mat");
        var sidewalk = Mat("Ground_Sidewalk", new Color(0.62f, 0.62f, 0.6f));
        var doorLight = Emissive("Door_Light", new Color(1f, 0.85f, 0.6f), 3f);
        var headlight = Emissive("Car_Headlight", new Color(1f, 0.97f, 0.85f), 4f);
        var carPaint = Mat("Car_Paint", new Color(0.15f, 0.25f, 0.45f));
        var carGlass = Mat("Car_Glass", new Color(0.08f, 0.1f, 0.12f));
        var tire = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Bike_Tire.mat");
        var metal = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Bike_Metal.mat");
        var cartMat = Mat("Cart_Gray", new Color(0.45f, 0.47f, 0.5f));

        // --- blockers: כל מודל ממלא את המשבצת עד הקצה, כדי שהקיר הבלתי נראה לא יורגש ---
        var school = new[]
        {
            Room("School_Wall", 3f, "wall"), Room("School_Window", 3f, "wallWindow"), Room("School_WindowSlide", 3f, "wallWindowSlide"),
        };
        var office = new[]
        {
            Room("Office_Wall", 3f, "wall"), Room("Office_Window", 3f, "wallWindowSlide"), Cubicle("Office_Cubicle", 3f),
        };
        var city = new List<GameObject>();
        foreach (var c in "abcdefghijklmn") city.Add(Building($"building-{c}", Commercial, 4f, 1f));
        var suburb = new List<GameObject>();
        foreach (var c in "abcdefghijklmno") suburb.Add(Building($"building-type-{c}", Suburban, 4f, 1.6f)); // הבתים של Kenney נמוכים ביחס לשטח שלהם
        suburb.Add(FencedTree("Suburb_FencedTree", 4f));

        // --- יעדים ---
        var xbot = AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/XBot_Waving.prefab");
        var ybot = AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/YBot_Waving.prefab");
        var goalGate = GoalSchoolGate(xbot);
        // החבר של 2002: Leonard מנופף (שלב 7). אם עוד לא נבנה, Y Bot כמו קודם
        var leonard = AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/Leonard_Waving.prefab");
        var goalFriend = GoalPeople("Goal_Friend", 1.4f, (leonard != null ? leonard : ybot, Vector3.zero));
        var goalDoor = GoalLitDoor(doorLight);
        var goalCar = GoalCar(carPaint, carGlass, tire, headlight);

        // --- סכנות: דמויות שהולכות, עם Trigger, ‏Rigidbody קינמטי ו-Hazard ---
        var hzMonitor = HazardCharacter("Hazard_HallMonitor", monitor, 1.7f, walkCtrl, 1.4f, 1.4f, null);
        var hzPasserby = HazardCharacter("Hazard_Passerby", suit, 1.8f, walkCtrl, 2.4f, 1.4f, null);
        var hzCart = HazardCharacter("Hazard_CartWorker", suit, 1.8f, walkCtrl, 1.5f, 1.4f, root => Cart(root, cartMat, tire));
        var hzScooter = HazardCharacter("Hazard_Scooter", rider, 1.7f, idleCtrl, 3.5f, 3.5f, root => Scooter(root, metal, tire));

        // --- TileKits ---
        var kitSchool = Kit("Kit_School", 3f, schoolFloor, school, goalGate, hzMonitor, schoolCeiling);
        var kitCity = Kit("Kit_City", 4f, asphalt, city.ToArray(), goalFriend, hzPasserby, null);
        var kitOffice = Kit("Kit_Office", 3f, officeFloor, office, goalDoor, hzCart, officeCeiling);
        var kitSuburb = Kit("Kit_Suburb", 4f, sidewalk, suburb.ToArray(), goalCar, hzScooter, null);

        // --- Volume Profiles: מטושטש לבהיר. ‏-1 = כבוי (בלי override) ---
        var vol3 = Volume("Night3_90s_Volume", 0.2f, 15f, 60f, -5f, 0.3f, 0.3f, 1f);
        var vol4 = Volume("Night4_00s_Volume", 0.1f, 25f, 90f, 0f, 0.15f, 0.25f, 0.8f);
        var vol5 = Volume("Night5_10s_Volume", 0.05f, -1f, -1f, 0f, -1f, 0.2f, 0.6f);
        var vol6 = Volume("Night6_20s_Volume", -1f, -1f, -1f, 5f, -1f, 0.15f, 0.5f);

        // --- NightProfiles ---
        var n3 = Night("Night3_90s", "1991", vol3, new Color(0.06f, 0.2f, 0.2f), 0.025f, new Color(0.75f, 0.95f, 0.92f), 0.7f,
            4f, 6.5f, 1.0f, teen, 1.65f, 3.2f, 0.45f, 60f, 20f, 1991, Gen(10, 7, 1, 0.12f, 13), kitSchool);
        var n4 = Night("Night4_00s", "2002", vol4, new Color(0.5f, 0.34f, 0.2f), 0.02f, new Color(1f, 0.82f, 0.62f), 0.8f,
            4.2f, 6.5f, 1.1f, young, 1.78f, 3.5f, 0.5f, 60f, 14f, 2002, Gen(12, 7, 2, 0.10f, 15), kitCity);
        var n5 = Night("Night5_10s", "2014", vol5, new Color(0.4f, 0.48f, 0.6f), 0.015f, new Color(0.88f, 0.94f, 1f), 0.95f,
            3.6f, 5.5f, 0.8f, adult, 1.8f, 3.0f, 0.5f, 60f, 9f, 2014, Gen(12, 8, 2, 0.10f, 16), kitOffice);
        var n6 = Night("Night6_20s", "2023", vol6, new Color(0.72f, 0.72f, 0.74f), 0.01f, new Color(1f, 0.98f, 0.94f), 1.1f,
            3.4f, 5f, 0.6f, adult, 1.8f, 3.5f, 0.5f, 60f, 5f, 2023, Gen(14, 8, 3, 0.08f, 18), kitSuburb);
        AssetDatabase.SaveAssets();

        // --- הסצנה: 6 לילות לפי הסדר, וחומר הצל ---
        var scene = EditorSceneManager.OpenScene(GameScene);
        var nm = Object.FindFirstObjectByType<NightManager>();
        var so = new SerializedObject(nm);
        var arr = so.FindProperty("nights");
        // OpenScene פורק נכסים שרק משתנים מקומיים מחזיקים, לכן טוענים שוב לפי נתיב
        var nights = new[] { "Night1_70s", "Night2_80s", "Night3_90s", "Night4_00s", "Night5_10s", "Night6_20s" }
            .Select(n => AssetDatabase.LoadAssetAtPath<NightProfile>($"{Root}/Nights/{n}.asset")).ToArray();
        shadowMat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Shadow_Self.mat");
        arr.arraySize = nights.Length;
        for (int i = 0; i < nights.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = nights[i];
        so.FindProperty("shadowMaterial").objectReferenceValue = shadowMat;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (nights.Any(n => n == null)) Debug.LogError("Phase 6: a NightProfile is missing");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Phase 6 built: nights 1991 / 2002 / 2014 / 2023 (school, city, office, suburb), shadow fixes. Press Play.");
    }

    // ---------- דמויות ----------

    // ייבוא Humanoid, חילוץ טקסטורות, וחומר URP Lit לכל חומר מוטמע
    static GameObject Character(string file)
    {
        var path = $"{CharDir}/{file}.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogError("Missing " + path); return null; }
        if (imp.animationType != ModelImporterAnimationType.Human || imp.importAnimation)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.SaveAndReimport();
        }
        var texFolder = $"{CharDir}/{file}_Textures";
        if (!AssetDatabase.IsValidFolder(texFolder))
        {
            Folder(texFolder);
            imp.ExtractTextures(texFolder);
            AssetDatabase.Refresh();
            imp.SaveAndReimport();
        }
        RemapMaterials(path, texFolder, file);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // חומר URP Lit לכל חומר של המודל. הטקסטורה נבחרת לפי שם החומר (Boy01_Hair_MAT -> Boy_Hair_diffuse),
    // אחרת לפי מה שהיה בחומר המוטמע, ואחרת לפי הסדר. בהרצה חוזרת עובדים מול המיפוי הקיים.
    internal static void RemapMaterials(string path, string texFolder, string prefix)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        var sources = new List<(string name, Material embedded, Material mapped)>();
        foreach (var kv in imp.GetExternalObjectMap())
            if (kv.Key.type == typeof(Material)) sources.Add((kv.Key.name, null, kv.Value as Material));
        if (sources.Count == 0)
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                sources.Add((m.name, m, null));
        sources = sources.OrderBy(x => x.name).ToList();
        var all = Textures(texFolder).ToList();
        var diffuses = all.Where(t => t.name.ToLowerInvariant().Contains("diffuse")).OrderBy(t => t.name).ToList();

        for (int i = 0; i < sources.Count; i++)
        {
            var (name, embedded, mapped) = sources[i];
            // "Boy01_Hair_MAT" -> "hair", "Bodymat" -> "body". שמות כמו "Ch42_Body" לא מתאימים לטקסטורה ונופלים לסדר
            string key = System.Text.RegularExpressions.Regex.Replace(name.ToLowerInvariant(), @"^(ch\d+_|boy\d*_)|_?mat$", "");
            Texture2D tex = diffuses.FirstOrDefault(t => t.name.ToLowerInvariant().Contains("_" + key + "_"));
            if (tex == null && embedded != null)
            {
                if (embedded.HasProperty("_BaseMap")) tex = embedded.GetTexture("_BaseMap") as Texture2D;
                if (tex == null && embedded.HasProperty("_MainTex")) tex = embedded.GetTexture("_MainTex") as Texture2D;
            }
            if (tex == null && mapped != null) tex = mapped.GetTexture("_BaseMap") as Texture2D;
            if (tex == null && diffuses.Count > 0) tex = diffuses[Mathf.Min(i, diffuses.Count - 1)];

            var mat = mapped != null ? mapped : Mat($"{prefix}_{i + 1}", Color.white);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.25f);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                string normalName = tex.name.Replace("Diffuse", "Normal").Replace("diffuse", "normal");
                var normal = all.FirstOrDefault(t => t.name == normalName);
                if (normal != null)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal));
                    if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            EditorUtility.SetDirty(mat);
            if (mapped == null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
        }
        if (sources.Any(x => x.mapped == null)) imp.SaveAndReimport();
    }

    static IEnumerable<Texture2D> Textures(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) yield break;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            yield return AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
    }

    static AnimationClip Clip(string file)
    {
        var path = $"{AnimDir}/{file}.fbx";
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null) Debug.LogError("No clip in " + path);
        return clip;
    }

    // בקר עם מצב אחד בשם מפורש (הקליפ של Mixamo נקרא "mixamo.com")
    internal static AnimatorController SingleClipController(string name, string state, AnimationClip clip)
    {
        // נשאר באותו GUID בין הרצות, כדי שהפניות מ-prefabs לא יישברו
        var path = $"{Root}/Animation/{name}.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var child in sm.states) sm.RemoveState(child.state);
        var s = sm.AddState(state);
        s.motion = clip;
        sm.defaultState = s;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // דמות בגובה נתון, עם הבסיס על הקרקע ובמרכז, פונה ל-+Z
    static GameObject CharacterInstance(GameObject fbx, Transform parent, float height, RuntimeAnimatorController ctrl)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.transform.SetParent(parent, false);
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var b = Bounds(inst);
        inst.transform.localScale = Vector3.one * (height / Mathf.Max(0.001f, b.size.y));
        b = Bounds(inst);
        inst.transform.localPosition = new Vector3(0f, -b.min.y + parent.position.y, 0f);
        if (!inst.TryGetComponent(out Animator anim)) anim = inst.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return inst;
    }

    static GameObject HazardCharacter(string name, GameObject fbx, float height, RuntimeAnimatorController ctrl,
        float speed, float walkAnimSpeed, System.Action<Transform> extra)
    {
        var root = new GameObject(name);
        var col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 0.9f, 0); col.radius = 0.45f; col.height = 1.8f;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        var hz = root.AddComponent<Hazard>();
        hz.speed = speed;
        var so = new SerializedObject(hz);
        so.FindProperty("walkAnimSpeed").floatValue = walkAnimSpeed;
        so.FindProperty("animatorController").objectReferenceValue = ctrl;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (fbx != null) CharacterInstance(fbx, root.transform, height, ctrl);
        extra?.Invoke(root.transform);
        return Save(root);
    }

    // עגלה לפני העובד
    static void Cart(Transform root, Material body, Material wheel)
    {
        Box(root, "CartBasket", new Vector3(0, 0.6f, 0.75f), new Vector3(0.6f, 0.5f, 0.7f), Quaternion.identity, body);
        Box(root, "CartHandle", new Vector3(0, 0.95f, 0.38f), new Vector3(0.6f, 0.04f, 0.04f), Quaternion.identity, body);
        for (int i = 0; i < 4; i++)
        {
            var w = Prim(PrimitiveType.Cylinder, root, "CartWheel" + i, wheel);
            w.localPosition = new Vector3(i % 2 == 0 ? -0.25f : 0.25f, 0.08f, i < 2 ? 0.5f : 1.0f);
            w.localRotation = Quaternion.Euler(0, 0, 90f);
            w.localScale = new Vector3(0.16f, 0.03f, 0.16f);
        }
        if (root.TryGetComponent(out CapsuleCollider col)) { col.center = new Vector3(0, 0.9f, 0.35f); col.radius = 0.55f; }
    }

    // קורקינט: הדמות עומדת עליו
    static void Scooter(Transform root, Material metal, Material wheel)
    {
        foreach (Transform child in root) child.localPosition += Vector3.up * 0.12f;
        Box(root, "Deck", new Vector3(0, 0.07f, 0.1f), new Vector3(0.16f, 0.03f, 0.8f), Quaternion.identity, metal);
        Box(root, "Stem", new Vector3(0, 0.5f, 0.48f), new Vector3(0.04f, 0.9f, 0.04f), Quaternion.Euler(-8f, 0, 0), metal);
        Box(root, "Bar", new Vector3(0, 0.95f, 0.52f), new Vector3(0.45f, 0.03f, 0.03f), Quaternion.identity, metal);
        foreach (var z in new[] { -0.28f, 0.5f })
        {
            var w = Prim(PrimitiveType.Cylinder, root, "ScooterWheel", wheel);
            w.localPosition = new Vector3(0, 0.06f, z);
            w.localRotation = Quaternion.Euler(0, 0, 90f);
            w.localScale = new Vector3(0.12f, 0.02f, 0.12f);
        }
    }

    // ---------- blockers ----------

    // חדר סגור: 4 קירות Kenney בקצוות המשבצת, בגובה התקרה (מסדרון בית ספר / משרד)
    static GameObject Room(string name, float cell, string wallModel)
    {
        var root = new GameObject(name);
        for (int i = 0; i < 4; i++)
        {
            var face = new GameObject("Face" + i).transform;
            face.SetParent(root.transform, false);
            face.localRotation = Quaternion.Euler(0, i * 90f, 0);
            var w = Fit(Load(Furniture, wallModel), face, new Vector3(cell, Ceiling, 0.2f));
            w.localPosition = new Vector3(0, 0, cell / 2f - 0.1f);
        }
        return Save(root);
    }

    // תא משרדי: מחיצות בחצי גובה בקצוות, ושולחן, מסך וכיסא בפנים
    static GameObject Cubicle(string name, float cell)
    {
        var root = new GameObject(name);
        for (int i = 0; i < 4; i++)
        {
            var face = new GameObject("Face" + i).transform;
            face.SetParent(root.transform, false);
            face.localRotation = Quaternion.Euler(0, i * 90f, 0);
            var w = Fit(Load(Furniture, "wallHalf"), face, new Vector3(cell, 1.4f, 0.15f));
            w.localPosition = new Vector3(0, 0, cell / 2f - 0.075f);
        }
        var desk = Fit(Load(Furniture, "desk"), root.transform, new Vector3(1.6f, 0.75f, 0.8f));
        desk.localPosition = new Vector3(0, 0, 0.6f);
        var screen = Fit(Load(Furniture, "computerScreen"), root.transform, new Vector3(0.6f, 0.45f, 0.2f));
        screen.localPosition = new Vector3(0, 0.75f, 0.75f);
        screen.localRotation = Quaternion.Euler(0, 180f, 0);
        var chair = Fit(Load(Furniture, "chairDesk"), root.transform, new Vector3(0.6f, 1.0f, 0.6f));
        chair.localPosition = new Vector3(0, 0, -0.2f);
        return Save(root);
    }

    // בניין שממלא את כל המשבצת (לאורך ולרוחב), הגובה לפי היחס המקורי כפול heightBoost
    static GameObject Building(string file, string folder, float cell, float heightBoost)
    {
        var root = new GameObject(file);
        var src = Load(folder, file);
        var probe = (GameObject)PrefabUtility.InstantiatePrefab(src);
        var b = Bounds(probe);
        Object.DestroyImmediate(probe);
        float sx = cell / Mathf.Max(0.001f, b.size.x), sz = cell / Mathf.Max(0.001f, b.size.z);
        Fit(src, root.transform, new Vector3(cell, b.size.y * (sx + sz) / 2f * heightBoost, cell));
        return Save(root);
    }

    // גדר נמוכה בקצוות המשבצת ועץ באמצע
    static GameObject FencedTree(string name, float cell)
    {
        var root = new GameObject(name);
        for (int i = 0; i < 4; i++)
        {
            var face = new GameObject("Face" + i).transform;
            face.SetParent(root.transform, false);
            face.localRotation = Quaternion.Euler(0, i * 90f, 0);
            var w = Fit(Load(Suburban, "fence"), face, new Vector3(cell, 1.0f, 0.15f));
            w.localPosition = new Vector3(0, 0, cell / 2f - 0.075f);
        }
        var tree = Fit(Load(Suburban, "tree-large"), root.transform, new Vector3(3f, 5f, 3f));
        tree.localPosition = Vector3.zero;
        return Save(root);
    }

    // ---------- יעדים ----------

    static GameObject GoalRoot(string name, float radius)
    {
        var root = new GameObject(name);
        var col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 1f, 0); col.radius = radius; col.height = 2.8f;
        root.AddComponent<GoalTrigger>();
        return root;
    }

    internal static GameObject GoalPeople(string name, float radius, params (GameObject prefab, Vector3 pos)[] people)
    {
        var root = GoalRoot(name, radius);
        foreach (var (prefab, pos) in people)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = pos;
        }
        return Save(root);
    }

    // אבא בשער בית הספר: X Bot מנופף, ומאחוריו פתח רחב בקיר
    static GameObject GoalSchoolGate(GameObject dad)
    {
        var root = GoalRoot("Goal_SchoolGate", 1.4f);
        var p = (GameObject)PrefabUtility.InstantiatePrefab(dad);
        p.transform.SetParent(root.transform, false);
        var gate = Fit(Load(Furniture, "wallDoorwayWide"), root.transform, new Vector3(3f, Ceiling, 0.2f));
        gate.localPosition = new Vector3(0, 0, -1.35f);
        var light = new GameObject("GateLight").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0, 2.4f, 0.5f);
        light.type = LightType.Point; light.color = new Color(1f, 0.9f, 0.7f); light.intensity = 2f; light.range = 6f;
        return Save(root);
    }

    // דלת מוארת: משקוף, אור חם בפתח, ואור נקודתי
    static GameObject GoalLitDoor(Material glow)
    {
        var root = GoalRoot("Goal_LitDoor", 1.2f);
        var frame = Fit(Load(Furniture, "doorwayFront"), root.transform, new Vector3(1.6f, 2.6f, 0.3f));
        frame.localPosition = new Vector3(0, 0, -1.1f);
        var panel = Prim(PrimitiveType.Cube, root.transform, "DoorGlow", glow);
        panel.localPosition = new Vector3(0, 1.1f, -1.2f);
        panel.localScale = new Vector3(0.9f, 2.1f, 0.05f);
        var light = new GameObject("DoorLight").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0, 1.4f, -0.4f);
        light.type = LightType.Point; light.color = new Color(1f, 0.82f, 0.55f); light.intensity = 4f; light.range = 7f;
        return Save(root);
    }

    // מכונית עם פנסים דולקים, שפונה אל השחקן (+Z)
    static GameObject GoalCar(Material paint, Material glass, Material tire, Material lamp)
    {
        var root = GoalRoot("Goal_Car", 2.0f);
        Box(root.transform, "Body", new Vector3(0, 0.55f, 0), new Vector3(1.7f, 0.6f, 3.6f), Quaternion.identity, paint);
        Box(root.transform, "Cabin", new Vector3(0, 1.1f, -0.25f), new Vector3(1.5f, 0.55f, 1.8f), Quaternion.identity, glass);
        for (int i = 0; i < 4; i++)
        {
            var w = Prim(PrimitiveType.Cylinder, root.transform, "Wheel" + i, tire);
            w.localPosition = new Vector3(i % 2 == 0 ? -0.82f : 0.82f, 0.32f, i < 2 ? 1.15f : -1.15f);
            w.localRotation = Quaternion.Euler(0, 0, 90f);
            w.localScale = new Vector3(0.64f, 0.12f, 0.64f);
        }
        foreach (var x in new[] { -0.6f, 0.6f })
        {
            var l = Prim(PrimitiveType.Sphere, root.transform, "Headlight", lamp);
            l.localPosition = new Vector3(x, 0.62f, 1.8f);
            l.localScale = new Vector3(0.3f, 0.2f, 0.1f);
            var spot = new GameObject("HeadlightBeam").AddComponent<Light>();
            spot.transform.SetParent(root.transform, false);
            spot.transform.localPosition = new Vector3(x, 0.65f, 1.9f);
            spot.transform.localRotation = Quaternion.Euler(8f, 0, 0);
            spot.type = LightType.Spot; spot.spotAngle = 45f; spot.range = 18f; spot.intensity = 6f;
            spot.color = new Color(1f, 0.96f, 0.85f);
        }
        return Save(root);
    }

    // ---------- נכסים ----------

    static TileKit Kit(string name, float cell, Material ground, GameObject[] blockers, GameObject goal, GameObject hazard, Material ceiling)
    {
        var path = $"{Root}/TileKits/{name}.asset";
        var k = AssetDatabase.LoadAssetAtPath<TileKit>(path);
        if (k == null) { k = ScriptableObject.CreateInstance<TileKit>(); AssetDatabase.CreateAsset(k, path); }
        k.cellSize = cell; k.groundMaterial = ground; k.blockers = blockers;
        k.goalPrefab = goal; k.hazardPrefab = hazard; k.ceilingMaterial = ceiling;
        EditorUtility.SetDirty(k);
        return k;
    }

    static GeneratorParams Gen(int w, int h, int hazards, float open, int minPath) =>
        new GeneratorParams { width = w, height = h, hazards = hazards, openRate = open, minPathLength = minPath };

    static NightProfile Night(string name, string year, VolumeProfile vol, Color fog, float density, Color light, float intensity,
        float move, float sprint, float jump, GameObject character, float height, float camDist, float shoulder, float fov,
        float shadow, int seed, GeneratorParams gen, TileKit kit)
    {
        var path = $"{Root}/Nights/{name}.asset";
        var n = AssetDatabase.LoadAssetAtPath<NightProfile>(path);
        if (n == null) { n = ScriptableObject.CreateInstance<NightProfile>(); AssetDatabase.CreateAsset(n, path); }
        n.yearLabel = year; n.volumeProfile = vol;
        n.fogColor = fog; n.fogDensity = density; n.lightColor = light; n.lightIntensity = intensity;
        n.moveSpeed = move; n.sprintSpeed = sprint; n.speedChangeRate = 10f; n.rotationSpeed = 1f; n.jumpHeight = jump;
        n.characterPrefab = character; n.characterHeight = height; n.vehiclePrefab = null;
        n.cameraDistance = camDist; n.shoulderOffset = shoulder; n.fieldOfView = fov;
        n.shadowDistance = shadow;
        n.levelPrefab = null; n.seed = seed; n.generator = gen; n.tileKit = kit;
        EditorUtility.SetDirty(n);
        return n;
    }

    // ערך שלילי = כבוי (ה-override לא נוסף)
    static VolumeProfile Volume(string name, float grain, float dofStart, float dofEnd, float saturation, float chromatic, float vignette, float bloom)
    {
        var path = $"{Root}/Settings/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        if (grain >= 0f) Add<FilmGrain>(p).intensity.Override(grain);
        if (dofStart >= 0f)
        {
            var dof = Add<DepthOfField>(p);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(dofStart);
            dof.gaussianEnd.Override(dofEnd);
        }
        Add<ColorAdjustments>(p).saturation.Override(saturation);
        if (chromatic >= 0f) Add<ChromaticAberration>(p).intensity.Override(chromatic);
        Add<Vignette>(p).intensity.Override(vignette);
        Add<Bloom>(p).intensity.Override(bloom);
        AssetDatabase.SaveAssets();
        return p;
    }

    internal static T Add<T>(VolumeProfile p) where T : VolumeComponent
    {
        var c = p.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    // ---------- עזרים ----------

    internal static GameObject Load(string folder, string file)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{file}.fbx");
        if (go == null) Debug.LogError($"Missing {folder}/{file}.fbx");
        return go;
    }

    // מותח מודל לגודל מדויק (x, y, z), עם הבסיס על y = 0 ובמרכז. מחזיר את ה-Transform המותח
    internal static Transform Fit(GameObject fbx, Transform parent, Vector3 size)
    {
        var holder = new GameObject(fbx.name).transform;
        holder.SetParent(parent, false);
        var scaler = new GameObject("Scale").transform;
        scaler.SetParent(holder, false);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.transform.SetParent(scaler, false);
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        // מודדים כשה-holder במקור ובלי סיבוב, כדי שהמידות יהיו בצירים של המשבצת
        var savedParent = holder.parent;
        holder.SetParent(null, false);
        holder.position = Vector3.zero; holder.rotation = Quaternion.identity;
        var b = Bounds(inst);
        scaler.localScale = new Vector3(size.x / Mathf.Max(0.001f, b.size.x), size.y / Mathf.Max(0.001f, b.size.y), size.z / Mathf.Max(0.001f, b.size.z));
        b = Bounds(inst);
        inst.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        holder.SetParent(savedParent, false);
        holder.localPosition = Vector3.zero; holder.localRotation = Quaternion.identity;
        return holder;
    }

    internal static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    internal static void Box(Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        var t = Prim(PrimitiveType.Cube, parent, name, m);
        t.localPosition = pos; t.localScale = scale; t.localRotation = rot;
    }

    internal static Transform Prim(PrimitiveType type, Transform parent, string name, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>()); // בלי Collider: הקיר הבלתי נראה או ה-Trigger אחראים
        go.name = name;
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    internal static Material Mat(string name, Color c)
    {
        var path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Material Emissive(string name, Color c, float strength)
    {
        var m = Mat(name, c);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // עם None העורך מוחק את _EMISSION בשמירה הבאה
        m.SetColor("_EmissionColor", c * strength);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Save(GameObject root)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{root.name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    internal static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }
}
