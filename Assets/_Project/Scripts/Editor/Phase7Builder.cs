using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// תפריט AwakeningAccident > Build Phase 7 (Accident)
// ליל 7 בנוי ביד: Level_Accident (כביש 150 מ' בלילה, מעקות, עמודי תאורה, גשם, פנסים ו-AccidentSequence),
// NightProfile בשם Night7_Accident ("The Night") עם Volume Profile משלו, ו-7 לילות ב-NightManager.
// בנוסף (מעבר משלב 6): החבר של לילה 4 הוא Leonard מ-Mixamo שמנופף, במקום Y Bot.
public static class Phase7Builder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";
    const string Art = Root + "/Art";
    const string Out = Root + "/Prefabs/Art";
    const string Racing = Art + "/Kenney/Racing";
    const string LevelPath = Root + "/Prefabs/Level_Accident.prefab";

    const float RoadLength = 150f;
    const float RoadWidth = 8f;
    const float TriggerAt = 100f;
    const float LightEvery = 20f;

    [MenuItem("AwakeningAccident/Build Phase 7 (Accident)", false, -3)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Phase6Builder.Folder(Out);

        // --- מעבר משלב 6: החבר בלילה 4 ---
        var leonard = Waving("Leonard_Waving", 1.8f);
        if (leonard != null) Phase6Builder.GoalPeople("Goal_Friend", 1.4f, (leonard, Vector3.zero));

        // --- ליל 7 ---
        var level = BuildLevel();
        var vol = Volume("Night7_Accident_Volume");
        var n6 = AssetDatabase.LoadAssetAtPath<NightProfile>($"{Root}/Nights/Night6_20s.asset");
        var n7 = Night("Night7_Accident", n6, vol, level);
        AssetDatabase.SaveAssets();

        // --- הסצנה: 7 לילות ---
        var scene = EditorSceneManager.OpenScene(GameScene);
        var nm = Object.FindFirstObjectByType<NightManager>();
        var so = new SerializedObject(nm);
        var arr = so.FindProperty("nights");
        // OpenScene פורק נכסים שרק משתנים מקומיים מחזיקים, לכן טוענים שוב לפי נתיב
        var nights = new[] { "Night1_70s", "Night2_80s", "Night3_90s", "Night4_00s", "Night5_10s", "Night6_20s", "Night7_Accident" }
            .Select(n => AssetDatabase.LoadAssetAtPath<NightProfile>($"{Root}/Nights/{n}.asset")).ToArray();
        arr.arraySize = nights.Length;
        for (int i = 0; i < nights.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = nights[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        if (nights.Any(n => n == null)) Debug.LogError("Phase 7: a NightProfile is missing");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Phase 7 built: Level_Accident, Night7_Accident (The Night), 7 nights; Goal_Friend = Leonard waving. Press Play.");
    }

    // ---------- החבר: דמות Mixamo מנופפת (Generic, לולאה, Animator Controller משלה) ----------

    static GameObject Waving(string file, float height)
    {
        var path = $"{Art}/Mixamo/{file}.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogError("Missing " + path); return null; }
        if (imp.animationType != ModelImporterAnimationType.Generic || imp.clipAnimations.Length == 0)
        {
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips) { c.loopTime = true; c.lockRootPositionXZ = true; c.keepOriginalPositionY = true; }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }
        var texFolder = $"{Art}/Mixamo/{file}_Textures";
        if (!AssetDatabase.IsValidFolder(texFolder))
        {
            Phase6Builder.Folder(texFolder);
            imp.ExtractTextures(texFolder);
            AssetDatabase.Refresh();
            imp.SaveAndReimport();
        }
        Phase6Builder.RemapMaterials(path, texFolder, file);

        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null) { Debug.LogError("No clip in " + path); return null; }
        var ctrl = Phase6Builder.SingleClipController(file, "Waving", clip);

        var root = new GameObject(file);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        inst.transform.SetParent(root.transform, false);
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var b = Phase6Builder.Bounds(inst);
        inst.transform.localScale = Vector3.one * (height / Mathf.Max(0.001f, b.size.y));
        b = Phase6Builder.Bounds(inst);
        inst.transform.localPosition = new Vector3(0f, -b.min.y, 0f);
        if (!inst.TryGetComponent(out Animator anim)) anim = inst.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return Save(root, $"{Out}/{file}.prefab");
    }

    // ---------- Level_Accident ----------

    static GameObject BuildLevel()
    {
        var asphalt = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Ground_Asphalt.mat");
        var verge = Phase6Builder.Mat("Ground_NightVerge", new Color(0.05f, 0.06f, 0.05f));
        var line = Phase6Builder.Mat("Road_Line", new Color(0.8f, 0.8f, 0.75f));
        var carBody = Phase6Builder.Mat("Car_Night", new Color(0.04f, 0.04f, 0.05f));
        var glow = Phase6Builder.Emissive("Headlight_Glow", new Color(1f, 0.97f, 0.88f), 40f);
        var lampGlow = Phase6Builder.Emissive("Streetlamp_Glow", new Color(1f, 0.78f, 0.5f), 4f);
        var rainMat = RainMaterial();
        int walls = LayerMask.NameToLayer("LevelWalls");

        var root = new GameObject("Level_Accident");
        var info = root.AddComponent<LevelInfo>(); // route ריק: שלב ידני

        // קרקע: שוליים כהים, וכביש במקטעים של 10 מ' (כל מקטע מקבל את האורות הקרובים אליו)
        Ground(root.transform, "Verge", new Vector3(0, -0.12f, RoadLength / 2f), new Vector3(60f, 0.2f, RoadLength + 40f), verge);
        var road = new GameObject("Road").transform;
        road.SetParent(root.transform, false);
        for (float z = -10f; z < RoadLength + 10f; z += 10f)
            Ground(road, "Road", new Vector3(0, -0.1f, z + 5f), new Vector3(RoadWidth, 0.2f, 10f), asphalt);
        var lines = new GameObject("LaneDashes").transform;
        lines.SetParent(root.transform, false);
        for (float z = 0f; z < RoadLength + 10f; z += 6f)
            Phase6Builder.Box(lines, "Dash", new Vector3(0, 0.005f, z), new Vector3(0.15f, 0.01f, 3f), Quaternion.identity, line);

        // מעקות משני הצדדים (Kenney Racing rail), ממתחילת הכביש עד הסוף
        var rail = Phase6Builder.Load(Racing, "rail");
        var rails = new GameObject("Guardrails").transform;
        rails.SetParent(root.transform, false);
        const float railPiece = 5f;
        foreach (var side in new[] { -1f, 1f })
            for (float z = -10f; z < RoadLength + 10f; z += railPiece)
            {
                var piece = AlongZ(rail, rails, railPiece, 0.8f, 0.3f);
                piece.localPosition = new Vector3(side * (RoadWidth / 2f + 0.6f), 0f, z + railPiece / 2f);
            }

        // קירות בלתי נראים: הצדדים, מאחורי ההתחלה ואחרי הסוף
        Wall(root.transform, new Vector3(-(RoadWidth / 2f + 0.9f), 1.5f, RoadLength / 2f), new Vector3(0.4f, 3f, RoadLength + 30f), walls);
        Wall(root.transform, new Vector3(RoadWidth / 2f + 0.9f, 1.5f, RoadLength / 2f), new Vector3(0.4f, 3f, RoadLength + 30f), walls);
        Wall(root.transform, new Vector3(0, 1.5f, -6f), new Vector3(RoadWidth + 2f, 3f, 0.4f), walls);
        Wall(root.transform, new Vector3(0, 1.5f, RoadLength + 6f), new Vector3(RoadWidth + 2f, 3f, 0.4f), walls);

        // עמודי תאורה כל 20 מ' (Kenney Racing lightPostModern), עם Spot Light שמאיר את הכביש
        var post = Phase6Builder.Load(Racing, "lightPostModern");
        var posts = new GameObject("Streetlights").transform;
        posts.SetParent(root.transform, false);
        int n = 0;
        for (float z = 0f; z <= RoadLength; z += LightEvery, n++)
        {
            float side = n % 2 == 0 ? 1f : -1f; // לסירוגין: פעם ימין ופעם שמאל
            var holder = new GameObject("Streetlight").transform;
            holder.SetParent(posts, false);
            holder.localPosition = new Vector3(side * (RoadWidth / 2f + 1.4f), 0f, z);
            // העמוד על הנקודה, והזרוע פונה אל הכביש
            Vector3 tip = Post(post, holder, 6.5f, new Vector3(-side, 0f, 0f));
            var head = new GameObject("Lamp").AddComponent<Light>();
            head.transform.SetParent(holder, false);
            head.transform.localPosition = tip + Vector3.down * 0.2f;
            head.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            head.type = LightType.Spot; head.spotAngle = 90f; head.innerSpotAngle = 40f; head.range = 16f; head.intensity = 80f;
            head.color = new Color(1f, 0.75f, 0.45f);
            head.shadows = LightShadows.None;
            var bulb = Phase6Builder.Prim(PrimitiveType.Sphere, holder, "Bulb", lampGlow);
            bulb.localPosition = tip;
            bulb.localScale = new Vector3(0.4f, 0.12f, 0.4f);
        }

        // גשם: נע עם השחקן (AccidentSequence)
        var rain = Rain(root.transform, rainMat);

        // נקודת התחלה, מבט לאורך הכביש
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root.transform, false);
        spawn.localPosition = new Vector3(0f, 0f, 3f);
        info.spawnPoint = spawn;

        // הפנסים: גוף כהה, שני קוואדים זוהרים ושני Spot Lights. מתחילים כבויים בקצה הכביש
        var carStart = new GameObject("CarStart").transform;
        carStart.SetParent(root.transform, false);
        carStart.localPosition = new Vector3(0f, 0f, RoadLength);
        var car = new GameObject("Headlights").transform;
        car.SetParent(root.transform, false);
        car.localPosition = carStart.localPosition;
        car.localRotation = Quaternion.Euler(0f, 180f, 0f);
        Phase6Builder.Box(car, "Body", new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.7f, 4.2f), Quaternion.identity, carBody);
        Phase6Builder.Box(car, "Cabin", new Vector3(0, 1.15f, -0.4f), new Vector3(1.6f, 0.5f, 2f), Quaternion.identity, carBody);
        foreach (var x in new[] { -0.6f, 0.6f })
        {
            var q = Phase6Builder.Prim(PrimitiveType.Quad, car, "Glow", glow);
            q.localPosition = new Vector3(x, 0.65f, 2.12f);
            q.localRotation = Quaternion.Euler(0f, 180f, 0f); // הקוואד פונה קדימה (אל השחקן)
            q.localScale = new Vector3(0.6f, 0.35f, 1f);
            if (q.TryGetComponent(out MeshRenderer mr)) mr.shadowCastingMode = ShadowCastingMode.Off;
            var spot = new GameObject("Beam").AddComponent<Light>();
            spot.transform.SetParent(car, false);
            spot.transform.localPosition = new Vector3(x, 0.7f, 2.2f);
            spot.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            spot.type = LightType.Spot; spot.spotAngle = 50f; spot.innerSpotAngle = 20f; spot.range = 60f; spot.intensity = 40f;
            spot.color = new Color(1f, 0.97f, 0.88f);
            spot.shadows = LightShadows.None;
        }
        var horn = car.gameObject.AddComponent<AudioSource>();
        horn.playOnAwake = false; horn.loop = false; horn.spatialBlend = 0.5f; horn.volume = 1f; horn.minDistance = 10f; horn.maxDistance = 200f;

        // Trigger במטר ה-100 ו-AccidentSequence
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.5f, TriggerAt);
        trigger.size = new Vector3(RoadWidth, 3f, 1.5f);
        var seq = root.AddComponent<AccidentSequence>();
        var so = new SerializedObject(seq);
        so.FindProperty("car").objectReferenceValue = car;
        so.FindProperty("carStart").objectReferenceValue = carStart;
        so.FindProperty("rain").objectReferenceValue = rain;
        so.FindProperty("hornSource").objectReferenceValue = horn;
        so.ApplyModifiedPropertiesWithoutUndo();

        return Save(root, LevelPath);
    }

    static void Ground(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); // עם Collider: הולכים עליו
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    static void Wall(Transform parent, Vector3 pos, Vector3 size, int layer)
    {
        var w = new GameObject("Wall");
        w.transform.SetParent(parent, false);
        w.transform.localPosition = pos;
        w.AddComponent<BoxCollider>().size = size;
        if (layer >= 0) w.layer = layer; // המצלמה מתקרבת כשיש קיר מאחוריה
    }

    // מודל שהציר הארוך שלו לאורך Z (הכביש), באורך, גובה ועומק נתונים
    static Transform AlongZ(GameObject fbx, Transform parent, float length, float height, float depth)
    {
        var probe = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        var b = Phase6Builder.Bounds(probe);
        Object.DestroyImmediate(probe);
        var turn = new GameObject(fbx.name).transform;
        turn.SetParent(parent, false);
        bool longX = b.size.x >= b.size.z;
        var fit = Phase6Builder.Fit(fbx, turn, longX ? new Vector3(length, height, depth) : new Vector3(depth, height, length));
        if (longX) fit.localRotation = Quaternion.Euler(0f, 90f, 0f);
        return turn;
    }

    // עמוד תאורה בסקייל אחיד לגובה נתון: בסיס העמוד בדיוק על ה-holder, והזרוע מסובבת לכיוון armDir (בעולם).
    // מחזיר את קצה הזרוע (למעלה), במרחב של ה-holder
    static Vector3 Post(GameObject fbx, Transform holder, float height, Vector3 armDir)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.transform.SetParent(holder, false);
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var b = Phase6Builder.Bounds(inst);
        inst.transform.localScale *= height / Mathf.Max(0.001f, b.size.y);

        // הבסיס: מרכז הקודקודים ב-20% התחתונים (העמוד). הזרוע: מהבסיס אל מרכז הקודקודים ב-20% העליונים
        var verts = WorldVertices(inst);
        float minY = verts.Min(v => v.y), maxY = verts.Max(v => v.y), h = maxY - minY;
        Vector3 baseC = Avg(verts.Where(v => v.y < minY + h * 0.2f));
        Vector3 topC = Avg(verts.Where(v => v.y > maxY - h * 0.2f));
        Vector3 arm = topC - baseC; arm.y = 0f;
        if (arm.sqrMagnitude > 0.01f)
        {
            float angle = Vector3.SignedAngle(arm, armDir, Vector3.up);
            inst.transform.RotateAround(new Vector3(baseC.x, 0f, baseC.z), Vector3.up, angle);
            baseC = Quaternion.Euler(0f, angle, 0f) * (baseC - new Vector3(baseC.x, 0f, baseC.z)) + new Vector3(baseC.x, 0f, baseC.z);
        }
        inst.transform.position += new Vector3(holder.position.x - baseC.x, holder.position.y - minY, holder.position.z - baseC.z);
        float reach = Mathf.Max(0.5f, arm.magnitude * 1.6f); // מרכז הקודקודים העליונים בערך באמצע הזרוע
        return holder.InverseTransformDirection(armDir.normalized) * reach + Vector3.up * (height - 0.15f);
    }

    static System.Collections.Generic.List<Vector3> WorldVertices(GameObject go)
    {
        var list = new System.Collections.Generic.List<Vector3>();
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            foreach (var v in mf.sharedMesh.vertices) list.Add(mf.transform.TransformPoint(v));
        }
        if (list.Count == 0) list.Add(go.transform.position);
        return list;
    }

    static Vector3 Avg(System.Collections.Generic.IEnumerable<Vector3> vs)
    {
        Vector3 sum = Vector3.zero; int k = 0;
        foreach (var v in vs) { sum += v; k++; }
        return k > 0 ? sum / k : Vector3.zero;
    }

    static Transform Rain(Transform parent, Material mat)
    {
        var go = new GameObject("Rain");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 14f, 3f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 2f;
        main.startLifetime = 1.3f;
        main.startSpeed = 14f;
        main.startSize = 0.018f;
        main.startColor = new Color(0.7f, 0.75f, 0.85f, 0.45f);
        main.maxParticles = 8000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = true;

        var emission = ps.emission;
        emission.rateOverTime = 4000f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(36f, 36f, 0.1f);
        shape.rotation = new Vector3(90f, 0f, 0f); // ה-Z של הקופסה פונה למטה: הטיפות נופלות

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.03f;
        r.lengthScale = 1f;
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    static Material RainMaterial()
    {
        var path = $"{Root}/Materials/Rain_Drop.mat";
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetFloat("_Surface", 1f); // Transparent
        m.SetFloat("_Blend", 0f);   // Alpha
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.75f, 0.8f, 0.9f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- NightProfile ו-Volume ----------

    // כחול-שחור: Film Grain 0.15, ‏Vignette 0.5, רוויה נמוכה ופילטר כחול, ו-Bloom בשביל הפנסים
    static VolumeProfile Volume(string name)
    {
        var path = $"{Root}/Settings/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        Phase6Builder.Add<FilmGrain>(p).intensity.Override(0.15f);
        Phase6Builder.Add<Vignette>(p).intensity.Override(0.5f);
        var color = Phase6Builder.Add<ColorAdjustments>(p);
        color.saturation.Override(-25f);
        color.colorFilter.Override(new Color(0.72f, 0.8f, 1f));
        color.postExposure.Override(-0.3f);
        var bloom = Phase6Builder.Add<Bloom>(p);
        bloom.intensity.Override(1.5f);
        bloom.threshold.Override(0.9f);
        AssetDatabase.SaveAssets();
        return p;
    }

    // הדמות, התנועה והמצלמה כמו בלילה 6. בלי PCG (tileKit ריק) ובלי צל אוטומטי (shadowDistance 0)
    static NightProfile Night(string name, NightProfile like, VolumeProfile vol, GameObject level)
    {
        var path = $"{Root}/Nights/{name}.asset";
        var n = AssetDatabase.LoadAssetAtPath<NightProfile>(path);
        if (n == null) { n = ScriptableObject.CreateInstance<NightProfile>(); AssetDatabase.CreateAsset(n, path); }
        n.yearLabel = "The Night";
        n.volumeProfile = vol;
        n.fogColor = new Color(0.02f, 0.03f, 0.06f);
        n.fogDensity = 0.04f;
        n.lightColor = new Color(0.4f, 0.5f, 0.8f);
        n.lightIntensity = 0.08f;
        n.moveSpeed = like.moveSpeed; n.sprintSpeed = like.sprintSpeed; n.speedChangeRate = like.speedChangeRate;
        n.rotationSpeed = like.rotationSpeed; n.jumpHeight = like.jumpHeight;
        n.characterPrefab = like.characterPrefab; n.characterHeight = like.characterHeight; n.vehiclePrefab = null;
        n.cameraDistance = like.cameraDistance; n.shoulderOffset = like.shoulderOffset; n.fieldOfView = like.fieldOfView;
        n.shadowDistance = 0f; // הצל של הלילה הזה בשליטת AccidentSequence
        n.levelPrefab = level;
        n.tileKit = null;
        n.seed = 0;
        EditorUtility.SetDirty(n);
        return n;
    }

    static GameObject Save(GameObject root, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
