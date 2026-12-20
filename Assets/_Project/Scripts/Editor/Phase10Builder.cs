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
public static class Phase10Builder
{
    const string GameScene = "Assets/_Project/Scenes/Game.unity";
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
