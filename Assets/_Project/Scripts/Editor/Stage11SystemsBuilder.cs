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
        foreach (var guid in AssetDatabase.FindAssets("t:TileKit"))
            foreach (var tree in AssetDatabase.LoadAssetAtPath<TileKit>(AssetDatabase.GUIDToAssetPath(guid)).blockers)
                if (tree.TryGetComponent(out CapsuleCollider trunk)) Crown(tree, trunk);

        string[] nights = { "Night1_70s", "Night2_80s", "Night3_90s", "Night4_00s", "Night5_10s", "Night6_20s", "Night7_Accident" };
        float[] clarity = { 0f, 0.15f, 0.3f, 0.45f, 0.6f, 0.8f, 1f };
        for (int i = 0; i < nights.Length; i++)
        {
            var n = AssetDatabase.LoadAssetAtPath<NightProfile>($"{Root}/Nights/{nights[i]}.asset");
            n.shadowClarity = clarity[i];
            EditorUtility.SetDirty(n);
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
        so.FindProperty("shadowPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Hero/Hero_Suit.prefab");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(nm.gameObject.scene);
        EditorSceneManager.SaveScene(nm.gameObject.scene);
        Debug.Log("Stage 11 shared systems built");
    }

    // ממשק הלילות: מטרה למעלה, פריטים משמאל, כתוביות למטה. סדר 5: מתחת לעפעפיים (10), לסוף (100) ול-Pause (200)
    [MenuItem("AwakeningAccident/Stage 11/Build HUD")]
    public static void BuildHud()
    {
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Game.unity");
        var old = Object.FindFirstObjectByType<HudUI>(FindObjectsInactive.Include);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("HudCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5;
        var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        var so = new SerializedObject(go.AddComponent<HudUI>());
        so.FindProperty("objective").objectReferenceValue = Label(go.transform, "Objective", 46, TMPro.TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1400, 120));
        so.FindProperty("items").objectReferenceValue = Label(go.transform, "Items", 36, TMPro.TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(60, -60), new Vector2(620, 400));
        so.FindProperty("subtitle").objectReferenceValue = Label(go.transform, "Subtitle", 40, TMPro.TextAlignmentOptions.Bottom, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1500, 160));
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Stage 11 HUD built");
    }

    static TMPro.TMP_Text Label(Transform parent, string name, float size, TMPro.TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TMPro.TextMeshProUGUI>();
        t.fontSize = size; t.alignment = align; t.color = new Color(1f, 0.97f, 0.9f); t.raycastTarget = false;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = box;
        return t;
    }

    // הצמרת = כל מה שרחב בהרבה מהגזע
    static void Crown(GameObject tree, CapsuleCollider trunk)
    {
        var b = new Bounds(); bool any = false; float min = trunk.radius * 2.2f;
        foreach (var mf in tree.GetComponentsInChildren<MeshFilter>())
        {
            var m = tree.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var v = mf.sharedMesh.vertices.Select(p => m.MultiplyPoint3x4(p)).ToArray(); var tr = mf.sharedMesh.triangles;
            float top = v.Max(p => p.y);
            foreach (int i in tr)
            {
                Vector3 p = v[i];
                if (p.y < top * 0.12f || new Vector2(p.x - trunk.center.x, p.z - trunk.center.z).magnitude < min) continue; // לא שורשים ולא גזע
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        if (!any) return;
        if (!tree.TryGetComponent(out TreeCrown c)) c = tree.AddComponent<TreeCrown>();
        c.local = b;
        EditorUtility.SetDirty(tree);
        PrefabUtility.SavePrefabAsset(tree);
        Debug.Log($"crown {tree.name}: y {b.min.y * tree.transform.localScale.y:0.0}-{b.max.y * tree.transform.localScale.y:0.0} width {b.size.x * tree.transform.localScale.x:0.0}");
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
