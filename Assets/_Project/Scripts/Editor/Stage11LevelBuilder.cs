using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// שלב 11: ערכות השלבים. Colliders שמתאימים למה שרואים (A2), וקירות בלי פאות חופפות (A7). אפשר להריץ שוב ושוב.
public static class Stage11LevelBuilder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Art";
    const string Racing = Root + "/Art/Kenney/Racing";
    const string Nature = Root + "/Art/Kenney/Nature";

    [MenuItem("AwakeningAccident/Stage 11/Build Level Kits")]
    public static void Build()
    {
        int props = EnsureLayer("LevelProps");

        // לילה 1: גזע לכל עץ, ושיחים לאורך צדי המשבצת
        var park = Kit("Kit_Park");
        foreach (var t in park.blockers.Where(b => b.name.StartsWith("tree"))) AddTrunk(t, props);
        var hedges = new[] { Hedge("Edge_Hedge1", 1, props), Hedge("Edge_Hedge2", 2, props), Hedge("Edge_Hedge3", 3, props) };
        Set("Kit_Park", TileKit.BlockStyle.TreeNiche, hedges);

        // לילה 2: מחסומים רק לאורך הגבול
        var barriers = new[]
        {
            Barrier("Edge_BarrierWall", "barrierWall", 1, 1.2f, 0.6f, props), Barrier("Edge_BarrierRed", "barrierRed", 3, 1.2f, 0.8f, props),
            Barrier("Edge_BarrierWhite", "barrierWhite", 3, 1.2f, 0.8f, props),
        };
        Set("Kit_BikeTrack", TileKit.BlockStyle.EdgeBarrier, barriers);

        // לילות 3-6: יוחלפו בהמשך. בניינים לא מלבניים מקבלים את ה-Mesh שלהם
        Set("Kit_School", TileKit.BlockStyle.Solid, null);
        Set("Kit_Office", TileKit.BlockStyle.Solid, null);
        foreach (var name in new[] { "Kit_City", "Kit_Suburb" })
        {
            Set(name, TileKit.BlockStyle.ModelMesh, null);
            foreach (var b in Kit(name).blockers) MakeReadable(b); // MeshCollider שנוצר בזמן ריצה בבילד צריך Mesh קריא
        }
        // A7: בפינות, קצה של קיר אחד ישב באותו מישור כמו הפנים של הקיר הסמוך. מקצרים שניים מארבעת הקירות
        foreach (var w in new[] { "School_Wall", "School_Window", "School_WindowSlide", "Office_Wall", "Office_Window" }) ShortenFaces(w, 3f, 0.2f);
        ShortenFaces("Office_Cubicle", 3f, 0.15f);
        ShortenFaces("Suburb_FencedTree", 4f, 0.15f);

        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 level kits built");
    }

    // השחקן בשכבה Ignore Raycast: אחרת ה-SphereCast של המצלמה פוגע בקפסולה של השחקן עצמו והמצלמה קופצת פנימה
    [MenuItem("AwakeningAccident/Stage 11/Build Scene Layers")]
    public static void BuildScene()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Root + "/Scenes/Game.unity");
        var player = GameObject.FindWithTag("Player");
        player.layer = LayerMask.NameToLayer("Ignore Raycast");
        var so = new SerializedObject(Object.FindFirstObjectByType<ThirdPersonCamera>());
        so.FindProperty("collisionMask").intValue = 1 | (1 << LayerMask.NameToLayer("LevelWalls"));
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("Stage 11 scene layers built");
    }

    static TileKit Kit(string name) => AssetDatabase.LoadAssetAtPath<TileKit>($"{Root}/TileKits/{name}.asset");

    static void Set(string name, TileKit.BlockStyle style, GameObject[] edges)
    {
        var k = Kit(name);
        k.blockStyle = style; k.edgePrefabs = edges;
        EditorUtility.SetDirty(k);
    }

    // מודד את רדיוס הגזע מהקודקודים בגובה 0.2-1.0 מ', ומוסיף קפסולה ל-prefab
    static void AddTrunk(GameObject prefab, int layer)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        var root = PrefabUtility.LoadPrefabContents(path);
        float r = 0f; Vector3 sum = Vector3.zero; int n = 0;
        var pts = new List<Vector3>();
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles;
            // חותכים את המשולשים במישור גובה 0.5 מ', כי לגזע Low Poly אין בהכרח קודקודים בגובה הזה
            for (int i = 0; i < t.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = mf.transform.TransformPoint(v[t[i + e]]), b = mf.transform.TransformPoint(v[t[i + (e + 1) % 3]]);
                    if ((a.y - 0.5f) * (b.y - 0.5f) >= 0f) continue;
                    var p = Vector3.Lerp(a, b, (0.5f - a.y) / (b.y - a.y)); p.y = 0f;
                    pts.Add(p); sum += p; n++;
                }
        }
        Vector3 c = n > 0 ? sum / n : Vector3.zero;
        foreach (var p in pts) r = Mathf.Max(r, (p - c).magnitude);
        if (!root.TryGetComponent(out CapsuleCollider col)) col = root.AddComponent<CapsuleCollider>();
        col.radius = Mathf.Clamp(r * 0.95f, 0.1f, 0.8f); col.height = 3f; col.center = c + Vector3.up * 1.5f;
        root.layer = layer;
        Debug.Log($"trunk {prefab.name}: radius {col.radius:0.00} at {c.x:0.00},{c.z:0.00}");
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // שורת שיחים באורך משבצת של 3 מ'
    static GameObject Hedge(string name, int seed, int layer)
    {
        var rng = new System.Random(seed);
        var models = new[] { "plant_bush", "plant_bushLarge", "plant_bushDetailed" };
        var root = new GameObject(name);
        for (int i = 0; i < 6; i++)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Nature}/{models[rng.Next(3)]}.fbx");
            float h = 0.52f + (float)rng.NextDouble() * 0.1f;
            var b = Phase6Builder.Fit(fbx, root.transform, new Vector3(0.75f, h, 0.75f));
            b.localPosition = new Vector3(-1.25f + i * 0.5f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.08f);
            b.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        }
        return Edge(root, new Vector3(3.02f, 0.55f, 0.5f), layer);
    }

    // קטע מחסומים באורך משבצת של 6 מ'
    static GameObject Barrier(string name, string model, int count, float height, float depth, int layer)
    {
        var root = new GameObject(name);
        float len = 6f / count;
        for (int i = 0; i < count; i++)
        {
            var b = Phase6Builder.Fit(Phase6Builder.Load(Racing, model), root.transform, new Vector3(len, height, depth));
            b.localPosition = new Vector3(-3f + len * (i + 0.5f), 0f, 0f);
        }
        return Edge(root, new Vector3(6.02f, height, depth), layer);
    }

    static GameObject Edge(GameObject root, Vector3 size, int layer)
    {
        var box = root.AddComponent<BoxCollider>();
        box.size = size; box.center = Vector3.up * size.y / 2f;
        root.layer = layer;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{root.name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void ShortenFaces(string prefab, float cell, float thickness)
    {
        string path = $"{Out}/{prefab}.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        foreach (var face in new[] { "Face1", "Face3" })
            root.transform.Find(face).GetChild(0).localScale = new Vector3((cell - 2f * thickness) / cell, 1f, 1f);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static void MakeReadable(GameObject prefab)
    {
        foreach (var path in prefab.GetComponentsInChildren<MeshFilter>().Select(m => AssetDatabase.GetAssetPath(m.sharedMesh)).Distinct())
            if (AssetImporter.GetAtPath(path) is ModelImporter imp && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
    }

    public static int EnsureLayer(string name)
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
}
