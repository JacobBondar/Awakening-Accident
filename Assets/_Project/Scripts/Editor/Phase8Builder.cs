using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// תפריט AwakeningAccident > Build Phase 8 (Ending)
// Level_Hospital (חדר בית חולים: Kenney Furniture + פרימיטיבים, ההורים X Bot ו-Y Bot בגוון מבוגר),
// Hospital_Volume (Depth of Field), ‏Credits.txt (נוצר רק אם חסר, כדי לא לדרוס עריכות),
// ובסצנה: Ending (EndingSequence + AudioSource), ‏EndingCanvas (שחור, כותרת, קרדיטים), והחיבור ל-NightManager.
public static class Phase8Builder
{
    const string Root = "Assets/_Project";
    const string GameScene = Root + "/Scenes/Game.unity";
    const string Furniture = Root + "/Art/Kenney/Furniture";
    const string ArtOut = Root + "/Prefabs/Art";
    const string LevelPath = Root + "/Prefabs/Level_Hospital.prefab";
    const string VolumePath = Root + "/Settings/Hospital_Volume.asset";
    const string CreditsPath = Root + "/Text/Credits.txt";

    // החדר: רוחב (x), אורך (z), גובה. הרצפה ב-y = 0, ראש המיטה צמוד לקיר האחורי (z שלילי)
    const float W = 4.4f, L = 5.2f, H = 2.8f;
    const float BedLength = 2.1f;
    static readonly Vector3 EyePos = new Vector3(0f, 0.95f, -L / 2f + 0.55f);
    const float EyePitch = -28f; // מבט למעלה, אל התקרה ואל ההורים שליד המיטה

    [MenuItem("AwakeningAccident/Build Phase 8 (Ending)", false, -4)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Phase6Builder.Folder(ArtOut);
        Phase6Builder.Folder(Root + "/Text");

        BuildRoom();
        BuildVolume();
        EnsureCredits();
        AssetDatabase.SaveAssets();

        // --- הסצנה ---
        var scene = EditorSceneManager.OpenScene(GameScene);
        // OpenScene פורק נכסים שרק משתנים מקומיים מחזיקים, לכן טוענים שוב לפי נתיב
        var level = AssetDatabase.LoadAssetAtPath<GameObject>(LevelPath);
        var vol = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        var creditsAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsPath);

        var endingGo = RootObject(scene, "Ending");
        if (endingGo == null) endingGo = new GameObject("Ending");
        if (!endingGo.TryGetComponent(out EndingSequence ending)) ending = endingGo.AddComponent<EndingSequence>();
        if (!endingGo.TryGetComponent(out AudioSource beep)) beep = endingGo.AddComponent<AudioSource>();
        beep.playOnAwake = false; beep.loop = true; beep.spatialBlend = 0f; beep.volume = 0.35f;

        var old = RootObject(scene, "EndingCanvas");
        if (old != null) Object.DestroyImmediate(old);
        var canvas = BuildCanvas(out Image black, out TMP_Text title, out TMP_Text credits);

        var so = new SerializedObject(ending);
        so.FindProperty("hospitalPrefab").objectReferenceValue = level;
        so.FindProperty("hospitalVolume").objectReferenceValue = vol;
        so.FindProperty("beepSource").objectReferenceValue = beep;
        so.FindProperty("black").objectReferenceValue = black;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("creditsText").objectReferenceValue = credits;
        so.FindProperty("creditsFile").objectReferenceValue = creditsAsset;
        so.ApplyModifiedPropertiesWithoutUndo();

        var nm = Object.FindFirstObjectByType<NightManager>();
        var nmSo = new SerializedObject(nm);
        nmSo.FindProperty("ending").objectReferenceValue = ending;
        nmSo.ApplyModifiedPropertiesWithoutUndo();

        if (level == null || vol == null || creditsAsset == null) Debug.LogError("Phase 8: an asset is missing");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Phase 8 built: Level_Hospital, Hospital_Volume (DoF), {CreditsPath}, Ending + {canvas.name}. Press Play, F9 x6, Teleport Into Goal.");
    }

    // ---------- Level_Hospital ----------

    static void BuildRoom()
    {
        var wallMat = Phase6Builder.Mat("Hospital_Wall", new Color(0.74f, 0.84f, 0.8f));
        var floorMat = Phase6Builder.Mat("Hospital_Floor", new Color(0.52f, 0.56f, 0.58f));
        var ceilingMat = Phase6Builder.Mat("Hospital_Ceiling", new Color(0.9f, 0.9f, 0.88f));
        var panelMat = Phase6Builder.Emissive("Hospital_LightPanel", new Color(0.95f, 0.98f, 1f), 2.5f);
        var windowMat = Phase6Builder.Emissive("Hospital_Window", new Color(0.7f, 0.82f, 0.95f), 1.6f);
        var frameMat = Phase6Builder.Mat("Hospital_Frame", new Color(0.85f, 0.85f, 0.85f));
        var metalMat = Phase6Builder.Mat("Hospital_Metal", new Color(0.7f, 0.72f, 0.75f));
        var bagMat = Phase6Builder.Mat("Hospital_IVBag", new Color(0.85f, 0.9f, 0.95f));
        var screenMat = Phase6Builder.Emissive("Hospital_MonitorLine", new Color(0.2f, 1f, 0.4f), 2f);

        var root = new GameObject("Level_Hospital");
        var t = root.transform;

        // קירות, רצפה ותקרה (בלי Collider: אף אחד לא הולך כאן)
        Phase6Builder.Box(t, "Floor", new Vector3(0, -0.05f, 0), new Vector3(W, 0.1f, L), Quaternion.identity, floorMat);
        Phase6Builder.Box(t, "Ceiling", new Vector3(0, H + 0.05f, 0), new Vector3(W, 0.1f, L), Quaternion.identity, ceilingMat);
        Phase6Builder.Box(t, "Wall_Back", new Vector3(0, H / 2f, -L / 2f - 0.05f), new Vector3(W, H, 0.1f), Quaternion.identity, wallMat);
        Phase6Builder.Box(t, "Wall_Front", new Vector3(0, H / 2f, L / 2f + 0.05f), new Vector3(W, H, 0.1f), Quaternion.identity, wallMat);
        Phase6Builder.Box(t, "Wall_Left", new Vector3(-W / 2f - 0.05f, H / 2f, 0), new Vector3(0.1f, H, L), Quaternion.identity, wallMat);
        Phase6Builder.Box(t, "Wall_Right", new Vector3(W / 2f + 0.05f, H / 2f, 0), new Vector3(0.1f, H, L), Quaternion.identity, wallMat);

        // חלון בקיר הימני: אור יום
        Phase6Builder.Box(t, "Window", new Vector3(W / 2f - 0.01f, 1.55f, 0.4f), new Vector3(0.02f, 1.1f, 1.6f), Quaternion.identity, windowMat);
        Phase6Builder.Box(t, "WindowFrame_Top", new Vector3(W / 2f - 0.03f, 2.12f, 0.4f), new Vector3(0.04f, 0.06f, 1.7f), Quaternion.identity, frameMat);
        Phase6Builder.Box(t, "WindowFrame_Bottom", new Vector3(W / 2f - 0.03f, 0.98f, 0.4f), new Vector3(0.06f, 0.06f, 1.7f), Quaternion.identity, frameMat);
        Phase6Builder.Box(t, "WindowFrame_Mid", new Vector3(W / 2f - 0.03f, 1.55f, 0.4f), new Vector3(0.04f, 1.1f, 0.05f), Quaternion.identity, frameMat);

        // תאורת פלורסנט בתקרה: מה שרואים ראשון כשהעיניים נפתחות
        Phase6Builder.Box(t, "LightPanel", new Vector3(0f, H - 0.01f, 0.1f), new Vector3(0.6f, 0.02f, 1.2f), Quaternion.identity, panelMat);
        Phase6Builder.Box(t, "LightPanel2", new Vector3(0f, H - 0.01f, 1.8f), new Vector3(0.6f, 0.02f, 1.2f), Quaternion.identity, panelMat);
        AddLight(t, "CeilingLight", new Vector3(0f, H - 0.3f, 0.3f), 2.2f, 7f, new Color(0.95f, 0.97f, 1f), true);
        AddLight(t, "WindowLight", new Vector3(W / 2f - 0.6f, 1.6f, 0.4f), 1.2f, 5f, new Color(0.75f, 0.85f, 1f), false);

        // מיטה: ראש המיטה (הצד הגבוה) אל הקיר האחורי
        var bed = Uniform(Load("bedSingle"), t, BedLength, true);
        Orient(bed, Vector3.back);
        Place(bed, new Vector3(0f, 0f, -L / 2f + BedLength / 2f + 0.05f));

        // שידה עם מוניטור, עמוד אינפוזיה, כיסא, עציץ, מנורת תקרה
        var stand = Uniform(Load("cabinetBedDrawerTable"), t, 0.6f, false);
        Place(stand, new Vector3(0.9f, 0f, -L / 2f + 0.35f));
        var standTop = Phase6Builder.Bounds(stand.gameObject).max.y;
        var screen = Uniform(Load("computerScreen"), t, 0.45f, true);
        Orient(screen, Vector3.zero);
        screen.localRotation = Quaternion.Euler(0f, 200f, 0f); // פונה בערך אל המיטה
        Place(screen, new Vector3(0.95f, standTop, -L / 2f + 0.35f));
        // קו ירוק על המסך (ECG)
        var line = Phase6Builder.Prim(PrimitiveType.Cube, t, "MonitorLine", screenMat);
        line.localScale = new Vector3(0.25f, 0.01f, 0.005f);
        line.position = Phase6Builder.Bounds(screen.gameObject).center;

        var pole = Phase6Builder.Prim(PrimitiveType.Cylinder, t, "IVPole", metalMat);
        pole.localPosition = new Vector3(-0.8f, 0.95f, -L / 2f + 0.5f);
        pole.localScale = new Vector3(0.03f, 0.95f, 0.03f);
        Phase6Builder.Box(t, "IVBag", new Vector3(-0.8f, 1.75f, -L / 2f + 0.5f), new Vector3(0.16f, 0.24f, 0.05f), Quaternion.identity, bagMat);
        Phase6Builder.Box(t, "IVArm", new Vector3(-0.8f, 1.9f, -L / 2f + 0.5f), new Vector3(0.3f, 0.02f, 0.02f), Quaternion.identity, metalMat);

        var chair = Uniform(Load("chair"), t, 0.9f, false);
        chair.localRotation = Quaternion.Euler(0f, 135f, 0f);
        Place(chair, new Vector3(-1.6f, 0f, 1.2f));
        var plant = Uniform(Load("pottedPlant"), t, 1.0f, false);
        Place(plant, new Vector3(1.75f, 0f, 2.1f));
        var lamp = Uniform(Load("lampSquareCeiling"), t, 0.35f, false);
        Place(lamp, new Vector3(0f, 0f, -1.2f));
        lamp.localPosition += Vector3.up * (H - Phase6Builder.Bounds(lamp.gameObject).max.y);

        // ההורים: X Bot (אבא) ו-Y Bot (אמא), בגוון מבוגר ואפור, עומדים ליד המיטה ומביטים אל הכרית
        Parent(t, "Dad", $"{ArtOut}/XBot_Waving.prefab", new Vector3(0.85f, 0f, 0.05f), 1.72f,
            Phase6Builder.Mat("Parent_Old_Dad_Body", new Color(0.33f, 0.34f, 0.37f)),
            Phase6Builder.Mat("Parent_Old_Dad_Joints", new Color(0.82f, 0.82f, 0.8f)));
        Parent(t, "Mom", $"{ArtOut}/YBot_Waving.prefab", new Vector3(-0.8f, 0f, 0.35f), 1.62f,
            Phase6Builder.Mat("Parent_Old_Mom_Body", new Color(0.7f, 0.64f, 0.6f)),
            Phase6Builder.Mat("Parent_Old_Mom_Joints", new Color(0.88f, 0.88f, 0.88f)));

        // המצלמה: מהכרית, מבט למעלה. ונקודת הפוקוס בתקרה מול העיניים
        var eye = new GameObject("BedCamera").transform;
        eye.SetParent(t, false);
        eye.localPosition = EyePos;
        eye.localRotation = Quaternion.Euler(EyePitch, 0f, 0f);
        var focus = new GameObject("FocusPoint").transform;
        focus.SetParent(t, false);
        float up = Mathf.Sin(-EyePitch * Mathf.Deg2Rad);
        focus.localPosition = EyePos + eye.localRotation * Vector3.forward * ((H - EyePos.y) / up);

        PrefabUtility.SaveAsPrefabAsset(root, LevelPath);
        Object.DestroyImmediate(root);
    }

    static void AddLight(Transform parent, string name, Vector3 pos, float intensity, float range, Color color, bool shadows)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point; l.intensity = intensity; l.range = range; l.color = color;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
    }

    static void Parent(Transform parent, string name, string prefabPath, Vector3 pos, float height, Material body, Material joints)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) { Debug.LogError("Missing " + prefabPath); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent, false);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        var b = Phase6Builder.Bounds(go);
        go.transform.localScale *= height / Mathf.Max(0.001f, b.size.y);
        go.transform.localPosition = pos;
        b = Phase6Builder.Bounds(go);
        go.transform.position += Vector3.up * (parent.position.y - b.min.y);

        // מביטים אל הכרית
        Vector3 look = EyePos - pos; look.y = 0f;
        go.transform.localRotation = Quaternion.LookRotation(look);

        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mats[i] != null && mats[i].name.ToLower().Contains("joint") ? joints : body;
            r.sharedMaterials = mats;
        }
        foreach (var a in go.GetComponentsInChildren<Animator>()) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    static GameObject Load(string file) => Phase6Builder.Load(Furniture, file);

    // מודל בסקייל אחיד: הצד הארוך (או הגובה) = size, הבסיס על y = 0 ובמרכז ה-holder
    static Transform Uniform(GameObject fbx, Transform parent, float size, bool byLongSide)
    {
        var holder = new GameObject(fbx != null ? fbx.name : "Missing").transform;
        holder.SetParent(parent, false);
        if (fbx == null) return holder;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.transform.SetParent(holder, false);
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var b = Phase6Builder.Bounds(inst);
        float measure = byLongSide ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
        inst.transform.localScale *= size / Mathf.Max(0.001f, measure);
        b = Phase6Builder.Bounds(inst);
        inst.transform.position -= new Vector3(b.center.x - holder.position.x, b.min.y - holder.position.y, b.center.z - holder.position.z);
        return holder;
    }

    // מסובב את ה-holder כך שהצד הארוך לאורך Z, והצד הגבוה (ראש המיטה) לכיוון headDir. headDir = 0: בלי סיבוב
    static void Orient(Transform holder, Vector3 headDir)
    {
        if (headDir == Vector3.zero) return;
        var verts = holder.GetComponentsInChildren<MeshFilter>()
            .Where(m => m.sharedMesh != null)
            .SelectMany(m => m.sharedMesh.vertices.Select(v => m.transform.TransformPoint(v))).ToList();
        if (verts.Count == 0) return;
        float minY = verts.Min(v => v.y), maxY = verts.Max(v => v.y);
        var all = verts.Aggregate(Vector3.zero, (s, v) => s + v) / verts.Count;
        var high = verts.Where(v => v.y > maxY - (maxY - minY) * 0.25f).ToList();
        var top = high.Aggregate(Vector3.zero, (s, v) => s + v) / high.Count;
        Vector3 dir = top - all; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        float angle = Vector3.SignedAngle(dir, headDir, Vector3.up);
        holder.localRotation = Quaternion.Euler(0f, angle, 0f) * holder.localRotation;
    }

    // ממקם כך שמרכז ה-bounds (ב-XZ) נמצא על pos, והבסיס על pos.y
    static void Place(Transform holder, Vector3 pos)
    {
        holder.localPosition = pos;
        var b = Phase6Builder.Bounds(holder.gameObject);
        var parent = holder.parent;
        Vector3 world = parent.TransformPoint(pos);
        holder.position += new Vector3(world.x - b.center.x, world.y - b.min.y, world.z - b.center.z);
    }

    // ---------- Volume ----------

    static void BuildVolume()
    {
        AssetDatabase.DeleteAsset(VolumePath);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, VolumePath);
        var dof = Phase6Builder.Add<DepthOfField>(p);
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focusDistance.Override(0.25f);
        dof.focalLength.Override(100f);
        dof.aperture.Override(1f);
        Phase6Builder.Add<Vignette>(p).intensity.Override(0.35f);
        var color = Phase6Builder.Add<ColorAdjustments>(p);
        color.saturation.Override(-15f);
        color.postExposure.Override(0.2f);
        var bloom = Phase6Builder.Add<Bloom>(p);
        bloom.intensity.Override(0.8f);
        bloom.threshold.Override(1f);
        AssetDatabase.SaveAssets();
    }

    // ---------- קרדיטים ----------

    static void EnsureCredits()
    {
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsPath) != null) return; // לא דורסים עריכות של הצוות
        File.WriteAllText(CreditsPath,
            "AWAKENING ACCIDENT\n\nA game by\nTeam member 1\nTeam member 2\nTeam member 3\nTeam member 4\n\n" +
            "Music: (team)\n\nArt: Kenney (CC0), Mixamo\nMade with Unity\n\nThank you for playing\n");
        AssetDatabase.ImportAsset(CreditsPath);
    }

    // ---------- EndingCanvas ----------

    static GameObject BuildCanvas(out Image black, out TMP_Text title, out TMP_Text credits)
    {
        var go = new GameObject("EndingCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // מעל העפעפיים וההבזק
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var bGo = new GameObject("Black");
        bGo.transform.SetParent(go.transform, false);
        black = bGo.AddComponent<Image>();
        black.color = new Color(0, 0, 0, 0);
        black.raycastTarget = false;
        Stretch(black.rectTransform);

        title = Text(go.transform, "Title", "AWAKENING ACCIDENT", 110, FontStyles.Bold);
        title.characterSpacing = 18f;
        credits = Text(go.transform, "Credits", "", 44, FontStyles.Normal);
        credits.lineSpacing = 10f;
        title.gameObject.SetActive(false);
        credits.gameObject.SetActive(false);
        return go;
    }

    static TMP_Text Text(Transform parent, string name, string value, float size, FontStyles style)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = value;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1, 1, 1, 0);
        t.raycastTarget = false;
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
