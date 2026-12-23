using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// תפריט AwakeningAccident > Stage 11 > Build Hospital Family
// מחליף ב-Level_Hospital את שני ההורים (X Bot ו-Y Bot) באישה ובבן, לפי מסמך העלילה. אפשר להריץ שוב.
// לא מריצים אחריו את Phase 8: הוא בונה את החדר מחדש עם הרובוטים.
public static class Stage11HospitalBuilder
{
    const string Root = "Assets/_Project";
    const string LevelPath = Root + "/Prefabs/Level_Hospital.prefab";

    [MenuItem("AwakeningAccident/Stage 11/Build Hospital Family", false, 60)]
    static void Build()
    {
        var idle = Phase6Builder.SingleClipController("HospitalIdle", "Idle", Stage11AnimBuilder.Clip("Idle"));
        var cry = Phase6Builder.SingleClipController("HospitalCry", "Cry", Stage11AnimBuilder.Clip("Agony"));
        var wife = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/People/Npc_Wife.prefab");
        var son = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Night6/Son_14.prefab");
        if (wife == null || son == null) { Debug.LogError("Hospital: missing Npc_Wife or Son_14"); return; }

        var room = PrefabUtility.LoadPrefabContents(LevelPath);
        foreach (var n in new[] { "Dad", "Mom", "Wife", "Son", "FaceLight" })
        {
            var old = room.transform.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        Vector3 eye = room.transform.Find("BedCamera").localPosition;
        Add(room.transform, wife, "Wife", new Vector3(-0.4f, 0f, 0.05f), 1.68f, cry, eye);
        Add(room.transform, son, "Son", new Vector3(0.38f, 0f, 0.2f), 1.62f, idle, eye);

        // אור רך מכיוון המיטה, כדי שרואים את הפנים
        var l = new GameObject("FaceLight").AddComponent<Light>();
        l.transform.SetParent(room.transform, false);
        l.transform.localPosition = eye + new Vector3(0.5f, 0.75f, 0.3f);
        l.type = LightType.Point; l.intensity = 0.9f; l.range = 4f; l.color = new Color(1f, 0.95f, 0.88f); l.shadows = LightShadows.None;

        PrefabUtility.SaveAsPrefabAsset(room, LevelPath);
        PrefabUtility.UnloadPrefabContents(room);

        // הגיבוי של הקרדיטים בסצנה, זהה לקובץ
        var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Game.unity");
        var so = new SerializedObject(Object.FindFirstObjectByType<EndingSequence>());
        so.FindProperty("credits").stringValue = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Text/Credits.txt").text;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Hospital: wife and son placed by the bed");
    }

    static void Add(Transform room, GameObject prefab, string name, Vector3 pos, float height, RuntimeAnimatorController ctrl, Vector3 eye)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, room);
        go.name = name;
        foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        go.transform.localScale *= height / Mathf.Max(0.001f, Phase6Builder.Bounds(go).size.y);
        go.transform.localPosition = pos;
        go.transform.position += Vector3.up * (room.position.y - Phase6Builder.Bounds(go).min.y);
        Vector3 look = eye - pos; look.y = 0f;
        go.transform.localRotation = Quaternion.LookRotation(look);
        if (!go.TryGetComponent(out Animator a)) a = go.GetComponentInChildren<Animator>();
        a.runtimeAnimatorController = ctrl;
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }
}
