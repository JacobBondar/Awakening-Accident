using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// שלב 11, Phase B: מצבי Animator (מוות, כאב ראש), חומר לבורות, וההפניות ב-NightManager. אפשר להריץ שוב.
public static class Stage11SystemsBuilder
{
    const string Root = "Assets/_Project";

    [MenuItem("AwakeningAccident/Stage 11/Build Shared Systems")]
    public static void Build()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Stage11AnimBuilder.ControllerPath);
        State(ctrl, "Death", "FallingDown", 1.15f, new Vector3(550, 0, 0));

        State(ctrl, "Agony", "Agony", 1f, new Vector3(550, 60, 0));

        var pit = Phase6Builder.Mat("Pit_Dark", new Color(0.035f, 0.028f, 0.022f));
        pit.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(pit);
        foreach (var guid in AssetDatabase.FindAssets("t:TileKit"))
        {
            var kit = AssetDatabase.LoadAssetAtPath<TileKit>(AssetDatabase.GUIDToAssetPath(guid));
            if (kit.pitMaterial == null) { kit.pitMaterial = pit; EditorUtility.SetDirty(kit); }
        }
        AssetDatabase.SaveAssets();

        EditorSceneManager.OpenScene(Root + "/Scenes/Game.unity");
        var nm = Object.FindFirstObjectByType<NightManager>();
        var so = new SerializedObject(nm);
        // מקור קול 2D משלו, כדי שהצלילים לא יתנגשו עם ההבזק
        var holder = nm.transform.Find("SfxSource");
        if (holder == null) { holder = new GameObject("SfxSource").transform; holder.SetParent(nm.transform, false); }
        if (!holder.TryGetComponent(out AudioSource src)) src = holder.gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        so.FindProperty("sfxSource").objectReferenceValue = src;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(nm.gameObject.scene);
        EditorSceneManager.SaveScene(nm.gameObject.scene);
        Debug.Log("Stage 11 shared systems built");
    }

    // מצב בלי מעברים: נכנסים מהקוד (CrossFade) ויוצאים ב-PlacePlayer
    static void State(AnimatorController ctrl, string name, string clip, float speed, Vector3 pos)
    {
        var sm = ctrl.layers[0].stateMachine;
        var st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
        if (st == null) st = sm.AddState(name, pos);
        st.motion = Stage11AnimBuilder.Clip(clip);
        st.speed = speed;
        EditorUtility.SetDirty(ctrl);
    }
}
