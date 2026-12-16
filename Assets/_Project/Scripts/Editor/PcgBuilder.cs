using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// תפריט AwakeningAccident > Build Phase 2.5 + 3 (Movement + PCG)
// יוצר prefabs זמניים (placeholders), שני TileKits, וממלא את ערכי התנועה וה-PCG בשני הלילות.
public static class PcgBuilder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";

    [MenuItem("AwakeningAccident/Build Phase 2.5 + 3 (Movement + PCG)", false, 1)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root + "/TileKits");
        Folder(Root + "/Prefabs/Placeholders");

        // --- צעד 6.1: placeholders ---
        var grass = Mat("Ground_Grass", new Color(0.28f, 0.45f, 0.2f), 0f);
        var asphalt = Mat("Ground_Asphalt", new Color(0.32f, 0.32f, 0.34f), 0f);
        var green = Mat("Blocker_Green", new Color(0.2f, 0.55f, 0.22f), 0f);
        var barrier = Mat("Blocker_Barrier", new Color(0.85f, 0.35f, 0.25f), 0.2f);
        var yellow = Mat("Goal_Yellow", new Color(1f, 0.85f, 0.2f), 2f);
        var red = Mat("Hazard_Red", new Color(0.85f, 0.1f, 0.1f), 0.5f);

        var blockerPark = Blocker("Blocker_Cube", green, 0.5f); // שיח נמוך: הפעוט רואה מעליו את היעד
        var blockerBike = Blocker("Blocker_Barrier", barrier, 2f);
        var goal = Goal("Goal_Placeholder", yellow);
        var hazardPark = HazardPrefab("Hazard_Placeholder", red, 1.5f);
        var hazardBike = HazardPrefab("Hazard_Placeholder_Fast", red, 5f);

        // --- צעד 6.2: TileKits ---
        var park = Kit("Kit_Park", 3f, grass, blockerPark, goal, hazardPark);
        var bike = Kit("Kit_BikeTrack", 6f, asphalt, blockerBike, goal, hazardBike);

        // --- שלב 2.5 צעד 3 + שלב 3 צעד 6.3: ערכים לכל לילה ---
        var n1 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night1_70s.asset");
        n1.eyeHeight = 0.7f; n1.moveSpeed = 1.5f; n1.sprintSpeed = 2.2f;
        n1.speedChangeRate = 10f; n1.rotationSpeed = 1f; n1.jumpHeight = 0f;
        n1.seed = 1977; n1.tileKit = park;
        n1.generator = new GeneratorParams { width = 9, height = 7, hazards = 1, openRate = 0.15f, minPathLength = 11 };
        EditorUtility.SetDirty(n1);

        var n2 = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night2_80s.asset");
        n2.eyeHeight = 1.3f; n2.moveSpeed = 6f; n2.sprintSpeed = 9f;
        n2.speedChangeRate = 2f; n2.rotationSpeed = 0.6f; n2.jumpHeight = 0.6f;
        n2.seed = 1983; n2.tileKit = bike;
        n2.generator = new GeneratorParams { width = 16, height = 4, hazards = 2, openRate = 0.05f, minPathLength = 18 };
        EditorUtility.SetDirty(n2);
        AssetDatabase.SaveAssets();

        // --- שלב 2.5 צעד 2.4: חיבור מחדש של Fpc ---
        var scene = EditorSceneManager.OpenScene(GameScene);
        var nm = Object.FindFirstObjectByType<NightManager>();
        var ctrl = Object.FindFirstObjectByType<ThirdPersonController>(); // מאז שלב 4
        var so = new SerializedObject(nm);
        so.FindProperty("fpc").objectReferenceValue = ctrl;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Phase 2.5 + 3 built: movement per night, Kit_Park and Kit_BikeTrack, seeds 1977 / 1983. Press Play.");
    }

    static GameObject Blocker(string name, Material mat, float h)
    {
        var root = new GameObject(name);
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(cube.GetComponent<Collider>()); // ה-Wall הבלתי נראה הוא ההתנגשות
        cube.transform.SetParent(root.transform, false);
        cube.transform.localPosition = new Vector3(0, h / 2f, 0);
        cube.transform.localScale = new Vector3(2f, h, 2f);
        cube.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return Save(root);
    }

    static GameObject Goal(string name, Material mat)
    {
        var root = new GameObject(name);
        var col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 1f, 0); col.radius = 0.8f; col.height = 2f;
        root.AddComponent<GoalTrigger>();
        var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(cyl.GetComponent<Collider>());
        cyl.transform.SetParent(root.transform, false);
        cyl.transform.localPosition = new Vector3(0, 1f, 0);
        cyl.transform.localScale = new Vector3(1f, 1f, 1f);
        cyl.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return Save(root);
    }

    static GameObject HazardPrefab(string name, Material mat, float speed)
    {
        var root = new GameObject(name);
        var col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 1f, 0); col.radius = 0.5f; col.height = 2f;
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        root.AddComponent<Hazard>().speed = speed;
        var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Object.DestroyImmediate(cap.GetComponent<Collider>());
        cap.transform.SetParent(root.transform, false);
        cap.transform.localPosition = new Vector3(0, 1f, 0);
        cap.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return Save(root);
    }

    static GameObject Save(GameObject root)
    {
        var path = $"{Root}/Prefabs/Placeholders/{root.name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static TileKit Kit(string name, float cell, Material ground, GameObject blocker, GameObject goal, GameObject hazard)
    {
        var path = $"{Root}/TileKits/{name}.asset";
        var k = AssetDatabase.LoadAssetAtPath<TileKit>(path);
        if (k == null) { k = ScriptableObject.CreateInstance<TileKit>(); AssetDatabase.CreateAsset(k, path); }
        k.cellSize = cell; k.groundMaterial = ground;
        k.blockers = new[] { blocker };
        k.goalPrefab = goal; k.hazardPrefab = hazard;
        EditorUtility.SetDirty(k);
        return k;
    }

    static Material Mat(string name, Color c, float emission)
    {
        var path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", c * emission);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }
}
