using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// תפריט AwakeningAccident > Build Real Art (Kenney + Mixamo)
// בונה prefabs מהמודלים האמיתיים ומחליף אותם ב-TileKits. הקוד של המשחק לא משתנה.
public static class ArtBuilder
{
    const string Root = "Assets/_Project";
    const string Art = Root + "/Art";
    const string Out = Root + "/Prefabs/Art";

    [MenuItem("AwakeningAccident/Build Real Art (Kenney + Mixamo)", false, 2)]
    public static void Build()
    {
        Folder(Out);

        // --- לילה 1: עצים ושיחים (פעוט בגובה 0.7 מטר רואה מתחת לעצים ומעל השיחים) ---
        var park = new[]
        {
            Model("tree_oak", "Kenney/Nature", 4.5f, 0f), Model("tree_default", "Kenney/Nature", 4.5f, 0f),
            Model("tree_detailed", "Kenney/Nature", 4.5f, 0f), Model("tree_fat", "Kenney/Nature", 4f, 0f),
            Model("plant_bush", "Kenney/Nature", 0.5f, 0f), Model("plant_bushLarge", "Kenney/Nature", 0.55f, 0f),
            Model("plant_bushDetailed", "Kenney/Nature", 0.5f, 0f),
        };

        // --- לילה 2: גדרות ומחסומים, מתוחים לאורך משבצת של 6 מטר ---
        var track = new[]
        {
            Model("barrierRed", "Kenney/Racing", 1.2f, 5.4f), Model("barrierWhite", "Kenney/Racing", 1.2f, 5.4f),
            Model("barrierWall", "Kenney/Racing", 1.5f, 5.4f), Model("fenceStraight", "Kenney/Racing", 2f, 5.4f),
        };

        // --- ההורים מ-Mixamo, מנופפים ---
        var xbot = Character("XBot_Waving");
        var ybot = Character("YBot_Waving");
        var goalParents = Goal("Goal_Parents", (xbot, new Vector3(-0.6f, 0, 0)), (ybot, new Vector3(0.6f, 0, 0)));
        var goalDad = Goal("Goal_Dad", (xbot, Vector3.zero));

        var kitPark = AssetDatabase.LoadAssetAtPath<TileKit>(Root + "/TileKits/Kit_Park.asset");
        kitPark.blockers = park; kitPark.goalPrefab = goalParents;
        EditorUtility.SetDirty(kitPark);
        var kitBike = AssetDatabase.LoadAssetAtPath<TileKit>(Root + "/TileKits/Kit_BikeTrack.asset");
        kitBike.blockers = track; kitBike.goalPrefab = goalDad;
        EditorUtility.SetDirty(kitBike);
        AssetDatabase.SaveAssets();

        Debug.Log("Real art built: Kit_Park = Kenney trees/bushes + parents, Kit_BikeTrack = Kenney barriers/fences + dad. Press Play.");
    }

    // מודל סטטי: מנרמל לגובה יעד (ואם צריך גם לאורך יעד), עם הבסיס על הקרקע ובמרכז המשבצת
    static GameObject Model(string file, string folder, float height, float length)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/{folder}/{file}.fbx");
        var root = new GameObject(file);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.transform.SetParent(root.transform, false);
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        var b = Bounds(inst);
        float s = height / Mathf.Max(0.001f, b.size.y);
        if (length > 0f) s = Mathf.Min(length / Mathf.Max(b.size.x, b.size.z), height / Mathf.Max(0.001f, b.size.y));
        inst.transform.localScale *= s;
        b = Bounds(inst);
        inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        return Save(root);
    }

    static GameObject Character(string file)
    {
        var path = $"{Art}/Mixamo/{file}.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp.animationType != ModelImporterAnimationType.Generic || imp.clipAnimations.Length == 0)
        {
            imp.animationType = ModelImporterAnimationType.Generic;
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips) { c.loopTime = true; c.lockRootPositionXZ = true; c.keepOriginalPositionY = true; }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__preview"));
        var ctrlPath = $"{Out}/{file}.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath)
                   ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);

        var root = new GameObject(file);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        inst.transform.SetParent(root.transform, false);
        var anim = inst.GetComponent<Animator>() ? inst.GetComponent<Animator>() : inst.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        return Save(root);
    }

    // יעד: הדמויות + Trigger ו-GoalTrigger, כמו שה-TileKit דורש
    static GameObject Goal(string name, params (GameObject prefab, Vector3 pos)[] people)
    {
        var root = new GameObject(name);
        var col = root.AddComponent<CapsuleCollider>();
        col.isTrigger = true; col.center = new Vector3(0, 1f, 0); col.radius = 1.4f; col.height = 2.8f;
        root.AddComponent<GoalTrigger>();
        foreach (var (prefab, pos) in people)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = pos;
        }
        return Save(root);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject Save(GameObject root)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{root.name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }
}
