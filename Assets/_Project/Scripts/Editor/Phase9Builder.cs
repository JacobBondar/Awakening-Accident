using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// תפריט AwakeningAccident > Build Phase 9 (Audio)
// תיקיות Audio/Music ו-Audio/SFX (עם README.txt), ובסצנה: MusicPlayer (מחובר ל-NightManager)
// ו-Footsteps על השחקן, עם AudioSource משלו. לא מוסיף קבצי מוזיקה: הם אצל חבר הצוות.
public static class Phase9Builder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";

    [MenuItem("AwakeningAccident/Build Phase 9 (Audio)", false, -5)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Phase6Builder.Folder(Root + "/Audio");
        Phase6Builder.Folder(Root + "/Audio/Music");
        Phase6Builder.Folder(Root + "/Audio/SFX");
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Audio/README.txt") == null)
            Debug.LogWarning("Phase 9: Assets/_Project/Audio/README.txt is missing");

        var scene = EditorSceneManager.OpenScene(GameScene);
        var nm = Object.FindFirstObjectByType<NightManager>();
        var nmSo = new SerializedObject(nm);

        // MusicPlayer: ה-AudioSources נוצרים בקוד ב-Awake (שני זוגות + צפצוף), כך שאין מה לשכפל
        var mpGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "MusicPlayer");
        if (mpGo == null) mpGo = new GameObject("MusicPlayer");
        for (int i = mpGo.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(mpGo.transform.GetChild(i).gameObject);
        if (!mpGo.TryGetComponent(out MusicPlayer mp)) mp = mpGo.AddComponent<MusicPlayer>();
        nmSo.FindProperty("music").objectReferenceValue = mp;
        nmSo.ApplyModifiedPropertiesWithoutUndo();

        // Footsteps על השחקן, עם ילד FootstepsAudio (3D חלקי, ליד הרגליים)
        var cc = (CharacterController)nmSo.FindProperty("player").objectReferenceValue;
        var player = cc.gameObject;
        var audioT = player.transform.Find("FootstepsAudio");
        if (audioT == null)
        {
            audioT = new GameObject("FootstepsAudio").transform;
            audioT.SetParent(player.transform, false);
        }
        audioT.localPosition = Vector3.zero;
        if (!audioT.TryGetComponent(out AudioSource src)) src = audioT.gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false; src.loop = false; src.spatialBlend = 0.5f; src.minDistance = 2f; src.maxDistance = 30f;
        if (!player.TryGetComponent(out Footsteps steps)) steps = player.AddComponent<Footsteps>();
        var stSo = new SerializedObject(steps);
        stSo.FindProperty("source").objectReferenceValue = src;
        stSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Phase 9 built: MusicPlayer (crossfade 2s, monitor beep ON), Footsteps on the player, Audio/Music + Audio/SFX. No audio files yet: silence, no errors.");
    }
}
