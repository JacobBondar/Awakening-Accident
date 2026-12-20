using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// תפריט AwakeningAccident > Build Phase 10 (Pause)
// ב-Game.unity: ‏EventSystem (אם אין), ‏PauseCanvas (כבוי, שחור שקוף, PAUSED ו-3 כפתורי טקסט) ו-PauseMenu שמחובר אליו.
// אפשר להריץ שוב: PauseCanvas ו-PauseMenu נמחקים ונבנים מחדש.
// AwakeningAccident > Build Phase 10 (Main Menu): בונה מחדש את MainMenu.unity וקובע את Build Settings: [0] MainMenu, [1] Game.
// AwakeningAccident > Build Windows Player: בילד ל-Builds/Windows/AwakeningAccident.exe.
public static class Phase10Builder
{
    const string GameScene = "Assets/_Project/Scenes/Game.unity";
    const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
    const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    [MenuItem("AwakeningAccident/Build Phase 10 (Pause)", false, -6)]
    public static void BuildPause()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(GameScene);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) Debug.LogError("Phase 10: missing " + FontPath);

        EnsureEventSystem();

        foreach (var name in new[] { "PauseCanvas", "PauseMenu" })
        {
            var old = RootObject(scene, name);
            if (old != null) Object.DestroyImmediate(old);
        }

        var canvas = BuildCanvas(font, out Button resume, out Button restart, out Button menu);
        canvas.SetActive(false);

        var menuGo = new GameObject("PauseMenu");
        var pause = menuGo.AddComponent<PauseMenu>();
        var so = new SerializedObject(pause);
        so.FindProperty("panel").objectReferenceValue = canvas;
        so.FindProperty("resumeButton").objectReferenceValue = resume;
        so.FindProperty("restartButton").objectReferenceValue = restart;
        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.FindProperty("ending").objectReferenceValue = Object.FindFirstObjectByType<EndingSequence>(FindObjectsInactive.Include);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Phase 10 built: PauseCanvas + PauseMenu in Game.unity. Press Play and Esc.");
    }

    // ---------- Main Menu ----------

    [MenuItem("AwakeningAccident/Build Phase 10 (Main Menu)", false, -7)]
    public static void BuildMainMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) Debug.LogError("Phase 10: missing " + FontPath);

        // סצנה ריקה חדשה בכל הרצה, ונשמרת מעל הקובץ הקיים (ה-GUID נשמר)
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x0A, 0x0A, 0x0C, 0xFF);
        camGo.AddComponent<AudioListener>();

        EnsureEventSystem();

        var go = new GameObject("MenuCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        var bg = new GameObject("Background").AddComponent<Image>();
        bg.transform.SetParent(go.transform, false);
        bg.color = new Color32(0x0A, 0x0A, 0x0C, 0xFF);
        bg.raycastTarget = false;
        Stretch(bg.rectTransform);

        var title = Text(go.transform, "Title", "AWAKENING ACCIDENT", 110, FontStyles.Bold, font);
        title.characterSpacing = 18f;
        title.color = Color.white;
        title.raycastTarget = false;
        var tr = title.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(1800f, 160f);
        tr.anchoredPosition = new Vector2(0f, 230f);

        var list = new GameObject("Buttons", typeof(RectTransform));
        list.transform.SetParent(go.transform, false);
        var lr = (RectTransform)list.transform;
        lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
        lr.sizeDelta = new Vector2(700f, 380f);
        lr.anchoredPosition = new Vector2(0f, -120f);
        var layout = list.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

        var newGame = MakeButton(list.transform, "NewGame", "New Game", font);
        var cont = MakeButton(list.transform, "Continue", "Continue", font);
        cont.GetComponent<LayoutElement>().preferredHeight = 130f; // מקום לשורת השנה
        var quit = MakeButton(list.transform, "Quit", "Quit", font);
        Link(newGame, quit, cont);
        Link(cont, newGame, quit);
        Link(quit, cont, newGame);

        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();
        var so = new SerializedObject(menu);
        so.FindProperty("newGameButton").objectReferenceValue = newGame;
        so.FindProperty("continueButton").objectReferenceValue = cont;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        so.FindProperty("continueLabel").objectReferenceValue = cont.GetComponentInChildren<TMP_Text>();
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, MenuScene);

        // Build Settings: ‏[0] MainMenu, ‏[1] Game. ‏SampleScene יוצא מהרשימה (הקובץ נשאר)
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(GameScene, true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("Phase 10 built: MainMenu.unity; Build Settings = [0] MainMenu, [1] Game. Press Play.");
    }

    // ---------- Windows Player ----------

    // בילד ל-Builds/Windows (בתוך .gitignore). הסצנות לפי Build Settings, בלי לשנות PlayerSettings
    [MenuItem("AwakeningAccident/Build Windows Player", false, -8)]
    public static void BuildWindowsPlayer()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/Windows/AwakeningAccident.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var sum = report.summary;
        string msg = $"Windows build {sum.result}: {sum.outputPath}, {sum.totalErrors} errors, {sum.totalWarnings} warnings, " +
                     $"{sum.totalSize / (1024f * 1024f):0.0} MB, {sum.totalTime.TotalSeconds:0}s, scenes [{string.Join(", ", scenes)}]";
        if (sum.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) Debug.Log(msg);
        else Debug.LogError(msg);
    }

    // ---------- EventSystem ----------

    static void EnsureEventSystem()
    {
        var es = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
        if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
        // מודול ה-UI של ה-Input System החדש (הישן לא עובד כש-Active Input Handling = Input System)
        var legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null) Object.DestroyImmediate(legacy);
        if (!es.TryGetComponent(out InputSystemUIInputModule module))
        {
            module = es.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }

    // ---------- PauseCanvas ----------

    static GameObject BuildCanvas(TMP_FontAsset font, out Button resume, out Button restart, out Button menu)
    {
        var go = new GameObject("PauseCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // מעל EndingCanvas (100), העפעפיים וההבזק
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        var bGo = new GameObject("Dim");
        bGo.transform.SetParent(go.transform, false);
        var dim = bGo.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.75f);
        dim.raycastTarget = true; // חוסם קליקים למה שמתחת
        Stretch(dim.rectTransform);

        var title = Text(go.transform, "Title", "PAUSED", 96, FontStyles.Bold, font);
        title.characterSpacing = 18f;
        title.color = Color.white;
        title.raycastTarget = false;
        var tr = title.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(1200f, 140f);
        tr.anchoredPosition = new Vector2(0f, 200f);

        var list = new GameObject("Buttons", typeof(RectTransform));
        list.transform.SetParent(go.transform, false);
        var lr = (RectTransform)list.transform;
        lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
        lr.sizeDelta = new Vector2(700f, 330f);
        lr.anchoredPosition = new Vector2(0f, -90f);
        var layout = list.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

        resume = MakeButton(list.transform, "Resume", "Resume", font);
        restart = MakeButton(list.transform, "RestartNight", "Restart Night", font);
        menu = MakeButton(list.transform, "MainMenu", "Main Menu", font);

        // ניווט מקלדת/גיימפד: למעלה ולמטה בלבד
        Link(resume, menu, restart);
        Link(restart, resume, menu);
        Link(menu, restart, resume);
        return go;
    }

    static Button MakeButton(Transform parent, string name, string label, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 90f;

        var text = Text(go.transform, "Text", label, 56, FontStyles.Normal, font);
        text.characterSpacing = 8f;
        text.color = Color.white; // הגוון של הכפתור מוכפל בצבע הזה
        text.raycastTarget = true;

        var b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.ColorTint;
        b.targetGraphic = text;
        var c = b.colors;
        c.normalColor = new Color(1f, 1f, 1f, 0.7f);
        c.highlightedColor = new Color(1f, 1f, 1f, 1f);
        c.selectedColor = new Color(1f, 1f, 1f, 1f);
        c.pressedColor = new Color(1f, 1f, 1f, 0.5f);
        c.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.25f);
        c.colorMultiplier = 1f;
        c.fadeDuration = 0.1f;
        b.colors = c;
        return b;
    }

    static void Link(Button b, Button up, Button down)
    {
        var n = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
        b.navigation = n;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string value, float size, FontStyles style, TMP_FontAsset font)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = value;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        Stretch(t.rectTransform);
        return t;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static GameObject RootObject(Scene scene, string name) =>
        scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
}
