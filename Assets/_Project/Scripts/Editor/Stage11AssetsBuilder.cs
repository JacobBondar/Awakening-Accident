using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// שלב 11, Phase C, S1: המודלים המשותפים של הלילות. Quaternius (CC0): אנשים כ-Humanoid, עכביש, אוטובוס, רמזור.
// האנשים ב-Prefabs/People מקבלים את הקליפים של Mixamo דרך Humanoid. הצבעים בחומרים People_*. אפשר להריץ שוב.
public static class Stage11AssetsBuilder
{
    const string Root = "Assets/_Project";
    const string Q = Root + "/Art/Quaternius";
    public const string People = Root + "/Prefabs/People";

    [MenuItem("AwakeningAccident/Stage 11/Build Assets And People")]
    public static void Build()
    {
        Phase6Builder.Folder(People);
        foreach (var f in new[] { "ModularMen/Suit", "ModularMen/Swat", "ModularMen/Casual", "ModularMen/Casual2", "ModularMen/Punk", "ModularWomen/Formal", "ModularWomen/Casual", "ModularWomen/Soldier" })
            Human($"{Q}/{f}.fbx");
        ImportSpider();

        Color skin = new Color(0.86f, 0.66f, 0.53f), olive = new Color(0.33f, 0.36f, 0.2f), oliveDark = new Color(0.22f, 0.24f, 0.14f), black = new Color(0.05f, 0.05f, 0.06f);
        var white = new Color(0.93f, 0.92f, 0.88f);

        // בנשים כל הצבעים מפורשים: הייצוא מחדש (עצמות הרגליים מתחת ל-Hips) לא שמר אותם. Red ב-Formal הוא השיער
        Color hairDark = new Color(0.16f, 0.1f, 0.07f), hairBrown = new Color(0.3f, 0.18f, 0.1f), hairBlond = new Color(0.72f, 0.55f, 0.3f);
        Clown();
        Person("Npc_SoldierM", "ModularMen/Swat", ("Swat", olive), ("Swat_Black", oliveDark), ("Visor", new Color(0.12f, 0.13f, 0.1f)), ("Skin", skin));
        Person("Npc_SoldierF", "ModularWomen/Soldier", ("Swat", olive), ("Grey", oliveDark), ("Black", black), ("Brown", hairDark), ("Hair_Brown", hairBrown), ("Skin", skin));
        Person("Npc_Guest1", "ModularMen/Suit", ("Suit", new Color(0.14f, 0.17f, 0.28f)), ("Tie", new Color(0.5f, 0.12f, 0.15f)), ("Skin", skin));
        Person("Npc_Guest2", "ModularWomen/Formal", ("LimeGreen", new Color(0.45f, 0.1f, 0.2f)), ("Red", hairBrown), ("Brown", hairDark), ("Gold", new Color(0.75f, 0.6f, 0.25f)), ("Skin", skin));
        Person("Npc_Guest3", "ModularMen/Suit", ("Suit", new Color(0.42f, 0.36f, 0.28f)), ("Tie", new Color(0.15f, 0.25f, 0.35f)), ("Hair", new Color(0.5f, 0.48f, 0.45f)), ("Skin", new Color(0.7f, 0.5f, 0.38f)));
        Person("Npc_Guest4", "ModularWomen/Formal", ("LimeGreen", new Color(0.12f, 0.3f, 0.38f)), ("Red", hairBlond), ("Brown", hairDark), ("Gold", new Color(0.8f, 0.8f, 0.8f)), ("Skin", skin));
        Person("Npc_Bride", "ModularWomen/Formal", ("LimeGreen", white), ("Red", hairBrown), ("Brown", hairDark), ("Gold", white), ("Skin", skin));
        Person("Npc_Waiter", "ModularMen/Suit", ("Suit", black), ("Tie", black), ("Skin", skin));
        Person("Npc_Police", "ModularMen/Swat", ("Swat", new Color(0.09f, 0.13f, 0.27f)), ("Swat_Black", black), ("Skin", skin));
        Person("Npc_Wife", "ModularWomen/Casual", ("Orange", new Color(0.2f, 0.24f, 0.36f)), ("White", new Color(0.62f, 0.3f, 0.3f)), ("Grey", new Color(0.3f, 0.3f, 0.32f)), ("Brown", hairDark), ("Hair_Brown", hairBrown), ("Hair_Blond", hairBrown), ("Skin", skin));
        Person("Npc_Bully1", "ModularMen/Punk", ("Skin", skin));
        Person("Npc_Bully2", "ModularMen/Casual2", ("Skin", skin));
        Person("Npc_Bully3", "ModularMen/Casual", ("Purple", new Color(0.15f, 0.15f, 0.17f)), ("Skin", skin));
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 assets built");
    }

    // ---------- Humanoid ----------

    public static readonly (string human, string bone)[] Map =
    {
        ("Hips", "Hips"), ("Spine", "Abdomen"), ("Chest", "Torso"), ("UpperChest", "Chest"), ("Neck", "Neck"), ("Head", "Head"),
        ("LeftShoulder", "Shoulder.L"), ("LeftUpperArm", "UpperArm.L"), ("LeftLowerArm", "LowerArm.L"), ("LeftHand", "Hand.L"),
        ("RightShoulder", "Shoulder.R"), ("RightUpperArm", "UpperArm.R"), ("RightLowerArm", "LowerArm.R"), ("RightHand", "Hand.R"),
        ("LeftUpperLeg", "UpperLeg.L"), ("LeftLowerLeg", "LowerLeg.L"), ("LeftFoot", "Foot.L"),
        ("RightUpperLeg", "UpperLeg.R"), ("RightLowerLeg", "LowerLeg.R"), ("RightFoot", "Foot.R"),
    };

    static bool Valid(string path) { var a = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault(); return a != null && a.isValid && a.isHuman; }

    static void Human(string path) => HumanModel(path, Map);

    // מיפוי עצמות מפורש. ה-skeleton הוא הפוזה שבקובץ (T-pose)
    public static void HumanModel(string path, (string human, string bone)[] map)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp.animationType == ModelImporterAnimationType.Human && Valid(path)) return;
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var all = go.GetComponentsInChildren<Transform>(true);
        var names = new HashSet<string>(all.Select(t => t.name));
        var d = imp.humanDescription;
        d.human = map.Where(m => names.Contains(m.bone)).Select(m => new HumanBone { humanName = m.human, boneName = m.bone, limit = new HumanLimit { useDefaultValues = true } }).ToArray();
        d.skeleton = all.Select(t => new SkeletonBone { name = t == go.transform ? go.name + "(Clone)" : t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
        d.upperArmTwist = d.lowerArmTwist = d.upperLegTwist = d.lowerLegTwist = 0.5f; d.armStretch = d.legStretch = 0.05f;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = false;
        imp.humanDescription = d;
        imp.SaveAndReimport();
        Debug.Log($"[ASSETS] {System.IO.Path.GetFileName(path)} avatar valid {Valid(path)}");
    }

    static void ImportSpider()
    {
        string path = Q + "/EasyEnemy/Spider.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
            c.loopTime = c.name.Contains("Idle") || c.name.Contains("Walk");
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
        Debug.Log("[ASSETS] spider clips " + string.Join(", ", clips.Select(c => c.name)));
    }

    // ---------- אנשים ----------

    static Material Col(string name, Color c)
    {
        var m = Phase6Builder.Mat("People_" + name, c);
        m.SetFloat("_Smoothness", 0.15f);
        return m;
    }

    static GameObject Dress(string name, string fbx, (string mat, Color c)[] colors)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Q}/{fbx}.fbx"));
        go.name = name;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                foreach (var (mat, c) in colors)
                    if (ms[i] != null && ms[i].name == mat) { ms[i] = Col($"{name.Replace("Npc_", "")}_{mat}", c); break; }
            r.sharedMaterials = ms;
        }
        return go;
    }

    static GameObject SavePerson(GameObject go)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(go, $"{People}/{go.name}.prefab");
        Object.DestroyImmediate(go);
        return p;
    }

    static void Person(string name, string fbx, params (string, Color)[] colors) => SavePerson(Dress(name, fbx, colors));

    // ליצן: חליפה בשני צבעים, פנים לבנות, אף ושיער אדומים, צווארון, כפתורים
    static void Clown()
    {
        Color red = new Color(0.72f, 0.05f, 0.04f), white = new Color(0.94f, 0.93f, 0.9f), yellow = new Color(0.82f, 0.6f, 0.1f);
        var go = Dress("Npc_Clown", "ModularMen/Suit", new[] { ("Suit", yellow), ("Tie", red), ("Skin", white), ("Hair", red), ("Eyebrows", red), ("White", white), ("Black", red), ("Eye", new Color(0.02f, 0.02f, 0.02f)) });
        var mRed = Col("Clown_Tie", red); var mWhite = Col("Clown_White", white); var mBlack = Col("Clown_Eye", new Color(0.02f, 0.02f, 0.02f)); var mBlue = Col("Clown_Blue", new Color(0.1f, 0.2f, 0.5f));
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            if (r.name.Contains("Legs")) r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Contains("Suit") ? mBlue : m).ToArray();

        var all = go.GetComponentsInChildren<Transform>();
        Transform head = all.First(t => t.name == "Head"), chest = all.First(t => t.name == "Chest");
        var hb = go.GetComponentsInChildren<Renderer>().First(r => r.name.Contains("Head")).bounds;
        float w = hb.size.x; Vector3 c = new Vector3(hb.center.x, hb.min.y + hb.size.y * 0.55f, hb.center.z);
        Vector3 f = Vector3.forward;
        void Ball(string n, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var t = Phase6Builder.Prim(PrimitiveType.Sphere, null, n, m);
            t.position = pos; t.localScale = size;
            t.SetParent(parent, true);
        }
        float front = hb.max.z;
        Ball("Nose", head, new Vector3(c.x, c.y - w * 0.12f, front - w * 0.05f), Vector3.one * w * 0.32f, mRed);
        Ball("Mouth", head, new Vector3(c.x, c.y - w * 0.42f, front - w * 0.2f), new Vector3(w * 0.52f, w * 0.17f, w * 0.2f), mRed);
        Ball("MouthDark", head, new Vector3(c.x, c.y - w * 0.41f, front - w * 0.13f), new Vector3(w * 0.38f, w * 0.055f, w * 0.12f), mBlack);
        for (int s = -1; s <= 1; s += 2)
        {
            Ball("EyePatch", head, new Vector3(c.x + s * w * 0.2f, c.y + w * 0.1f, front - w * 0.21f), new Vector3(w * 0.24f, w * 0.36f, w * 0.14f), mBlack);
            Ball("Pupil", head, new Vector3(c.x + s * w * 0.2f, c.y + w * 0.08f, front - w * 0.14f), Vector3.one * w * 0.09f, mWhite);
            Ball("HairPuff", head, new Vector3(c.x + s * w * 0.62f, c.y + w * 0.25f, c.z - w * 0.05f), Vector3.one * w * 0.62f, mRed);
            Ball("HairPuff", head, new Vector3(c.x + s * w * 0.55f, c.y + w * 0.6f, c.z - w * 0.1f), Vector3.one * w * 0.45f, mRed);
        }
        for (int i = 0; i < 10; i++) // צווארון מתנפנף
        {
            Vector3 d = Quaternion.Euler(0, i * 36f, 0) * f;
            Ball("Ruff", chest, new Vector3(c.x, hb.min.y + w * 0.02f, c.z) + d * w * 0.62f, new Vector3(w * 0.55f, w * 0.18f, w * 0.55f), i % 2 == 0 ? mWhite : mRed);
        }
        SavePerson(go);
    }

    // ---------- דף תמונות לבדיקה ----------

    // Sheet "<שם> <עמודות> <clip|-> <yaw> path:height ...": prefabs או FBX (ביחס ל-_Project). clip = דגימה של קליפ Mixamo
    static void Sheet(string arg)
    {
        var p = arg.Split(' '); int cols = int.Parse(p[1]), n = p.Length - 4, rows = (n + cols - 1) / cols; float yaw = float.Parse(p[3]);
        const int W = 220, H = 300;
        var tex = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false);
        var origin = new Vector3(0, -300, 0);
        var lightGo = new GameObject("l"); var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 0.9f; lightGo.transform.rotation = Quaternion.Euler(35, 160, 0);
        var camGo = new GameObject("c"); var cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
        cam.nearClipPlane = 0.02f; cam.fieldOfView = 25f; bool fog = RenderSettings.fog; RenderSettings.fog = false;
        try
        {
            for (int i = 0; i < n; i++)
            {
                var q = p[i + 4].Split(':'); float h = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture);
                var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/" + q[0]);
                if (src == null) { Debug.LogError("no " + q[0]); continue; }
                var go = Object.Instantiate(src);
                go.transform.position = Vector3.zero;
                if (h > 0f) go.transform.localScale *= h / Phase6Builder.Bounds(go).size.y;
                if (p[2] != "-")
                {
                    var a = go.GetComponentInChildren<Animator>(); var cn = p[2].Split('@');
                    Stage11AnimBuilder.Clip(cn[0]).SampleAnimation(a.gameObject, cn.Length > 1 ? float.Parse(cn[1], System.Globalization.CultureInfo.InvariantCulture) : 0.5f);
                    if (h > 0f) { a.transform.localPosition = Vector3.zero; a.transform.localRotation = Quaternion.identity; }
                }
                go.transform.SetPositionAndRotation(origin, Quaternion.identity);
                var b = Phase6Builder.Bounds(go);
                float r = Mathf.Max(b.extents.magnitude, 0.05f);
                cam.farClipPlane = r * 20f + 10f;
                cam.aspect = (float)W / H;
                camGo.transform.position = b.center + Quaternion.Euler(12, yaw + 180f, 0) * Vector3.back * r * 5.2f;
                camGo.transform.LookAt(b.center);
                Stage11Checks.Render(cam, tex, W, H, (i % cols) * W, (rows - 1 - i / cols) * H);
                Object.DestroyImmediate(go);
            }
        }
        finally { RenderSettings.fog = fog; Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); }
        tex.Apply();
        System.IO.File.WriteAllBytes($"Logs/autopilot/{p[0]}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("[ASSETS] sheet " + p[0]);
    }
}
