using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// תפריט AwakeningAccident > Build Phase 5 (Shadow)
// חומר Shadow_Self (shader בלי ערפל), מרחק הצל לכל לילה, וחיבור החומר ל-NightManager בסצנה.
public static class Phase5Builder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";

    [MenuItem("AwakeningAccident/Build Phase 5 (Shadow)", false, 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var mat = ShadowMaterial();

        // מרחק הצל: בלילה 1 רחוק ומטושטש, ומתקרב מלילה ללילה
        SetShadow("Night1_70s", 15f);
        SetShadow("Night2_80s", 26f);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.OpenScene(GameScene);
        var nm = Object.FindFirstObjectByType<NightManager>();
        var so = new SerializedObject(nm);
        so.FindProperty("shadowMaterial").objectReferenceValue = mat;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("Phase 5 built: Shadow_Self material, shadow distance 15 / 26 m. Press Play.");
    }

    static void SetShadow(string night, float distance)
    {
        var n = AssetDatabase.LoadAssetAtPath<NightProfile>($"{Root}/Nights/{night}.asset");
        n.shadowDistance = distance;
        EditorUtility.SetDirty(n);
    }

    // shader משלנו (Awakening/ShadowSelf): שחור, שקוף בשביל Fade, ובלי ערפל ובלי תאורה.
    // URP Unlit מערבב ערפל תמיד, ובלילה 1 הצל יצא חום-אפור במקום שחור.
    internal static Material ShadowMaterial()
    {
        var path = $"{Root}/Materials/Shadow_Self.mat";
        var shader = Shader.Find("Awakening/ShadowSelf");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        m.shaderKeywords = new string[0];
        m.SetColor("_BaseColor", Color.black);
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}
