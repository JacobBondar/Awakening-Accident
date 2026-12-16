using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// תפריט AwakeningAccident > Build Phase 2 (Game Skeleton)
// הופך את סצנת שלב 1 לסצנת Game עם NightManager ושני לילות: 1977 ו-1983.
public static class GameBuilder
{
    const string Root = "Assets/_Project";
    const string OldScene = Root + "/Scenes/Night1_Prototype.unity";
    const string GameScene = Root + "/Scenes/Game.unity";
    const string Prefabs = Root + "/Prefabs";
    const string Nights = Root + "/Nights";
    const string Volumes = Root + "/Settings";

    [MenuItem("AwakeningAccident/Build Phase 2 (Game Skeleton)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Nights); Folder(Volumes);

        // --- צעד 3.1: שינוי שם הסצנה ל-Game ---
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScene) == null)
            AssetDatabase.MoveAsset(OldScene, GameScene);
        var scene = EditorSceneManager.OpenScene(GameScene);

        // --- צעד 3.2-3.4: Level_Night1 כ-Prefab ---
        var level1Path = Prefabs + "/Level_Night1.prefab";
        var oldLevel = Find("Level");
        if (oldLevel != null)
        {
            oldLevel.name = "Level_Night1";
            var goal = oldLevel.transform.Find("Goal").gameObject;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(goal); // GoalFlash שנמחק
            foreach (var a in goal.GetComponents<AudioSource>()) Object.DestroyImmediate(a);
            if (!goal.GetComponent<GoalTrigger>()) goal.AddComponent<GoalTrigger>();
            var kill = oldLevel.transform.Find("KillZone").gameObject;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(kill);
            if (!kill.GetComponent<KillZone>()) kill.AddComponent<KillZone>();
            var info = GetOrAdd<LevelInfo>(oldLevel);
            info.spawnPoint = oldLevel.transform.Find("SpawnPoint");
            PrefabUtility.SaveAsPrefabAsset(oldLevel, level1Path);
            Object.DestroyImmediate(oldLevel);
        }

        // --- צעד 3.5: Level_Night2, פריסה אחרת בצבעי ניאון ---
        var level2Path = Prefabs + "/Level_Night2.prefab";
        BuildLevel2(level2Path);

        // --- צעד 3.6: LevelRoot ---
        var levelRoot = Find("LevelRoot") ?? new GameObject("LevelRoot");

        // --- צעד 4: Volume Profiles ו-Night Profiles ---
        var vol1Path = Volumes + "/Night1_70s_Volume.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(vol1Path) == null)
            AssetDatabase.MoveAsset(Root + "/Scenes/Night1_70s.asset", vol1Path);
        var vol1 = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vol1Path);
        var vol2 = BuildVolume80s(Volumes + "/Night2_80s_Volume.asset");

        var night1 = NightAsset("Night1_70s", "1977", vol1, new Color(0.23f, 0.15f, 0.09f), 0.025f,
            new Color(1f, 0.75f, 0.5f), 0.6f, AssetDatabase.LoadAssetAtPath<GameObject>(level1Path));
        var night2 = NightAsset("Night2_80s", "1983", vol2, new Color(0.12f, 0.08f, 0.22f), 0.03f,
            new Color(0.75f, 0.6f, 1f), 0.55f, AssetDatabase.LoadAssetAtPath<GameObject>(level2Path));

        // --- צעד 5.1: Transition ---
        var flash = Find("Flash").GetComponent<Image>();
        flash.color = new Color(1, 1, 1, 0);
        var transGo = Find("Transition") ?? new GameObject("Transition");
        var src = GetOrAdd<AudioSource>(transGo);
        src.playOnAwake = false;
        var trans = GetOrAdd<TransitionEffect>(transGo);
        Set(trans, "flash", flash);
        Set(trans, "audioSource", src);

        var intro = Find("Intro").GetComponent<IntroSequence>();
        Set(intro, "topLid", Find("TopLid").GetComponent<RectTransform>());
        Set(intro, "bottomLid", Find("BottomLid").GetComponent<RectTransform>());
        Set(intro, "yearText", Find("YearText").GetComponent<TMPro.TMP_Text>());

        // --- צעד 5.2: NightManager ---
        var player = Find("PlayerCapsule");
        MonoBehaviour fpc = player.GetComponent("FirstPersonController") as MonoBehaviour;
        if (fpc == null) fpc = player.GetComponent<SimpleFirstPersonController>();
        var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);

        var nmGo = Find("NightManager") ?? new GameObject("NightManager");
        var nm = GetOrAdd<NightManager>(nmGo);
        var so = new SerializedObject(nm);
        var arr = so.FindProperty("nights");
        arr.arraySize = 2;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = night1;
        arr.GetArrayElementAtIndex(1).objectReferenceValue = night2;
        so.FindProperty("globalVolume").objectReferenceValue = Find("Global Volume").GetComponent<Volume>();
        so.FindProperty("sun").objectReferenceValue = sun;
        so.FindProperty("levelRoot").objectReferenceValue = levelRoot.transform;
        so.FindProperty("player").objectReferenceValue = player.GetComponent<CharacterController>();
        so.FindProperty("playerController").objectReferenceValue = fpc;
        so.FindProperty("intro").objectReferenceValue = intro;
        so.FindProperty("transition").objectReferenceValue = trans;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var list = EditorBuildSettings.scenes.Where(s => s.path != GameScene && s.path != OldScene).ToList();
        list.Insert(0, new EditorBuildSettingsScene(GameScene, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();

        Debug.Log("Phase 2 built: Game scene with Night1_70s (1977) and Night2_80s (1983). Press Play.");
    }

    static void BuildLevel2(string path)
    {
        var magenta = Mat("Neon_Magenta", new Color(0.85f, 0.2f, 0.6f), 0.4f);
        var cyan = Mat("Neon_Cyan", new Color(0.2f, 0.7f, 0.8f), 0.4f);
        var purple = Mat("Neon_Purple", new Color(0.4f, 0.25f, 0.7f), 0.3f);
        var goalMat = Mat("Goal_Glow_Pink", new Color(1f, 0.5f, 0.85f), 4f);
        var shadowMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Shadow_Black.mat");

        var root = new GameObject("Level_Night2");
        var t = root.transform;
        Box("StartPlatform", t, new Vector3(0, -0.5f, 0), new Vector3(6, 1, 6), purple);
        Box("Platform_1", t, new Vector3(3f, 0.25f, 5.5f), new Vector3(2.5f, 0.5f, 2.5f), magenta);
        Box("Platform_2", t, new Vector3(-0.5f, 0.75f, 9.5f), new Vector3(2.5f, 0.5f, 2.5f), cyan);
        Box("Platform_3", t, new Vector3(2.5f, 1.25f, 13.5f), new Vector3(2.5f, 0.5f, 2.5f), magenta);
        Box("Platform_4", t, new Vector3(-1f, 1.75f, 17.5f), new Vector3(2.5f, 0.5f, 2.5f), cyan);
        Box("Bridge", t, new Vector3(-1f, 1.75f, 23f), new Vector3(1.2f, 0.5f, 6f), purple);
        Box("Platform_5", t, new Vector3(2f, 1.75f, 29f), new Vector3(3f, 0.5f, 3f), magenta);
        Box("FinishPlatform", t, new Vector3(2f, 1.5f, 34.5f), new Vector3(5f, 1f, 5f), purple);

        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(t);
        spawn.position = new Vector3(0, 0.05f, -1.5f);

        var kill = Box("KillZone", t, new Vector3(0, -10, 20), new Vector3(200, 1, 200), null);
        kill.GetComponent<BoxCollider>().isTrigger = true;
        kill.GetComponent<MeshRenderer>().enabled = false;
        kill.AddComponent<KillZone>();

        var goal = Box("Goal", t, new Vector3(2f, 2.75f, 35.5f), new Vector3(1.5f, 1.5f, 1.5f), goalMat);
        goal.GetComponent<BoxCollider>().isTrigger = true;
        goal.AddComponent<GoalTrigger>();

        var shadow = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        shadow.name = "Shadow";
        shadow.transform.SetParent(t);
        shadow.transform.position = new Vector3(-12f, 4f, 48f);
        shadow.transform.localScale = new Vector3(1.2f, 2f, 1.2f);
        shadow.GetComponent<MeshRenderer>().sharedMaterial = shadowMat;
        Object.DestroyImmediate(shadow.GetComponent<Collider>());

        root.AddComponent<LevelInfo>().spawnPoint = spawn;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    static VolumeProfile BuildVolume80s(string path)
    {
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        Add<FilmGrain>(p).intensity.Override(0.35f);
        var dof = Add<DepthOfField>(p);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(10f);
        dof.gaussianEnd.Override(40f);
        var col = Add<ColorAdjustments>(p);
        col.saturation.Override(-10f);
        col.colorFilter.Override(new Color(1f, 0.75f, 0.95f));
        col.postExposure.Override(-0.1f);
        Add<ChromaticAberration>(p).intensity.Override(0.6f);
        Add<Bloom>(p).intensity.Override(2f);
        Add<Vignette>(p).intensity.Override(0.35f);
        AssetDatabase.SaveAssets();
        return p;
    }

    static NightProfile NightAsset(string name, string year, VolumeProfile vol, Color fog, float density,
        Color light, float intensity, GameObject level)
    {
        var path = $"{Nights}/{name}.asset";
        var n = AssetDatabase.LoadAssetAtPath<NightProfile>(path);
        if (n == null) { n = ScriptableObject.CreateInstance<NightProfile>(); AssetDatabase.CreateAsset(n, path); }
        n.yearLabel = year; n.volumeProfile = vol;
        n.fogColor = fog; n.fogDensity = density;
        n.lightColor = light; n.lightIntensity = intensity;
        n.levelPrefab = level;
        EditorUtility.SetDirty(n);
        return n;
    }

    static T Add<T>(VolumeProfile p) where T : VolumeComponent
    {
        var c = p.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    static Material Mat(string name, Color c, float emission)
    {
        var path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", c * emission);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

    static GameObject Find(string name) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name == name).Select(t => t.gameObject).FirstOrDefault();

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
