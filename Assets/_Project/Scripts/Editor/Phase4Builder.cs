using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// תפריט AwakeningAccident > Build Phase 4 (Third Person)
// שכבת LevelWalls, ייבוא Humanoid של Mixamo, PlayerLocomotion.controller, prefab של אופניים,
// ערכי דמות ומצלמה ב-NightProfiles, ומבנה השחקן והמצלמה בסצנה.
public static class Phase4Builder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";
    const string Mixamo = Root + "/Art/Mixamo";
    const string AnimDir = Mixamo + "/Anim";
    const string CharDir = Mixamo + "/Characters";
    const string KidPath = CharDir + "/Kid_Timmy.fbx";
    const string ControllerPath = Root + "/Animation/PlayerLocomotion.controller";
    const string BikePath = Root + "/Prefabs/Art/Bike.prefab";

    [MenuItem("AwakeningAccident/Build Phase 4 (Third Person)", false, -1)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // --- 4.1: שכבת קירות ---
        int wallsLayer = EnsureLayer("LevelWalls");

        // --- 4.7: ייבוא Humanoid ובקר אנימציה ---
        ImportHumanoid(KidPath, false, false);
        ExtractTextures(KidPath, CharDir + "/Kid_Timmy_Textures");
        RemapMaterials(KidPath, CharDir + "/Kid_Timmy_Textures", "Kid_Timmy");
        var idle = ImportClip("Idle", true);
        var walk = ImportClip("Walking", true);
        var run = ImportClip("Running", true);
        var jump = ImportClip("Jump", false);
        var sit = ImportClip("SittingIdle", true);
        var locomotion = BuildController(idle, walk, run, jump, sit);

        // --- 4.8: אופניים ---
        var bike = BuildBike();

        // --- 4.5 + 4.7: ערכים לכל לילה (ערכי המראה, התנועה וה-seeds לא משתנים) ---
        var kid = AssetDatabase.LoadAssetAtPath<GameObject>(KidPath);
        var n1 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night1_70s.asset");
        n1.characterPrefab = kid; n1.characterHeight = 0.85f; n1.vehiclePrefab = null;
        n1.cameraDistance = 2.2f; n1.shoulderOffset = 0.3f; n1.fieldOfView = 58f;
        EditorUtility.SetDirty(n1);
        var n2 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night2_80s.asset");
        n2.characterPrefab = kid; n2.characterHeight = 1.3f; n2.vehiclePrefab = bike;
        n2.cameraDistance = 4.5f; n2.shoulderOffset = 0.4f; n2.fieldOfView = 65f;
        EditorUtility.SetDirty(n2);
        AssetDatabase.SaveAssets();

        // --- 4.4 + 4.6: הסצנה ---
        var scene = EditorSceneManager.OpenScene(GameScene);
        var nm = Object.FindFirstObjectByType<NightManager>();
        var nmSo = new SerializedObject(nm);
        var cc = (CharacterController)nmSo.FindProperty("player").objectReferenceValue;
        var player = cc.gameObject;

        if (player.TryGetComponent(out SimpleFirstPersonController old)) Object.DestroyImmediate(old);
        if (!player.TryGetComponent(out ThirdPersonController tpc)) tpc = player.AddComponent<ThirdPersonController>();

        var body = player.transform.Find("Body");
        if (body != null) Object.DestroyImmediate(body.gameObject);

        var camGo = GameObject.FindWithTag("MainCamera");
        camGo.transform.SetParent(null, false);
        camGo.transform.SetSiblingIndex(1);
        if (!camGo.TryGetComponent(out ThirdPersonCamera tcam)) tcam = camGo.AddComponent<ThirdPersonCamera>();
        if (camGo.TryGetComponent(out Camera camera)) camera.nearClipPlane = 0.05f; // מקרוב בפתיחה
        if (camGo.TryGetComponent(out UniversalAdditionalCameraData urp)) urp.renderPostProcessing = true;

        var target = Child(player.transform, "CameraTarget");
        var visual = Child(player.transform, "Visual");
        target.localPosition = new Vector3(0, 0.85f * 0.9f, 0);

        var camSo = new SerializedObject(tcam);
        camSo.FindProperty("target").objectReferenceValue = target;
        camSo.FindProperty("collisionMask").intValue = (1 << wallsLayer) | (1 << 0); // LevelWalls + Default
        camSo.ApplyModifiedPropertiesWithoutUndo();

        var tpcSo = new SerializedObject(tpc);
        tpcSo.FindProperty("cameraTransform").objectReferenceValue = camGo.transform;
        tpcSo.FindProperty("cameraTarget").objectReferenceValue = target;
        tpcSo.ApplyModifiedPropertiesWithoutUndo();

        nmSo.FindProperty("fpc").objectReferenceValue = tpc;
        nmSo.FindProperty("cam").objectReferenceValue = tcam;
        nmSo.FindProperty("visual").objectReferenceValue = visual;
        nmSo.FindProperty("locomotion").objectReferenceValue = locomotion;
        nmSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Phase 4 built: third person controller + camera, Kid_Timmy (Humanoid), PlayerLocomotion, Bike on night 2. Press Play.");
    }

    // ---------- 4.1 ----------
    static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(p.stringValue)) continue;
            p.stringValue = name;
            tm.ApplyModifiedPropertiesWithoutUndo();
            return i;
        }
        Debug.LogError("No free layer for " + name);
        return 0;
    }

    // ---------- 4.7 ----------
    static void ImportHumanoid(string path, bool importAnimation, bool loop)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogError("Missing " + path); return; }
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = importAnimation;
        if (importAnimation)
        {
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.lockRootRotation = true;     // Bake Into Pose: הבקר מסובב, לא האנימציה
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = clips;
        }
        imp.SaveAndReimport();
    }

    // ה-FBX של Mixamo מגיע עם טקסטורות מוטמעות. מחלצים אותן לתיקייה כדי שהחומרים יקבלו צבע
    static void ExtractTextures(string path, string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp == null) return;
        Folder(folder);
        imp.ExtractTextures(folder);
        AssetDatabase.Refresh();
        imp.SaveAndReimport();
    }

    // חומר URP Lit משלנו עם הטקסטורות שחולצו, במקום החומרים המוטמעים שיוצאים לבנים
    static void RemapMaterials(string path, string texFolder, string matName)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp == null) return;
        var diffuse = FindTexture(texFolder, "Diffuse");
        var normal = FindTexture(texFolder, "Normal");
        if (normal != null)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal));
            if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        var mat = Mat(matName, Color.white);
        if (diffuse != null) mat.SetTexture("_BaseMap", diffuse);
        if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(mat);

        bool changed = false;
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
        {
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(m), mat);
            changed = true;
        }
        if (changed) imp.SaveAndReimport();
    }

    static Texture2D FindTexture(string folder, string contains)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.Contains(contains)) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static AnimationClip ImportClip(string file, bool loop)
    {
        var path = $"{AnimDir}/{file}.fbx";
        ImportHumanoid(path, true, loop);
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null) Debug.LogError("No clip in " + path);
        return clip;
    }

    static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip run,
        AnimationClip jump, AnimationClip sit)
    {
        Folder(Root + "/Animation");
        AssetDatabase.DeleteAsset(ControllerPath); // נבנה מחדש בכל הרצה, כדי שהתוצאה תהיה זהה
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Riding", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;

        // שמות מפורשים: הקליפים של Mixamo נקראים "mixamo.com"
        var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.name = "Locomotion";
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 1.4f);
        tree.AddChild(run, 4.5f);
        sm.defaultState = loco;

        var jumpState = sm.AddState("Jump");
        jumpState.motion = jump;
        var rideState = sm.AddState("Riding");
        rideState.motion = sit;

        var toJump = sm.AddAnyStateTransition(jumpState);
        toJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "Riding");
        toJump.canTransitionToSelf = false;
        toJump.hasExitTime = false;
        toJump.duration = 0.1f;

        var back = jumpState.AddTransition(loco);
        back.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        back.hasExitTime = true;
        back.exitTime = 0.25f;
        back.duration = 0.15f;

        var toRide = loco.AddTransition(rideState);
        toRide.AddCondition(AnimatorConditionMode.If, 0, "Riding");
        toRide.hasExitTime = false;
        toRide.duration = 0f;

        var fromRide = rideState.AddTransition(loco);
        fromRide.AddCondition(AnimatorConditionMode.IfNot, 0, "Riding");
        fromRide.hasExitTime = false;
        fromRide.duration = 0f;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // ---------- 4.8 ----------
    // אופניים מ-primitives, בקנה מידה של ילד בגובה 1.3 מ'. הקדמה לכיוון +Z, כמו הדמות.
    static GameObject BuildBike()
    {
        var frameMat = Mat("Bike_Frame", new Color(0.75f, 0.12f, 0.1f));
        var tireMat = Mat("Bike_Tire", new Color(0.06f, 0.06f, 0.06f));
        var metalMat = Mat("Bike_Metal", new Color(0.7f, 0.7f, 0.72f));

        const float r = 0.24f, wheelBase = 0.82f;
        var root = new GameObject("Bike");
        var front = Wheel(root.transform, "WheelFront", new Vector3(0, r, wheelBase / 2f), r, tireMat, metalMat);
        var rear = Wheel(root.transform, "WheelRear", new Vector3(0, r, -wheelBase / 2f), r, tireMat, metalMat);

        // שלדה. האוכף נמוך וקרוב למרכז, מתחת לאגן של הדמות בתנוחת ישיבה
        Box(root.transform, "TopTube", new Vector3(0, 0.42f, 0.06f), new Vector3(0.04f, 0.04f, 0.6f), Quaternion.Euler(-4f, 0, 0), frameMat);
        Box(root.transform, "DownTube", new Vector3(0, 0.32f, 0.14f), new Vector3(0.045f, 0.045f, 0.5f), Quaternion.Euler(-22f, 0, 0), frameMat);
        Box(root.transform, "SeatTube", new Vector3(0, 0.33f, -0.12f), new Vector3(0.04f, 0.22f, 0.04f), Quaternion.Euler(-12f, 0, 0), frameMat);
        Box(root.transform, "ChainStay", new Vector3(0, r, -0.23f), new Vector3(0.05f, 0.035f, 0.38f), Quaternion.identity, frameMat);
        Box(root.transform, "SeatStay", new Vector3(0, 0.33f, -0.28f), new Vector3(0.035f, 0.035f, 0.3f), Quaternion.Euler(25f, 0, 0), frameMat);
        Box(root.transform, "Fork", new Vector3(0, 0.38f, 0.38f), new Vector3(0.035f, 0.34f, 0.035f), Quaternion.Euler(12f, 0, 0), frameMat);
        Box(root.transform, "Seat", new Vector3(0, 0.46f, -0.1f), new Vector3(0.14f, 0.05f, 0.22f), Quaternion.identity, tireMat);
        Box(root.transform, "Stem", new Vector3(0, 0.56f, 0.34f), new Vector3(0.035f, 0.16f, 0.035f), Quaternion.identity, metalMat);
        Box(root.transform, "Handlebar", new Vector3(0, 0.63f, 0.3f), new Vector3(0.5f, 0.03f, 0.03f), Quaternion.identity, metalMat);
        Box(root.transform, "Crank", new Vector3(0, r + 0.02f, 0.06f), new Vector3(0.3f, 0.03f, 0.03f), Quaternion.identity, metalMat);

        var wheels = root.AddComponent<BikeWheels>();
        var so = new SerializedObject(wheels);
        var arr = so.FindProperty("wheels");
        arr.arraySize = 2;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = front;
        arr.GetArrayElementAtIndex(1).objectReferenceValue = rear;
        so.FindProperty("wheelRadius").floatValue = r;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, BikePath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // גלגל: ציר שמסתובב סביב X, צילינדר שטוח + חישורים כדי שרואים את הסיבוב
    static Transform Wheel(Transform parent, string name, Vector3 pos, float r, Material tire, Material metal)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pos;
        var disc = Prim(PrimitiveType.Cylinder, pivot, "Tire", tire);
        disc.localRotation = Quaternion.Euler(0, 0, 90f);
        disc.localScale = new Vector3(r * 2f, 0.025f, r * 2f);
        for (int i = 0; i < 3; i++)
        {
            var spoke = Prim(PrimitiveType.Cube, pivot, "Spoke" + i, metal);
            spoke.localRotation = Quaternion.Euler(i * 60f, 0, 0);
            spoke.localScale = new Vector3(0.06f, r * 1.9f, 0.025f);
        }
        return pivot;
    }

    static void Box(Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
    {
        var t = Prim(PrimitiveType.Cube, parent, name, m);
        t.localPosition = pos; t.localScale = scale; t.localRotation = rot;
    }

    static Transform Prim(PrimitiveType type, Transform parent, string name, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>()); // בלי Collider: הבקר אחראי על ההתנגשות
        go.name = name;
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    static Material Mat(string name, Color c)
    {
        var path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) return t;
        t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }
}
