using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Stage11Night7Builder;
using Object = UnityEngine.Object;

// שלב 12: סרט הפתיחה. בונה את Prefabs/Opening/Opening.prefab (שש סצנות, עפעפיים, צלילים, כתוביות) ומחבר ל-NightManager.
// אפשר להריץ שוב: קליפים ששובצו ב-prefab נשמרים. לא כותב לנכסים של ליל 7.
public static class Stage12OpeningBuilder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Opening";
    const string PrefabPath = Out + "/Opening.prefab";
    const string ScenePath = Root + "/Scenes/Game.unity";

    // אורך כל סצנה. הזמנים בתוך סצנה הם מתחילת הסצנה, והצלילים והכתוביות נרשמים בה ומומרים לזמן הסרט
    const float OfficeSeconds = 10f, BarSeconds = 12f, CarSeconds = 8f, RoadSeconds = 15f, CrashSeconds = 4f, DarkSeconds = 9.6f;

    static GameObject root;
    static List<OpeningScene> scenes;
    static List<(string name, float at, float end, bool loop, float volume)> sounds;
    static List<(string text, string sound, float at, float seconds)> captions;
    static float start;                     // תחילת הסצנה שנבנית עכשיו

    [MenuItem("AwakeningAccident/Stage 12/Build Opening")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Stage 12: stop Play first"); return; }
        Phase6Builder.Folder(Out);
        root = new GameObject("Opening");
        scenes = new List<OpeningScene>();
        sounds = new List<(string, float, float, bool, float)>();
        captions = new List<(string, string, float, float)>();
        start = 0f;

        Office();
        Bar();
        Car();
        Road();
        Crash();
        Dark();

        Finish();
        Debug.Log($"Stage 12 opening built: {scenes.Count} scenes, {start:0} s, {sounds.Count} sounds");
    }

    // ---------- הסצנות ----------

    // הראש: ישוב 1.29, עומד 1.66. קודם על הידיים והדפים, מרים מבט אל המסך, אל השעון, וקם. הגוף יוצא מהתמונה לפני שהוא קם
    static void Office()
    {
        var s = Scene("1 Office", OfficeSeconds);
        var t = Stage12OpeningSets.Office(s.transform);
        s.lids = Keys(0f, 1f, 0.5f, 1f, 0.9f, 0.45f, 1.05f, 0.6f, 1.45f, 0f, 4.0f, 0f, 4.12f, 1f, 4.3f, 0f, 9.4f, 0f, 9.9f, 1f);
        s.view = new[]
        {
            View(0f, -0.13f, 1.27f, 0f, 41f, 90f, 60f), View(2.4f, -0.13f, 1.27f, 0f, 39f, 90f, 60f),
            View(3.4f, -0.12f, 1.29f, 0f, 17f, 90f, 58f), View(4.1f, -0.12f, 1.29f, 0f, 16f, 89f, 58f),
            View(5.1f, -0.12f, 1.30f, 0f, -9f, 27f, 46f), View(6.3f, -0.12f, 1.30f, 0f, -10f, 25f, 44f),
            View(7.3f, -0.10f, 1.28f, 0f, 20f, 82f, 58f), View(7.7f, -0.05f, 1.27f, 0f, 14f, 88f, 58f),
            View(9.3f, -0.10f, 1.66f, -0.05f, 4f, 97f, 60f), View(10f, -0.10f, 1.66f, -0.08f, 3f, 104f, 60f),
        };
        s.exposure = Keys(0f, 0f, 7.7f, 0f, 8.8f, 0.75f);     // המסך יוצא מהתמונה, והעיניים מתרגלות לחדר
        s.cues = new[] { Hide(t, "Actor", 8.3f) };
        Loop("officeHum", 0f, OfficeSeconds);
        Once("chairMove", 7.7f);
        End(s);
    }

    // שלוש כוסות. בין אחת לשנייה עפעוף ארוך, ואז יש עוד ריקות על הדלפק
    static void Bar()
    {
        var s = Scene("2 Bar", BarSeconds);
        var t = Stage12OpeningSets.Bar(s.transform, out var glass);
        s.motions = new OpeningMotion[] { glass };
        glass.level = Keys(0f, 1f, 2.4f, 1f, 3.3f, 0.62f, 4.45f, 0.62f, 4.5f, 1f, 6.5f, 1f, 7.3f, 0.55f, 8.4f, 0.55f, 8.45f, 1f, 10.2f, 1f, 11.0f, 0.4f);
        s.lids = Keys(0f, 1f, 0.55f, 0f, 4.05f, 0f, 4.35f, 1f, 4.8f, 1f, 5.15f, 0f, 7.9f, 0.05f, 8.25f, 1f, 8.7f, 1f, 9.15f, 0.1f, 10.9f, 0.2f, 11.5f, 1f);
        s.blur = Keys(0f, 0.04f, 4.4f, 0.06f, 4.8f, 0.36f, 8.3f, 0.4f, 8.7f, 0.85f);
        s.sway = Keys(0f, 0.3f, 4.8f, 1.3f, 8.7f, 3f);
        s.view = new[]
        {
            View(0f, 0.02f, 1.52f, 1.25f, 34f, 92f, 58f), View(1.1f, 0.02f, 1.52f, 1.25f, 30f, 92f, 58f),
            View(2.3f, 0.02f, 1.53f, 1.25f, 18f, 90f, 58f), View(2.9f, 0.00f, 1.53f, 1.25f, 6f, 90f, 58f), View(3.3f, 0.00f, 1.53f, 1.25f, 5f, 90f, 58f),
            View(4.3f, 0.02f, 1.52f, 1.25f, 16f, 78f, 58f), View(5.2f, 0.03f, 1.51f, 1.25f, 30f, 88f, 58f),
            View(6.3f, 0.02f, 1.52f, 1.25f, 17f, 91f, 58f), View(6.9f, 0.00f, 1.52f, 1.25f, 4f, 91f, 58f), View(7.2f, 0.00f, 1.52f, 1.25f, 3f, 91f, 58f),
            View(8.2f, 0.03f, 1.50f, 1.25f, 18f, 70f, 58f, 3f), View(9.0f, 0.04f, 1.48f, 1.25f, 34f, 86f, 58f, -2f),
            View(10.1f, 0.02f, 1.50f, 1.25f, 16f, 92f, 58f, 2f), View(10.6f, 0.00f, 1.50f, 1.25f, 1f, 92f, 58f, 3f), View(12f, 0.03f, 1.45f, 1.25f, 22f, 98f, 58f, 7f),
        };
        s.cues = new[]
        {
            Move(t, "HandR", "GlassDown", "GlassMouth", 1.2f, 1.1f), Move(t, "HandR", "GlassMouth", "GlassTilt", 2.3f, 0.7f), Move(t, "HandR", "GlassTilt", "GlassDown", 3.2f, 1.0f),
            Show(t, "Empty1", 4.45f),
            Move(t, "HandR", "GlassDown", "GlassMouth", 5.3f, 1.0f), Move(t, "HandR", "GlassMouth", "GlassTilt", 6.3f, 0.7f), Move(t, "HandR", "GlassTilt", "GlassDown", 7.2f, 0.9f),
            Show(t, "Empty2", 8.4f), Show(t, "Empty3", 8.4f), Show(t, "Empty4", 8.4f),
            Move(t, "HandR", "GlassDown", "GlassMouth", 9.2f, 0.9f), Move(t, "HandR", "GlassMouth", "GlassTilt", 10.1f, 0.6f), Move(t, "HandR", "GlassTilt", "GlassDown", 10.9f, 0.8f),
        };
        Loop("barCrowd", 0f, BarSeconds);
        Once("drink", 2.5f); Once("glassDown", 4.15f);
        Once("drink2", 6.5f); Once("glassDown2", 8.05f);
        Once("drink3", 10.2f); Once("glassDown3", 11.6f);
        End(s);
    }

    // יושב רגע, נאנח, מתניע, והפנסים מגלים את היציאה
    static void Car()
    {
        var s = Scene("3 Car", CarSeconds);
        var t = Stage12OpeningSets.CarPark(s.transform);
        var cabin = Stage12OpeningSets.Cabin(Stage12OpeningSets.Find(t, "CarAt"));
        cabin.engineAt = 4.5f;
        cabin.wipersAt = 5.0f;
        s.frame = cabin.body;
        s.motions = new OpeningMotion[] { cabin };
        Stage12OpeningSets.Find(cabin.transform, "Front").gameObject.SetActive(false);
        s.lids = Keys(0f, 1f, 0.6f, 0f, 3.4f, 0f, 3.65f, 1f, 3.95f, 1f, 4.3f, 0f, 7.2f, 0f, 7.7f, 1f);
        s.blur = Keys(0f, 0.22f);
        s.sway = Keys(0f, 1f);
        s.view = new[]
        {
            View(0f, -0.38f, 1.20f, -0.02f, 13f, 3f, 66f), View(1.4f, -0.38f, 1.21f, -0.02f, 9f, 2f, 66f),
            View(1.9f, -0.38f, 1.225f, -0.03f, 6f, 1f, 66f), View(3.4f, -0.38f, 1.17f, 0f, 20f, 3f, 66f),
            View(4.5f, -0.38f, 1.17f, 0f, 19f, 5f, 66f), View(5.7f, -0.38f, 1.20f, -0.02f, 9f, 3f, 66f), View(8f, -0.38f, 1.20f, -0.02f, 5f, 2f, 66f),
        };
        s.cues = new[] { Show(cabin.transform, "Front", 5.8f) };
        Loop("rain", 0f, CarSeconds + RoadSeconds + HitAt, 0.7f);
        Once("sigh", 1.5f);
        Once("engineStart", 4.4f);
        Loop("engineLoop", 5.5f, CarSeconds + RoadSeconds + HitAt, 0.6f);
        End(s);
    }

    static OpeningDrive drive;

    // העפעפיים כבדים יותר בכל פעם, ובין עצימה לעצימה המכונית כבר במקום אחר:
    // סוטה ימינה מעבר לקו; בנתיב השמאלי, מאחורי מונית איטית; וכמעט על המעקה הימני. כל תיקון גס יותר מהקודם
    static void Road()
    {
        var s = Scene("4 Road", RoadSeconds);
        drive = Stage12OpeningSets.Road(s.transform);
        drive.path = Keys(0f, 0f, 1.6f, 0f, 3.1f, 1.5f, 3.4f, 1.6f, 4.5f, -0.7f, 6.1f, -3.1f, 6.5f, -3.3f, 7.75f, 0.9f, 8.4f, 1.3f, 10f, 4.1f, 10.4f, 4.2f, 11.4f, 0.4f, 12.1f, 1.9f, 13f, 0.3f, 14.5f, 0f, 16.1f, 0f, 17.5f, 0.9f);
        s.frame = drive.cabin.body;
        s.motions = new OpeningMotion[] { drive, drive.cabin };
        s.lids = Keys(0f, 1f, 0.6f, 0f, 1.7f, 0f, 2.3f, 1f, 2.9f, 1f, 3.15f, 0f, 4.2f, 0.1f, 5.0f, 1f, 6.0f, 1f, 6.2f, 0f, 7.5f, 0.1f, 8.4f, 1f, 10.0f, 1f, 10.2f, 0f, 11.4f, 0.25f, 12.4f, 1f);
        s.blur = Keys(0f, 0.18f, 2.9f, 0.18f, 4.9f, 0.45f, 6f, 0.45f, 6.4f, 0.2f, 8.2f, 0.55f, 10f, 0.55f, 10.5f, 0.25f, 12.3f, 0.7f);
        s.sway = Keys(0f, 0.8f, 12f, 1.6f);
        // הראש צונח כשהעיניים נעצמות, ומתרומם כשהוא מתעורר
        s.view = new[]
        {
            Head(0f, 5f, 0f), Head(1.5f, 5f, 0f), Head(2.4f, 11f, 0f), Head(2.95f, 11f, 0f), Head(3.3f, 3f, -2f), Head(4.0f, 5f, 0f), Head(5.1f, 14f, 1f), Head(6.0f, 14f, 1f),
            Head(6.35f, 3f, 0f), Head(7.3f, 4f, 2f), Head(8.5f, 16f, -2f), Head(10f, 16f, -2f), Head(10.35f, 3f, -3f), Head(11.3f, 6f, 0f), Head(12.5f, 18f, 1f), Head(15f, 18f, 1f),
        };
        End(s);
    }

    static OpeningScene.ViewKey Head(float at, float pitch, float yaw) => View(at, -0.38f, 1.21f - pitch * 0.003f, -0.03f + pitch * 0.002f, pitch, yaw, 62f);

    const float SnapAt = 0.35f, HitAt = 2.5f;

    // צפירה, העיניים נפקחות: רמזור אדום, והוא כבר בצומת. בולם, ההגה נזרק ימינה, המבט שמאלה, ופנסים. שחור
    static void Crash()
    {
        var s = Scene("5 Crash", CrashSeconds);
        s.parts = scenes[3].parts;
        s.frame = drive.cabin.body;
        s.motions = scenes[3].motions;
        s.motionStart = RoadSeconds;
        drive.brakeAt = RoadSeconds + 0.75f;
        drive.brake = 8f;
        drive.jerkAt = RoadSeconds + 1.1f;
        drive.hitAt = RoadSeconds + HitAt;
        s.lids = Keys(0f, 1f, SnapAt, 1f, SnapAt + 0.08f, 0f, HitAt, 0f, HitAt + 0.001f, 1f);
        s.exposure = Keys(0f, 0f, HitAt - 0.5f, 0f, HitAt, 1.1f);
        s.glareFrom = drive.other.transform;
        s.glare = Keys(0f, 0.35f, HitAt - 0.9f, 0.45f, HitAt, 1.35f);
        s.glareFill = Keys(0f, 0f, HitAt - 0.28f, 0f, HitAt, 0.3f);
        s.view = new[]
        {
            Head(0f, 18f, 1f), Head(SnapAt - 0.05f, 14f, 1f), View(SnapAt + 0.12f, -0.38f, 1.21f, -0.02f, 3f, 0f, 58f), View(1.05f, -0.38f, 1.21f, -0.02f, 4f, 0f, 54f), View(1.5f, -0.38f, 1.20f, 0.0f, 6f, 0f, 60f),
            View(1.88f, -0.37f, 1.20f, 0.0f, 2f, -72f, 60f), View(HitAt, -0.36f, 1.20f, 0.0f, 4f, -88f, 56f),
        };
        Once("horn", 0f);
        Once("tireScreech", 0.85f);
        Once("crash", HitAt);
        End(s);
    }

    static void Dark()
    {
        var s = Scene("6 Dark", DarkSeconds);
        s.lids = Keys(0f, 1f);
        // רעש, רעש, שקט ארוך של ממש, ורק אז התינוק
        Once("screams", 0.4f); Text("[screams]", "screams", 0.4f, 1.9f);
        Once("sirens", 2.4f); Text("[sirens]", "sirens", 2.4f, 2.2f);
        Once("babyCry", 6.3f); Text("[a baby is crying]", "babyCry", 6.3f, 2.8f);
        End(s);
    }

    // ---------- עזרים ----------

    static OpeningScene Scene(string name, float seconds)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var s = go.AddComponent<OpeningScene>();
        s.seconds = seconds;
        s.parts = new[] { go };
        s.motions = new OpeningMotion[0];
        s.view = new OpeningScene.ViewKey[0];
        s.lids = s.blur = s.sway = s.exposure = s.glare = s.glareFill = new OpeningScene.Key[0];
        s.cues = new VignetteSet.Cue[0];
        scenes.Add(s);
        return s;
    }

    static void End(OpeningScene s) => start += s.seconds;

    // זוגות: זמן, ערך
    static OpeningScene.Key[] Keys(params float[] v) =>
        Enumerable.Range(0, v.Length / 2).Select(i => new OpeningScene.Key { at = v[i * 2], value = v[i * 2 + 1] }).ToArray();

    // yaw 90 = +X, הכיוון שאליו הוא פונה במשרד ובבר
    static OpeningScene.ViewKey View(float at, float x, float y, float z, float pitch, float yaw, float fov, float roll = 0f) =>
        new OpeningScene.ViewKey { at = at, pos = new Vector3(x, y, z), pitch = pitch, yaw = yaw, roll = roll, fov = fov };

    static VignetteSet.Cue Move(Transform root, string target, string from, string to, float at, float seconds) => new VignetteSet.Cue
    {
        act = VignetteSet.Act.Move, target = Stage12OpeningSets.Find(root, target), from = Stage12OpeningSets.Find(root, from), to = Stage12OpeningSets.Find(root, to), at = at, seconds = seconds,
    };

    static VignetteSet.Cue Show(Transform root, string target, float at) => new VignetteSet.Cue { act = VignetteSet.Act.Show, target = Stage12OpeningSets.Find(root, target), at = at };
    static VignetteSet.Cue Hide(Transform root, string target, float at) => new VignetteSet.Cue { act = VignetteSet.Act.Hide, target = Stage12OpeningSets.Find(root, target), at = at };

    static void Once(string name, float at, float volume = 1f) => sounds.Add((name, start + at, 0f, false, volume));
    static void Loop(string name, float from, float to, float volume = 0.8f) => sounds.Add((name, start + from, start + to, true, volume));
    static void Text(string text, string sound, float at, float seconds) => captions.Add((text, sound, start + at, seconds));

    // ---------- סיום ----------

    static void Finish()
    {
        var canvas = Canvas();
        var opening = root.AddComponent<OpeningSequence>();
        var so = new SerializedObject(opening);
        // ראשון ב-Canvas: מתחת לכתוביות
        var lids = new GameObject("Lids", typeof(RectTransform)).AddComponent<RawImage>();
        lids.transform.SetParent(canvas, false);
        lids.rectTransform.anchorMin = Vector2.zero;
        lids.rectTransform.anchorMax = Vector2.one;
        lids.rectTransform.offsetMin = lids.rectTransform.offsetMax = Vector2.zero;
        lids.raycastTarget = false;
        lids.material = LidMaterial();
        so.FindProperty("lids").objectReferenceValue = lids;
        so.FindProperty("look").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NightProfile>(Root + "/Nights/Night7_Accident.asset");
        so.FindProperty("captionText").objectReferenceValue = Label(canvas, "Caption", 44f, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 160f));
        so.FindProperty("promptText").objectReferenceValue = Label(canvas, "SkipPrompt", 30f, TextAlignmentOptions.BottomRight, new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(800f, 60f), "Press again to skip");

        var caption = (TMP_Text)so.FindProperty("captionText").objectReferenceValue;
        caption.fontStyle = FontStyles.Italic;
        caption.characterSpacing = 6f;
        caption.color = new Color(0.78f, 0.78f, 0.76f);

        var list = so.FindProperty("scenes");
        list.arraySize = scenes.Count;
        for (int i = 0; i < scenes.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = scenes[i];

        var clips = AssignedClips();
        list = so.FindProperty("sounds");
        list.arraySize = sounds.Count;
        for (int i = 0; i < sounds.Count; i++)
        {
            var p = list.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("name").stringValue = sounds[i].name;
            p.FindPropertyRelative("clip").objectReferenceValue = clips.TryGetValue(sounds[i].name, out var clip) ? clip : null;
            p.FindPropertyRelative("at").floatValue = sounds[i].at;
            p.FindPropertyRelative("end").floatValue = sounds[i].end;
            p.FindPropertyRelative("loop").boolValue = sounds[i].loop;
            p.FindPropertyRelative("volume").floatValue = sounds[i].volume;
        }
        list = so.FindProperty("captions");
        list.arraySize = captions.Count;
        for (int i = 0; i < captions.Count; i++)
        {
            var p = list.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("text").stringValue = captions[i].text;
            p.FindPropertyRelative("sound").stringValue = captions[i].sound;
            p.FindPropertyRelative("at").floatValue = captions[i].at;
            p.FindPropertyRelative("seconds").floatValue = captions[i].seconds;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        // כבויות ב-prefab: אף שחקן לא נוצר לפני שהסצנה שלו מגיעה
        foreach (var p in scenes.SelectMany(s => s.parts).Distinct()) p.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Wire();
    }

    static Material LidMaterial()
    {
        const string path = Root + "/Materials/Open_EyeLids.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/EyeLids.shader")); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    // מה שכבר שובץ ב-prefab הקודם, לפי שם
    static Dictionary<string, AudioClip> AssignedClips()
    {
        var found = new Dictionary<string, AudioClip>();
        var old = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (old == null || !old.TryGetComponent(out OpeningSequence o)) return found;
        var list = new SerializedObject(o).FindProperty("sounds");
        for (int i = 0; i < list.arraySize; i++)
        {
            var p = list.GetArrayElementAtIndex(i);
            if (p.FindPropertyRelative("clip").objectReferenceValue is AudioClip c && c != null) found[p.FindPropertyRelative("name").stringValue] = c;
        }
        return found;
    }

    // Game.unity משתנה רק אם ההפניה חסרה
    static void Wire()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string back = scene.path;
        if (back != ScenePath)
        {
            if (scene.isDirty) { Debug.LogError("Stage 12: save the open scene first, NightManager was not wired"); return; }
            scene = EditorSceneManager.OpenScene(ScenePath);
        }
        var so = new SerializedObject(Object.FindFirstObjectByType<NightManager>());
        var field = so.FindProperty("openingPrefab");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<OpeningSequence>();
        if (field.objectReferenceValue != prefab)
        {
            field.objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Stage 12: NightManager wired");
        }
        if (back != ScenePath && back != "") EditorSceneManager.OpenScene(back);
    }

    // סדר 50: מעל העפעפיים (10), מתחת לסוף (100) ול-Pause (200)
    static Transform Canvas()
    {
        var go = new GameObject("OpeningCanvas");
        go.transform.SetParent(root.transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return go.transform;
    }

    static TMP_Text Label(Transform parent, string name, float size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box, string text = "")
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = new Color(0.85f, 0.85f, 0.82f);
        t.raycastTarget = false;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        return t;
    }
}
