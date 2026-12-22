using System.Linq;
using UnityEditor;
using UnityEngine;

// שלב 11 (A8): אדם אחד בכל הגילים. Bryce ו-Ch33 בנויים על אותו פנים של Mixamo, אז הם הגיבור הצעיר והמבוגר.
// הטקסטורות ב-Hero_Textures הן עותקים ערוכים (בלי קעקועים ובלי הדפס). המקוריות לא השתנו.
public static class Stage11HeroBuilder
{
    const string Root = "Assets/_Project";
    const string Chars = Root + "/Art/Mixamo/Characters";
    const string Tex = Chars + "/Hero_Textures";
    const string Out = Root + "/Prefabs/Hero";

    [MenuItem("AwakeningAccident/Stage 11/Build Hero")]
    public static void Build()
    {
        Phase6Builder.Folder(Out);
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Chars}/Teen_Bryce_Textures/Ch42_1001_Normal.png");
        var body = Mat("Hero_Casual_Body", Load("Hero_Casual_Diffuse"), normal, Color.white);
        var grey = Load("Hero_Casual_ShirtGrey");
        var green = Mat("Hero_Shirt_Green", grey, normal, new Color(0.2f, 0.42f, 0.24f));
        Mat("Hero_Shirt_Olive", grey, normal, new Color(0.42f, 0.42f, 0.28f));
        Mat("Hero_Shirt_Red", grey, normal, new Color(0.62f, 0.2f, 0.16f));
        Mat("Hero_Shirt_White", grey, normal, new Color(0.95f, 0.95f, 0.93f));
        var hairY = Hair("Hero_Casual_Hair", $"{Chars}/Teen_Bryce_Textures/Ch42_1002_Diffuse.png");
        var hairA = Hair("Hero_Suit_Hair", $"{Chars}/Hazard_Suit_Textures/Ch33_1002_Diffuse.png");
        var suit = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Hazard_Suit_1.mat");

        var suitNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Chars}/Hazard_Suit_Textures/Ch33_1001_Normal.png");
        var cardigan = Mat("Hero_Cardigan", Load("Hero_Suit_JacketGrey"), suitNormal, new Color(0.5f, 0.32f, 0.22f));

        Hero("Hero_Baby", "Teen_Bryce", body, hairY, green, 1.7f);
        Hero("Hero_Kid", "Teen_Bryce", body, hairY, green, 1.4f);
        Hero("Hero_Casual", "Teen_Bryce", body, hairY, green, 1f);
        Hero("Hero_Suit", "Hazard_Suit", suit, hairA, null, 1f);
        // 2023, ערב בבית: אותו מבוגר, בלי עניבה ועם קרדיגן במקום ז'קט
        Hero("Hero_Home", "Hazard_Suit", suit, hairA, null, 1f);
        var home = PrefabUtility.LoadPrefabContents($"{Out}/Hero_Home.prefab");
        foreach (var r in home.GetComponentsInChildren<Renderer>())
        {
            if (r.name.Contains("Suit")) r.sharedMaterial = cardigan;
            if (r.name.Contains("Tie")) r.gameObject.SetActive(false);
        }
        PrefabUtility.SaveAsPrefabAsset(home, $"{Out}/Hero_Home.prefab");
        PrefabUtility.UnloadPrefabContents(home);

        // לילה 1: Hero_Crawler, ב-Stage11Night1Builder
        Night("Night2_80s", "Hero_Kid", "Hero_Shirt_Red");
        Night("Night3_90s", "Hero_Casual", "Hero_Shirt_Olive");
        Night("Night4_00s", "Hero_Casual", "Hero_Shirt_White");
        Night("Night5_10s", "Hero_Suit", null);
        Night("Night6_20s", "Hero_Home", null);
        Night("Night7_Accident", "Hero_Suit", null);

        // הסכנות השתמשו בגוף של הגיבור המבוגר: עוברות ל-Brian
        SwapHazardBody("Hazard_Passerby");
        SwapHazardBody("Hazard_CartWorker");
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 hero built");
    }

    static void Hero(string name, string fbx, Material body, Material hair, Material shirt, float headScale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Chars}/{fbx}.fbx"));
        go.name = name;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            bool isHair = r.name.Contains("Hair") || r.name.Contains("Eyelash");
            r.sharedMaterial = isHair ? hair : shirt != null && r.name.Contains("Shirt") ? shirt : body;
        }
        if (headScale != 1f)
        {
            var so = new SerializedObject(go.AddComponent<BodyProportions>());
            so.FindProperty("headScale").floatValue = headScale;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        PrefabUtility.SaveAsPrefabAsset(go, $"{Out}/{name}.prefab");
        Object.DestroyImmediate(go);
    }

    static void Night(string night, string hero, string shirt)
    {
        var n = AssetDatabase.LoadAssetAtPath<NightProfile>($"{Root}/Nights/{night}.asset");
        n.characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Out}/{hero}.prefab");
        n.shirtMaterial = shirt == null ? null : AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{shirt}.mat");
        EditorUtility.SetDirty(n);
    }

    static void SwapHazardBody(string prefab)
    {
        string path = $"{Root}/Prefabs/Art/{prefab}.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var old = root.GetComponentInChildren<Animator>();
        if (old != null && !old.name.StartsWith("Adult_Brian"))
        {
            var ctrl = old.runtimeAnimatorController;
            Object.DestroyImmediate(old.gameObject);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Chars}/Adult_Brian.fbx"), root.transform);
            go.transform.localScale = Vector3.one * (1.8f / Phase6Builder.Bounds(go).size.y);
            var anim = go.GetComponent<Animator>();
            anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    static Texture2D Load(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{file}.png");

    static Material Mat(string name, Texture2D tex, Texture2D normal, Color c)
    {
        var m = Phase6Builder.Mat(name, c);
        m.SetFloat("_Smoothness", 0.25f);
        m.SetTexture("_BaseMap", tex);
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
        return m;
    }

    // שיער וריסים הם כרטיסים עם Alpha: בלי Alpha Clip הם נראים כמו רצועות אטומות
    static Material Hair(string name, string texture)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
        var ti = (TextureImporter)AssetImporter.GetAtPath(texture);
        if (!ti.alphaIsTransparency || !ti.mipMapsPreserveCoverage)
        { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f; ti.SaveAndReimport(); }
        var m = Mat(name, tex, null, Color.white);
        m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.4f);
        m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        EditorUtility.SetDirty(m);
        return m;
    }
}
