using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// שלב 11, לילה 7: כביש רטוב בלילה, מכוניות, צומת עם רמזור, שלוש סצנות פתיחה (התפאורה ב-Stage11Night7Sets), ה-Mode וההגדרות.
// אפשר להריץ שוב. לא נוגע ב-Level_Accident וב-AccidentSequence: הם פשוט כבר לא מחוברים.
public static class Stage11Night7Builder
{
    const string Root = "Assets/_Project";
    const string Out = Root + "/Prefabs/Drive";
    const string Art = Root + "/Art/Kenney/";
    const string ProfilePath = Root + "/Nights/Night7_Accident.asset";
    const string MeshPath = Out + "/Night7_Meshes.asset";

    // חייב להתאים ל-DriveRoad
    const float Segment = 50f, LampGap = 12.5f, LampX = 4.3f, LampY = 7.4f, OncomingX = -10.4f;
    const float LaneWidth = 3.2f, RoadHalf = 5.8f, MedianEnd = -8.2f, OppositeEnd = -16.5f;
    const float CrossFrom = 18f, CrossTo = 32f, StopLine = 14.9f;
    const float Halt = 26.2f;   // האף נעצר כאן: העיניים נפתחו מאוחר מדי, והוא כבר באמצע הצומת

    [MenuItem("AwakeningAccident/Stage 11/Build Night 7")]
    public static void Build()
    {
        Phase6Builder.Folder(Out);
        AssetDatabase.DeleteAsset(MeshPath);
        BuildTextures();

        // ---------- מכוניות ----------
        // רוחב, גובה, אורך, ואורות אחוריים: x, y, רוחב, גובה (לפי המודל, אותם מקומות כמו האדום שמצויר עליו)
        Car("Car_Player", "sedan", 1.9f, 1.5f, 4.3f, 0.55f, 0.74f, 0.36f, 0.11f, 2);
        Car("Car_Other", "suv", 1.95f, 1.75f, 4.4f, 0.68f, 0.79f, 0.12f, 0.27f, 2);
        Car("Traffic_Suv", "suv", 1.95f, 1.75f, 4.4f, 0.68f, 0.79f, 0.12f, 0.27f, 0);
        Car("Traffic_Van", "van", 1.95f, 1.85f, 4.5f, 0.54f, 0.88f, 0.36f, 0.13f, 0);
        Car("Traffic_Taxi", "taxi", 1.9f, 1.65f, 4.4f, 0.53f, 0.71f, 0.36f, 0.11f, 0);
        Car("Traffic_Hatch", "hatchback-sports", 1.85f, 1.4f, 4.2f, 0.70f, 1.07f, 0.16f, 0.12f, 0);
        Car("Traffic_Luxury", "suv-luxury", 1.95f, 1.7f, 4.5f, 0.58f, 0.97f, 0.28f, 0.12f, 0);
        Car("Traffic_Delivery", "delivery", 1.95f, 2.2f, 4.5f, 0.73f, 0.59f, 0.26f, 0.13f, 0);
        Car("Oncoming_Sedan", "sedan", 1.9f, 1.5f, 4.3f, 0.55f, 0.74f, 0.36f, 0.11f, 1);
        Car("Oncoming_Van", "van", 1.95f, 1.85f, 4.5f, 0.54f, 0.88f, 0.36f, 0.13f, 1);

        // ---------- כביש ----------
        for (int i = 0; i < 4; i++) BuildSegment("Road_" + "ABCD"[i], 70 + i);
        BuildCrossing();
        BuildRain();
        BuildLampLight();
        BuildRoad();

        // ---------- סצנות ----------
        BuildOffice();
        BuildBar();
        BuildCarPark();

        var mode = BuildMode();
        var volume = BuildVolume();

        // ---------- לילה ----------
        var n = Load<NightProfile>(ProfilePath);
        n.modePrefab = mode;
        n.levelPrefab = null;       // Level_Accident נשאר בפרויקט, לא מחובר
        n.tileKit = null;
        n.volumeProfile = volume;
        n.vehiclePrefab = Prefab("Car_Player");
        n.objective = "A / D - steer";
        n.fogColor = new Color(0.03f, 0.045f, 0.095f);
        n.fogDensity = 0.011f;
        n.lightColor = new Color(0.45f, 0.58f, 1f);
        n.lightIntensity = 0.2f;
        n.ambient = new Color(0.15f, 0.18f, 0.29f);
        n.fieldOfView = 62f;
        n.jumpHeight = 0f;
        n.shadowDistance = 0f;      // את הצל של הלילה הזה מציבים DriveMode, VignetteSet ו-RedLight
        n.shadowClarity = 1f;
        n.seed = 7;
        EditorUtility.SetDirty(n);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 night 7 built");
    }

    // ---------- נכסים ----------

    static T Load<T>(string path) where T : Object
    {
        var o = AssetDatabase.LoadAssetAtPath<T>(path);
        if (o == null) Debug.LogError("Missing " + path);
        return o;
    }

    static GameObject Prefab(string name) => Load<GameObject>($"{Out}/{name}.prefab");
    static GameObject Hero => Load<GameObject>(Root + "/Prefabs/Hero/Hero_Suit.prefab");
    static GameObject Npc(string name) => Load<GameObject>($"{Stage11AssetsBuilder.People}/{name}.prefab");
    static RuntimeAnimatorController Locomotion => Load<RuntimeAnimatorController>(Stage11AnimBuilder.ControllerPath);

    static GameObject Save(GameObject root)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{root.name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void Set(SerializedObject so, string field, object value)
    {
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError("Night 7 builder: no field " + field); return; }
        switch (value)
        {
            case null: p.objectReferenceValue = null; break;
            case Object o: p.objectReferenceValue = o; break;
            case float f: p.floatValue = f; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Array a:
                p.arraySize = a.Length;
                for (int i = 0; i < a.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = (Object)a.GetValue(i);
                break;
            default: Debug.LogError("Night 7 builder: type of " + field); break;
        }
    }

    static void Fill(Object target, params (string field, object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in values) Set(so, field, value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Mesh בתוך נכס אחד משותף, כדי שה-prefabs יחזיקו אותו
    static Mesh Keep(Mesh m)
    {
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) == null) AssetDatabase.CreateAsset(m, MeshPath);
        else AssetDatabase.AddObjectToAsset(m, MeshPath);
        return m;
    }

    // ---------- חומרים וטקסטורות ----------

    internal static Material Flat(string name, float r, float g, float b, float smooth)
    {
        var m = Phase6Builder.Mat(name, new Color(r, g, b));
        m.SetFloat("_Smoothness", smooth);
        return m;
    }

    internal static Material Glow(string name, float r, float g, float b, float strength)
    {
        var m = Phase6Builder.Emissive(name, new Color(r, g, b), strength);
        m.SetFloat("_Smoothness", 0.5f);
        return m;
    }

    internal static Material Glass(string name, float r, float g, float b, float alpha)
    {
        var m = Phase6Builder.Mat(name, new Color(r, g, b, alpha));
        m.SetFloat("_Smoothness", 0.95f);
        Transparent(m, BlendMode.OneMinusSrcAlpha);
        return m;
    }

    static void Transparent(Material m, BlendMode dst)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", dst == BlendMode.One ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)dst);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)dst);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
    }

    // אספלט רטוב: כהה וחלק, עם גליות עדינות ששוברות את הברק של הפנסים. בלי השתקפות של ה-Skybox (שמי יום)
    internal static Material WetRoad()
    {
        var m = Flat("Night_WetRoad", 0.20f, 0.215f, 0.24f, 0.72f);
        m.SetTexture("_BumpMap", Load<Texture2D>(Out + "/Wet_Normal.png"));
        m.SetFloat("_BumpScale", 0.35f);
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_EnvironmentReflections", 0f);
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        EditorUtility.SetDirty(m);
        return m;
    }

    // זוהר מוסיף (Additive): הילה סביב מנורה, או פס אור על הכביש הרטוב
    static Material Light2D(string name, string texture, float r, float g, float b, float strength)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetTexture("_BaseMap", Load<Texture2D>($"{Out}/{texture}.png"));
        m.SetColor("_BaseColor", new Color(r * strength, g * strength, b * strength, 1f));
        m.SetFloat("_Cull", 0f);
        Transparent(m, BlendMode.One);
        return m;
    }

    static void BuildTextures()
    {
        // הילה: עיגול רך. פס: חזק למעלה (ליד המקור) ונמוג למטה, רך בצדדים
        WriteTexture("Soft_Glow", 128, false, (x, y) =>
        {
            float d = Mathf.Clamp01(1f - new Vector2(x * 2f - 1f, y * 2f - 1f).magnitude);
            return new Color(1f, 1f, 1f, d * d * d);
        });
        WriteTexture("Soft_Streak", 128, false, (x, y) =>
        {
            float side = Mathf.Clamp01(1f - Mathf.Abs(x * 2f - 1f)), a = side * side * (3f - 2f * side) * y * y * Mathf.Clamp01((1f - y) * 12f);
            return new Color(1f, 1f, 1f, a * (0.82f + 0.18f * Mathf.Sin(y * 95f + Mathf.Sin(x * 9f) * 2f))); // גליות במים
        });
        // גובה = סכום גלים שלמים בתוך הריבוע, ולכן אין תפר
        var rng = new System.Random(5);
        var waves = Enumerable.Range(0, 26).Select(i => (kx: rng.Next(-14, 15), ky: rng.Next(-14, 15), phase: (float)rng.NextDouble() * 6.28f)).ToArray();
        WriteTexture("Wet_Normal", 256, true, (x, y) =>
        {
            float dx = 0f, dy = 0f;
            foreach (var (kx, ky, phase) in waves)
            {
                float c = Mathf.Cos((kx * x + ky * y) * Mathf.PI * 2f + phase) / (3f + Mathf.Sqrt(kx * kx + ky * ky));
                dx += kx * c; dy += ky * c;
            }
            var n = new Vector3(-dx * 0.12f, -dy * 0.12f, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        });
    }

    static void WriteTexture(string name, int size, bool normal, Func<float, float, Color> at)
    {
        string path = $"{Out}/{name}.png";
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) t.SetPixel(x, y, at((x + 0.5f) / size, (y + 0.5f) / size));
        System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.alphaIsTransparency = !normal;
        ti.wrapMode = normal ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        ti.textureCompression = normal ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        ti.anisoLevel = 8;
        ti.SaveAndReimport();
    }

    // ---------- פריטים. גם Stage11Night7Sets משתמש בהם ----------

    // מודל בגודל מדויק. "Furniture/desk"
    internal static Transform Put(Transform t, string model, float x, float y, float z, float yaw, float sx, float sy, float sz)
    {
        int i = model.IndexOf('/');
        var m = Phase6Builder.Fit(Phase6Builder.Load(Art + model.Substring(0, i), model.Substring(i + 1)), t, new Vector3(sx, sy, sz));
        m.localPosition = new Vector3(x, y, z);
        m.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return m;
    }

    static Transform Prim(PrimitiveType type, Transform t, string name, float x, float y, float z, Vector3 scale, Material m, float yaw = 0f)
    {
        var p = Phase6Builder.Prim(type, t, name, m);
        p.localPosition = new Vector3(x, y, z);
        p.localScale = scale;
        p.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return p;
    }

    // המיקום = המרכז
    internal static Transform Cube(Transform t, string name, float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0f) =>
        Prim(PrimitiveType.Cube, t, name, x, y, z, new Vector3(sx, sy, sz), m, yaw);

    internal static Transform Cyl(Transform t, string name, float x, float y, float z, float diameter, float height, Material m) =>
        Prim(PrimitiveType.Cylinder, t, name, x, y, z, new Vector3(diameter, height * 0.5f, diameter), m);

    internal static Transform Ball(Transform t, string name, float x, float y, float z, float sx, float sy, float sz, Material m) =>
        Prim(PrimitiveType.Sphere, t, name, x, y, z, new Vector3(sx, sy, sz), m);

    internal static Transform Point(Transform t, string name, float x, float y, float z, float pitch = 0f, float yaw = 0f, float roll = 0f)
    {
        var p = new GameObject(name).transform;
        p.SetParent(t, false);
        p.localPosition = new Vector3(x, y, z);
        p.localRotation = Quaternion.Euler(pitch, yaw, roll);
        return p;
    }

    internal static Light Lamp(Transform t, string name, float x, float y, float z, float r, float g, float b, float intensity, float range)
    {
        var l = Point(t, name, x, y, z).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(r, g, b);
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    internal static Light SpotLight(Transform t, string name, float x, float y, float z, float pitch, float yaw, float angle, float r, float g, float b, float intensity, float range)
    {
        var l = Lamp(t, name, x, y, z, r, g, b, intensity, range);
        l.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        l.type = LightType.Spot;
        l.spotAngle = angle;
        l.innerSpotAngle = angle * 0.45f;
        return l;
    }

    // טקסט בעולם, נקרא כשמסתכלים לכיוון +Z. height = גובה האותיות במטרים
    internal static void Label(Transform t, string name, string text, float x, float y, float z, float height, float r, float g, float b)
    {
        var label = Point(t, name, x, y, z).gameObject.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = height * 13f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = new Color(r, g, b);
        label.rectTransform.sizeDelta = new Vector2(8f, 2f);
    }

    static Material Tinted(string kind, string texture, float r, float g, float b, float strength) =>
        Light2D($"Night_{kind}_{Mathf.RoundToInt(r * 99)}_{Mathf.RoundToInt(g * 99)}_{Mathf.RoundToInt(b * 99)}_{Mathf.RoundToInt(strength * 100)}", texture, r, g, b, strength);

    static Transform Decal(Transform t, string name, Vector3 pos, Quaternion rot, float w, float h, Material m)
    {
        var q = Phase6Builder.Prim(PrimitiveType.Quad, t, name, m);
        q.localPosition = pos;
        q.localRotation = rot;
        q.localScale = new Vector3(w, h, 1f);
        var mr = q.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return q;
    }

    // השתקפות על כביש רטוב: פס אור שוכב, מהמקור (x, z) ולכיוון -Z (אל המצלמה)
    internal static Transform Streak(Transform t, string name, float x, float y, float z, float width, float length, float r, float g, float b, float strength) =>
        Decal(t, name, new Vector3(x, y, z - length * 0.5f), Quaternion.Euler(90f, 0f, 0f), width, length, Tinted("Streak", "Soft_Streak", r, g, b, strength));

    // הילה שפונה אל -Z
    static Transform Halo(Transform t, float x, float y, float z, float size, float r, float g, float b, float strength) =>
        Decal(t, "Halo", new Vector3(x, y, z), Quaternion.identity, size, size, Tinted("Halo", "Soft_Glow", r, g, b, strength));

    // משטח שטוח ב-y = 0 עם UV במטרים (4 מ' לחזרה), כדי שהגליות יהיו באותו גודל בכל מקום
    internal static Transform Ground(Transform t, string name, float x, float z, float width, float length, Material m, float y = 0f)
    {
        float w = width * 0.5f, l = length * 0.5f;
        var mesh = new Mesh { name = $"{name}_{width:0.#}x{length:0.#}" };
        mesh.vertices = new[] { new Vector3(-w, 0f, -l), new Vector3(-w, 0f, l), new Vector3(w, 0f, l), new Vector3(w, 0f, -l) };
        mesh.uv = mesh.vertices.Select(v => new Vector2((v.x + x) / 4f, (v.z + z) / 4f)).ToArray();
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        var p = Point(t, name, x, y, z);
        p.gameObject.AddComponent<MeshFilter>().sharedMesh = Keep(mesh);
        p.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
        return p;
    }

    // ---------- מכוניות ----------

    // front: 0 = רואים רק מאחור, 1 = פנסים מצוירים (ממול), 2 = גם אורות אמיתיים
    static void Car(string name, string model, float w, float h, float l, float tailX, float tailY, float tailW, float tailH, int front)
    {
        var root = new GameObject(name);
        var body = Point(root.transform, "Body", 0f, 0f, 0f);
        var fit = Put(body, "Cars/" + model, 0f, 0f, 0f, 0f, w, h, l);

        // המתיחה לאורך הופכת גלגלים לאליפסות: מחזירים אותם לעיגול
        var scale = fit.GetChild(0).localScale;
        foreach (var wheel in fit.GetComponentsInChildren<Transform>().Where(x => x.name.StartsWith("wheel-") && x.name.Count(c => c == '-') == 2))
        {
            var s = wheel.localScale;
            wheel.localScale = new Vector3(s.x, s.y, s.z * scale.y / scale.z);
        }

        Material tailOn = Glow("Night_Tail", 1f, 0.05f, 0.03f, 2.2f), tailBrake = Glow("Night_TailBrake", 1f, 0.08f, 0.04f, 7f);
        Material streakOn = Tinted("Streak", "Soft_Streak", 1f, 0.06f, 0.04f, 0.55f), streakBrake = Tinted("Streak", "Soft_Streak", 1f, 0.08f, 0.05f, 1.6f);
        var tail = new List<Renderer>();
        foreach (float s in new[] { -1f, 1f })
        {
            tail.Add(Cube(body, "Tail", s * tailX, tailY, -l * 0.5f + 0.13f, tailW, tailH, 0.3f, tailOn).GetComponent<Renderer>());
            tail.Add(Streak(root.transform, "TailStreak", s * tailX, 0.02f, -l * 0.5f, 0.75f, 7f, 1f, 0.06f, 0.04f, 0.55f).GetComponent<Renderer>());
            Halo(body, s * tailX, tailY, -l * 0.5f - 0.06f, 1.1f, 1f, 0.05f, 0.03f, 0.5f);
        }
        Cube(root.transform, "UnderShadow", 0f, 0.012f, 0f, w * 0.78f, 0.01f, l * 0.86f, Flat("Night_UnderCar", 0.004f, 0.004f, 0.006f, 0f));

        var beams = new List<Light>();
        Transform lights = null;
        if (front > 0)
        {
            lights = Point(body, "Front", 0f, 0f, 0f);
            var lamp = Glow("Night_HeadLamp", 1f, 0.96f, 0.86f, 9f);
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * w * 0.33f, z = l * 0.5f;
                Cube(lights, "HeadLamp", x, 0.70f, z - 0.12f, 0.34f, 0.15f, 0.28f, lamp);
                // הילה והשתקפות לכיוון הנסיעה: מי שמולנו רואה אותן
                Decal(lights, "HeadHalo", new Vector3(x, 0.70f, z + 0.1f), Quaternion.Euler(0f, 180f, 0f), 2.4f, 2.4f, Tinted("Halo", "Soft_Glow", 1f, 0.95f, 0.85f, 0.9f));
                if (front == 1) Decal(lights, "HeadStreak", new Vector3(x, 0.02f, z + 5f), Quaternion.Euler(90f, 180f, 0f), 1f, 10f, Tinted("Streak", "Soft_Streak", 1f, 0.95f, 0.85f, 0.9f));
                if (front == 2) beams.Add(SpotLight(lights, "Beam", x, 0.72f, z + 0.1f, 3.5f, s * 2f, 66f, 1f, 0.95f, 0.84f, 260f, 70f));
            }
        }

        var car = root.AddComponent<DriveCar>();
        Fill(car, ("body", body), ("beams", beams.ToArray()), ("front", lights != null ? lights.gameObject : null), ("tail", tail.ToArray()),
            ("tailOn", tailOn), ("tailBrake", tailBrake), ("streakOn", streakOn), ("streakBrake", streakBrake));
        Save(root);
    }

    // ---------- כביש ----------

    static void Rail(Transform t, float x, float from, float to)
    {
        for (float z = from; z < to - 0.1f; z += 10f) Put(t, "Racing/rail", x, 0f, z + 5f, 90f, 10f, 0.8f, 0.3f);
    }

    // עמוד תאורה: הזרוע מעל הכביש. האור האמיתי מגיע מ-DriveRoad
    static void StreetLamp(Transform t, float side, float z)
    {
        var post = Flat("Night_Post", 0.05f, 0.055f, 0.065f, 0.5f);
        Cyl(t, "Post", side * 6.9f, 3.85f, z, 0.16f, 7.7f, post);
        Cube(t, "Arm", side * 5.6f, 7.62f, z, 2.7f, 0.09f, 0.11f, post);
        Cube(t, "Bulb", side * LampX, LampY + 0.12f, z, 0.75f, 0.07f, 0.3f, Glow("Night_LampBulb", 1f, 0.76f, 0.46f, 6f));
        Halo(t, side * LampX, LampY, z - 0.2f, 3.2f, 1f, 0.72f, 0.40f, 0.55f);
        Streak(t, "LampStreak", side * 3.6f, 0.014f, z + 1f, 1.7f, 11f, 1f, 0.70f, 0.38f, 0.7f);
    }

    // המשטחים משותפים לקטע ולצומת: הכביש שלנו והכביש שממול
    static void Roads(Transform t)
    {
        Ground(t, "Road", 0f, Segment / 2f, RoadHalf * 2f, Segment, WetRoad());
        Ground(t, "Opposite", (MedianEnd + OppositeEnd) / 2f, Segment / 2f, MedianEnd - OppositeEnd, Segment, WetRoad());
    }

    static void Lines(Transform t, float from, float to)
    {
        var line = Flat("Night_RoadLine", 0.75f, 0.75f, 0.70f, 0.6f);
        foreach (float x in new[] { -LaneWidth * 1.5f, LaneWidth * 1.5f }) Cube(t, "Edge", x, 0.004f, (from + to) / 2f, 0.13f, 0.008f, to - from, line);
        for (float z = from; z < to - 1f; z += 10f)
            foreach (float x in new[] { -LaneWidth / 2f, LaneWidth / 2f, OncomingX - 1.6f }) Cube(t, "Dash", x, 0.004f, z + 2f, 0.13f, 0.008f, 4f, line);
    }

    static void BuildSegment(string name, int seed)
    {
        var rng = new System.Random(seed);
        var root = new GameObject(name);
        var t = root.transform;
        var verge = Flat("Night_Verge", 0.07f, 0.08f, 0.095f, 0.35f);
        Roads(t);
        Lines(t, 0f, Segment);
        Ground(t, "Median", (MedianEnd - RoadHalf) / 2f, Segment / 2f, -MedianEnd - RoadHalf, Segment, verge);
        Ground(t, "VergeRight", RoadHalf + 35f, Segment / 2f, 70f, Segment, verge);
        Ground(t, "VergeLeft", OppositeEnd - 30f, Segment / 2f, 60f, Segment, verge);
        Rail(t, RoadHalf + 0.35f, 0f, Segment);
        Rail(t, -RoadHalf - 0.35f, 0f, Segment);
        for (int k = 0; k < 4; k++) StreetLamp(t, k % 2 == 0 ? 1f : -1f, k * LampGap);
        var windows = new WindowMesh();
        Buildings(t, windows, rng, 13f, 1f, 0f, Segment);
        Buildings(t, windows, rng, 21f, -1f, 0f, Segment);
        windows.Build(t, name + "_Windows");
        Save(root);
    }

    // חלונות מוארים של כל הבניינים בקטע: Mesh אחד, שלושה צבעים
    class WindowMesh
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int>[] tris = { new List<int>(), new List<int>(), new List<int>() };

        public void Add(Vector3 c, Vector3 right, float w, float h, int color)
        {
            int i = v.Count;
            Vector3 r = right * w * 0.5f, u = Vector3.up * h * 0.5f;
            v.Add(c - r - u); v.Add(c - r + u); v.Add(c + r + u); v.Add(c + r - u);
            tris[color].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        public void Build(Transform t, string name)
        {
            var mesh = new Mesh { name = name, subMeshCount = 3 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, v.Select(p => new Vector2(p.x, p.y)).ToList());
            for (int i = 0; i < 3; i++) mesh.SetTriangles(tris[i], i);
            var go = Point(t, "Windows", 0f, 0f, 0f).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = Keep(mesh);
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.sharedMaterials = new[] { Glow("Night_WindowWarm", 1f, 0.68f, 0.32f, 1.5f), Glow("Night_WindowCool", 0.5f, 0.75f, 1f, 1.2f), Glow("Night_WindowDim", 0.5f, 0.3f, 0.15f, 0.7f) };
        }
    }

    // קופסאות כהות עם חלונות אל הכביש ואל מי שמגיע, ושלט ניאון פה ושם
    static void Buildings(Transform t, WindowMesh windows, System.Random rng, float near, float side, float from, float to)
    {
        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        var shell = Flat("Night_Building", 0.10f, 0.115f, 0.16f, 0.3f);
        for (float z = from; z < to - 7f;)
        {
            float length = Mathf.Min(R(11f, 17f), to - z), width = R(10f, 15f), height = R(9f, 30f), x0 = near + R(0f, 3f), cz = z + length / 2f;
            Cube(t, "Building", side * (x0 + width / 2f), height / 2f, cz, width, height, length - 1.2f, shell);
            for (float y = 4.2f; y < height - 1.2f; y += 2.9f)
            {
                for (float a = -length / 2f + 1.8f; a < length / 2f - 1.6f; a += 2.1f)
                    if (rng.NextDouble() < 0.42) windows.Add(new Vector3(side * (x0 - 0.03f), y, cz + a), Vector3.back * side, 1.1f, 1.5f, Shade(rng));
                for (float a = 1.4f; a < width - 1f; a += 2.2f)
                    if (rng.NextDouble() < 0.42) windows.Add(new Vector3(side * (x0 + a), y, cz - length / 2f + 0.57f), Vector3.right, 1.1f, 1.5f, Shade(rng));
            }
            if (rng.NextDouble() < 0.4)
            {
                bool pink = rng.Next(2) == 0;
                float sy = R(4.5f, 6.5f);
                Cube(t, "Neon", side * (x0 - 0.7f), sy, cz - length * 0.3f, 1.3f, 2.6f, 0.12f, pink ? Glow("Vig_NeonPink", 1f, 0.12f, 0.42f, 4f) : Glow("Vig_NeonCyan", 0.1f, 0.85f, 1f, 3.5f));
                if (pink) Halo(t, side * (x0 - 0.7f), sy, cz - length * 0.3f - 0.2f, 6f, 1f, 0.12f, 0.42f, 0.5f);
                else Halo(t, side * (x0 - 0.7f), sy, cz - length * 0.3f - 0.2f, 6f, 0.1f, 0.85f, 1f, 0.4f);
            }
            z += length;
        }
    }

    static int Shade(System.Random rng) { double k = rng.NextDouble(); return k < 0.5 ? 0 : k < 0.7 ? 1 : 2; }

    static void BuildCrossing()
    {
        var root = new GameObject("Road_Crossing");
        var t = root.transform;
        var verge = Flat("Night_Verge", 0.07f, 0.08f, 0.095f, 0.35f);
        var line = Flat("Night_RoadLine", 0.75f, 0.75f, 0.70f, 0.6f);
        var post = Flat("Night_Post", 0.05f, 0.055f, 0.065f, 0.5f);
        float cross = (CrossFrom + CrossTo) / 2f, wide = CrossTo - CrossFrom;
        Roads(t);
        Lines(t, 0f, 10f);
        Lines(t, 36f, Segment);
        // הרחוב החוצה, רק מחוץ לשני הכבישים (בלי חפיפה), והשוליים בארבע הפינות
        Ground(t, "Cross", RoadHalf + 45f, cross, 90f, wide, WetRoad());
        Ground(t, "Cross", OppositeEnd - 45f, cross, 90f, wide, WetRoad());
        Ground(t, "Cross", (MedianEnd - RoadHalf) / 2f, cross, -MedianEnd - RoadHalf, wide, WetRoad());
        foreach (var (from, to) in new[] { (0f, CrossFrom), (CrossTo, Segment) })
        {
            Ground(t, "Median", (MedianEnd - RoadHalf) / 2f, (from + to) / 2f, -MedianEnd - RoadHalf, to - from, verge);
            Ground(t, "VergeRight", RoadHalf + 35f, (from + to) / 2f, 70f, to - from, verge);
            Ground(t, "VergeLeft", OppositeEnd - 30f, (from + to) / 2f, 60f, to - from, verge);
        }
        Rail(t, RoadHalf + 0.35f, 0f, 10f);
        Rail(t, -RoadHalf - 0.35f, 0f, 10f);
        var windows = new WindowMesh();
        var rng = new System.Random(99);
        foreach (float side in new[] { 1f, -1f })
        {
            Buildings(t, windows, rng, side > 0f ? 13f : 21f, side, 0f, 14f);
            Buildings(t, windows, rng, side > 0f ? 13f : 21f, side, 36f, Segment);
        }
        windows.Build(t, "Crossing_Windows");

        Cube(t, "StopLine", 0f, 0.005f, StopLine, LaneWidth * 3f, 0.01f, 0.45f, line);
        foreach (float z in new[] { 17f, Halt + 3.1f })
            for (int i = 0; i < 8; i++) Cube(t, "Zebra", -4.2f + i * 1.2f, 0.005f, z, 0.6f, 0.01f, 2.4f, line);

        // רמזורים: זרוע מעל הכביש בצד הרחוק, ואחד נמוך ליד קו העצירה. כולם אדומים, עם השתקפות ארוכה
        Cyl(t, "SignalPost", 6.7f, 3.1f, 33f, 0.2f, 6.2f, post);
        Cube(t, "SignalArm", 2.5f, 6.1f, 33f, 8.6f, 0.13f, 0.13f, post);
        Signal(t, -1.6f, 5.35f, 32.9f, post);
        Signal(t, 1.6f, 5.35f, 32.9f, post);
        Cyl(t, "SignalPost", 6.3f, 1.7f, 16f, 0.14f, 3.4f, post);
        Signal(t, 6.3f, 3.0f, 15.85f, post);
        Streak(t, "RedStreak", -1.6f, 0.016f, 33f, 2.2f, 24f, 1f, 0.05f, 0.03f, 0.95f);
        Streak(t, "RedStreak", 1.6f, 0.016f, 33f, 2.2f, 24f, 1f, 0.05f, 0.03f, 0.95f);
        Streak(t, "RedStreak", 5.2f, 0.018f, 16f, 1.6f, 14f, 1f, 0.05f, 0.03f, 0.7f);
        Lamp(t, "RedRim", 1.5f, 2.7f, Halt + 4.9f, 1f, 0.08f, 0.05f, 7f, 7f);
        SpotLight(t, "CrossingLight", -4.3f, 7.4f, 20f, 90f, 0f, 100f, 1f, 0.76f, 0.46f, 55f, 16f);
        SpotLight(t, "CrossingLight", 4.3f, 7.4f, 28f, 90f, 0f, 100f, 1f, 0.76f, 0.46f, 55f, 16f);
        var face = SpotLight(t, "FaceLight", 1.1f, 2.0f, Halt + 0.9f, 8f, -27f, 50f, 0.9f, 0.95f, 1f, 5f, 6f);

        var other = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Car_Other"));
        other.transform.SetParent(t, false);
        other.transform.localPosition = new Vector3(-60f, 0f, Halt - 2f);
        other.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var source = root.AddComponent<AudioSource>();
        source.playOnAwake = false;
        var horn = other.AddComponent<AudioSource>();
        horn.playOnAwake = false; horn.spatialBlend = 0.5f; horn.minDistance = 10f; horn.maxDistance = 200f;

        Fill(root.AddComponent<RedLight>(), ("halt", Point(t, "Halt", 0f, 0f, Halt)), ("himself", Point(t, "Himself", 0f, 0f, Halt + 3.1f, 0f, 180f)),
            ("faceLight", face), ("otherCar", other.GetComponent<DriveCar>()), ("length", Segment), ("source", source), ("hornSource", horn));
        Save(root);
    }

    static void Signal(Transform t, float x, float y, float z, Material box)
    {
        Cube(t, "SignalBox", x, y, z, 0.42f, 1.15f, 0.3f, box);
        Material red = Glow("Night_SignalRed", 1f, 0.05f, 0.03f, 10f), off = Flat("Night_SignalOff", 0.03f, 0.035f, 0.03f, 0.6f);
        Ball(t, "Red", x, y + 0.35f, z - 0.13f, 0.28f, 0.28f, 0.14f, red);
        Ball(t, "Yellow", x, y, z - 0.13f, 0.28f, 0.28f, 0.14f, off);
        Ball(t, "Green", x, y - 0.35f, z - 0.13f, 0.28f, 0.28f, 0.14f, off);
        Halo(t, x, y + 0.35f, z - 0.3f, 3f, 1f, 0.05f, 0.03f, 1f);
    }

    static void BuildLampLight()
    {
        var root = new GameObject("Lamp_Light");
        var l = root.AddComponent<Light>();
        l.type = LightType.Spot; l.color = new Color(1f, 0.76f, 0.46f); l.intensity = 130f; l.range = 20f;
        l.spotAngle = 104f; l.innerSpotAngle = 46f; l.shadows = LightShadows.None;
        root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Save(root);
    }

    // הענן מעל המצלמה ולפניה (DriveMode מזיז). הטיפות נמתחות גם לפי תנועת המצלמה: מהירות
    static void BuildRain() => Save(Rain(null, "Drive_Rain", new Vector3(0f, 13f, 0f), new Vector3(34f, 56f, 0.1f), 5200f));

    // כמו Rain_Drop, אבל טיפות שצמודות למצלמה נעלמות ולא נמרחות כמו עמודים על המסך
    static Material RainMaterial()
    {
        string path = Root + "/Materials/Night_Rain.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Load<Material>(Root + "/Materials/Rain_Drop.mat")); AssetDatabase.CreateAsset(m, path); }
        const float near = 1.5f, far = 4f;
        m.SetFloat("_CameraFadingEnabled", 1f);
        m.SetFloat("_CameraNearFadeDistance", near); m.SetFloat("_CameraFarFadeDistance", far);
        m.SetVector("_CameraFadeParams", new Vector4(near, 1f / (far - near), 0f, 0f));
        m.EnableKeyword("_FADING_ON");
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Rain(Transform parent, string name, Vector3 pos, Vector3 box, float rate)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = main.prewarm = main.playOnAwake = true;
        main.duration = 2f;
        main.startLifetime = 1f;
        main.startSpeed = 15f;
        main.startSize = 0.016f;
        main.startColor = new Color(0.72f, 0.8f, 0.95f, 0.42f);
        main.maxParticles = 8000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        shape.rotation = new Vector3(90f, 0f, 0f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.03f;
        r.cameraVelocityScale = 0.02f;
        r.lengthScale = 1f;
        r.sharedMaterial = RainMaterial();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    static void BuildRoad()
    {
        var root = new GameObject("Drive_Road");
        var cars = new[] { "Traffic_Suv", "Traffic_Van", "Traffic_Taxi", "Traffic_Hatch", "Traffic_Luxury", "Traffic_Delivery" }.Select(n => Prefab(n).GetComponent<DriveCar>()).ToArray();
        Fill(root.AddComponent<DriveRoad>(),
            ("segments", "ABCD".Select(c => Prefab("Road_" + c)).ToArray()), ("crossing", Prefab("Road_Crossing").GetComponent<RedLight>()), ("cars", cars),
            ("oncoming", new[] { Prefab("Oncoming_Sedan").GetComponent<DriveCar>(), Prefab("Oncoming_Van").GetComponent<DriveCar>() }),
            ("lampLight", Prefab("Lamp_Light").GetComponent<Light>()),
            ("segmentLength", Segment), ("lampGap", LampGap), ("lampX", LampX), ("lampHeight", LampY), ("oncomingX", OncomingX));
        Save(root);
    }

    // ---------- סצנות הפתיחה ----------

    // כאן Shot ו-Shot2 נרשמים, וב-FinishSet נכתבים ל-VignetteSet
    static readonly List<(Transform a, Transform b, Transform c, Transform d, float fov)> pendingShots = new List<(Transform, Transform, Transform, Transform, float)>();

    // מצלמה מ- ואל, מבט מ- ואל, שדה ראייה
    internal static void Shot(Transform t, float x0, float y0, float z0, float x1, float y1, float z1, float lx0, float ly0, float lz0, float lx1, float ly1, float lz1, float fov) =>
        pendingShots.Add((Point(t, "CamFrom", x0, y0, z0), Point(t, "CamTo", x1, y1, z1), Point(t, "LookFrom", lx0, ly0, lz0), Point(t, "LookTo", lx1, ly1, lz1), fov));

    internal static void Shot2(Transform t, float x0, float y0, float z0, float x1, float y1, float z1, float lx0, float ly0, float lz0, float lx1, float ly1, float lz1, float fov) =>
        Shot(t, x0, y0, z0, x1, y1, z1, lx0, ly0, lz0, lx1, ly1, lz1, fov);

    struct Moment
    {
        public VignetteSet.Act act; public string target, from, to; public float at, seconds; public bool steady;
        public static Moment Move(string target, string from, string to, float at, float seconds, bool steady = false) =>
            new Moment { act = VignetteSet.Act.Move, target = target, from = from, to = to, at = at, seconds = seconds, steady = steady };
        public static Moment Show(string target, float at) => new Moment { act = VignetteSet.Act.Show, target = target, at = at };
        public static Moment Hide(string target, float at) => new Moment { act = VignetteSet.Act.Hide, target = target, at = at };
    }

    static Transform Find(GameObject root, string name)
    {
        var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        if (t == null) Debug.LogError($"{root.name}: no {name}");
        return t;
    }

    static void Actor(GameObject root, string at, GameObject prefab, bool seated, params (string, object)[] more)
    {
        var all = new List<(string, object)> { ("prefab", prefab), ("locomotion", Locomotion), ("height", 1.8f), ("seated", seated) };
        all.AddRange(more);
        Fill(Find(root, at).gameObject.AddComponent<VignetteActor>(), all.ToArray());
    }

    static void FinishSet(GameObject root, float seconds, string line, float lineAt, float lineSeconds, string focus, Moment[] moments, float secondShot = 0f, float shadowIn = 0f, float shadowOut = 0f)
    {
        var set = root.AddComponent<VignetteSet>();
        set.seconds = seconds; set.line = line; set.lineAt = lineAt; set.lineSeconds = lineSeconds;
        var so = new SerializedObject(set);
        var shots = so.FindProperty("shots");
        shots.arraySize = pendingShots.Count;
        for (int i = 0; i < pendingShots.Count; i++)
        {
            var p = shots.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("camFrom").objectReferenceValue = pendingShots[i].a;
            p.FindPropertyRelative("camTo").objectReferenceValue = pendingShots[i].b;
            p.FindPropertyRelative("lookFrom").objectReferenceValue = pendingShots[i].c;
            p.FindPropertyRelative("lookTo").objectReferenceValue = pendingShots[i].d;
            p.FindPropertyRelative("focus").objectReferenceValue = Find(root, i == 0 ? focus : "ShadowAt");
            p.FindPropertyRelative("at").floatValue = i == 0 ? 0f : secondShot;
            p.FindPropertyRelative("fov").floatValue = pendingShots[i].fov;
        }
        pendingShots.Clear();
        if (shadowOut > 0f) { Set(so, "shadowAt", Find(root, "ShadowAt")); Set(so, "shadowIn", shadowIn); Set(so, "shadowOut", shadowOut); }
        var cues = so.FindProperty("cues");
        cues.arraySize = moments.Length;
        for (int i = 0; i < moments.Length; i++)
        {
            var p = cues.GetArrayElementAtIndex(i); var m = moments[i];
            p.FindPropertyRelative("act").enumValueIndex = (int)m.act;
            p.FindPropertyRelative("target").objectReferenceValue = Find(root, m.target);
            p.FindPropertyRelative("from").objectReferenceValue = m.from != null ? Find(root, m.from) : null;
            p.FindPropertyRelative("to").objectReferenceValue = m.to != null ? Find(root, m.to) : null;
            p.FindPropertyRelative("at").floatValue = m.at;
            p.FindPropertyRelative("seconds").floatValue = m.seconds;
            p.FindPropertyRelative("steady").boolValue = m.steady;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Save(root);
    }

    static void BuildOffice()
    {
        var root = new GameObject("Vignette_Office");
        pendingShots.Clear();
        Stage11Night7Sets.Office(root.transform);
        // הטלפון כבוי עד שמתקשרים
        Find(root, "PhoneOn").gameObject.SetActive(false);
        Find(root, "PhoneLight").gameObject.SetActive(false);
        // הקלדה: הידיים זזות מעט, לסירוגין
        Transform l = Find(root, "HandL"), r = Find(root, "HandR");
        Point(root.transform, "L0", l.localPosition.x, l.localPosition.y, l.localPosition.z, 6f, 90f); Point(root.transform, "L1", l.localPosition.x + 0.02f, l.localPosition.y - 0.012f, l.localPosition.z - 0.04f, 10f, 86f);
        Point(root.transform, "R0", r.localPosition.x, r.localPosition.y, r.localPosition.z, 6f, 90f); Point(root.transform, "R1", r.localPosition.x + 0.02f, r.localPosition.y - 0.012f, r.localPosition.z + 0.04f, 10f, 94f);
        Actor(root, "Actor", Hero, true, ("lean", 10f), ("seat", Find(root, "Seat")), ("handL", l), ("handR", r), ("footL", Find(root, "FootL")), ("footR", Find(root, "FootR")), ("look", Find(root, "Look")), ("curlL", 24f), ("curlR", 24f));

        var m = new List<Moment>();
        void Type(float from, float to)
        {
            for (float a = from; a < to; a += 0.44f)
            {
                m.Add(Moment.Move("HandL", "L0", "L1", a, 0.16f)); m.Add(Moment.Move("HandL", "L1", "L0", a + 0.2f, 0.16f));
                m.Add(Moment.Move("HandR", "R0", "R1", a + 0.13f, 0.16f)); m.Add(Moment.Move("HandR", "R1", "R0", a + 0.33f, 0.1f));
            }
        }
        Type(0.2f, 3.8f);
        // הטלפון מהבהב פעמיים. הוא מסתכל, והמשפט, וחוזר לעבוד
        foreach (float a in new[] { 3.9f, 5.3f })
            foreach (var n in new[] { "PhoneOn", "PhoneLight" }) { m.Add(Moment.Show(n, a)); m.Add(Moment.Hide(n, a + (a < 4f ? 0.9f : 2.6f))); }
        m.Add(Moment.Move("Look", "LookScreen", "LookPhone", 4.4f, 0.7f));
        m.Add(Moment.Move("Look", "LookPhone", "LookScreen", 7.4f, 0.8f));
        Type(8.4f, 11.8f);
        FinishSet(root, 12f, "One more hour. Then home.", 5.8f, 4f, "Focus", Order(m));
    }

    static void BuildBar()
    {
        var root = new GameObject("Vignette_Bar");
        pendingShots.Clear();
        Stage11Night7Sets.Bar(root.transform);
        // הכוס ביד ימין: הציר שלה לאורך X של היד
        var hand = Find(root, "HandR");
        foreach (var (name, x, d, h, mat) in new[] { ("Glass", -0.028f, 0.084f, 0.135f, Glass("Vig_Glass", 0.92f, 0.95f, 1f, 0.38f)), ("Drink", -0.012f, 0.074f, 0.09f, Glow("Vig_Whisky", 1f, 0.45f, 0.08f, 0.9f)) })
        {
            var c = Cyl(hand, name, x, -0.045f, 0f, d, h, mat);
            c.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        Actor(root, "Actor", Hero, true, ("lean", 8f), ("seat", Find(root, "Seat")), ("handL", Find(root, "HandL")), ("handR", hand), ("footL", Find(root, "FootL")), ("footR", Find(root, "FootR")), ("look", Find(root, "Look")), ("curlL", 12f), ("curlR", 38f));
        Actor(root, "Waiter", Npc("Npc_Waiter"), false);
        Actor(root, "GuestA", Npc("Npc_Guest3"), false);
        Actor(root, "GuestB", Npc("Npc_Guest2"), false);

        // לוגם, מניח, המשפט, ומיד שוב, עד הסוף
        FinishSet(root, 12f, "Just one drink.", 5.2f, 3.6f, "Focus", new[]
        {
            Moment.Move("HandR", "GlassDown", "GlassMouth", 1.2f, 1.1f), Moment.Move("Look", "LookGlass", "LookUp", 1.7f, 0.9f),
            Moment.Move("HandR", "GlassMouth", "GlassTilt", 2.4f, 0.7f),
            Moment.Move("HandR", "GlassTilt", "GlassDown", 3.6f, 1.1f), Moment.Move("Look", "LookUp", "LookGlass", 3.6f, 0.9f),
            Moment.Move("HandR", "GlassDown", "GlassMouth", 8.4f, 1.0f), Moment.Move("Look", "LookGlass", "LookUp", 8.8f, 0.9f),
            Moment.Move("HandR", "GlassMouth", "GlassTilt", 9.5f, 0.9f), Moment.Hide("Drink", 11f),
        });
    }

    static void BuildCarPark()
    {
        var root = new GameObject("Vignette_CarPark");
        pendingShots.Clear();
        Stage11Night7Sets.CarPark(root.transform);
        var car = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Car_Player"));
        car.transform.SetParent(Find(root, "CarAt"), false);
        Find(car, "Front").gameObject.SetActive(false);
        foreach (var r in car.GetComponentsInChildren<Transform>().Where(x => x.name == "TailStreak" || x.name == "Halo" || x.name == "UnderShadow").ToArray()) r.gameObject.SetActive(false);
        foreach (var r in car.GetComponentsInChildren<Renderer>().Where(x => x.name == "Tail")) r.enabled = false;
        // השתקפות ארוכה של הפנסים בצילום השני, אל המצלמה (-X)
        var front = Find(car, "Front");
        foreach (float s in new[] { -1f, 1f })
            Decal(front, "HeadStreak", new Vector3(s * 0.62f, 0.02f, 2.15f + 4f), Quaternion.Euler(90f, 180f, 0f), 1.1f, 8f, Tinted("Streak", "Soft_Streak", 1f, 0.95f, 0.85f, 0.9f));
        Rain(root.transform, "Rain", new Vector3(0f, 12f, -1f), new Vector3(30f, 24f, 0.1f), 2600f);
        Actor(root, "Actor", Hero, false, ("sway", 3.2f));

        // הולך, נעצר ליד הדלת. חיתוך: הצל עומד לפני המכונית (מופיע עוד לפני החיתוך), הפנסים נדלקים, והוא נעלם באור
        FinishSet(root, 11.5f, "Stop. Don't get in.", 5.2f, 3.6f, "Actor", new[]
        {
            Moment.Move("Actor", "Walk0", "Walk1", 0f, 2.3f, true), Moment.Move("Actor", "Walk1", "Walk2", 2.3f, 2.0f, true),
            Moment.Move("Actor", "Walk2", "Walk3", 4.3f, 1.7f, true), Moment.Move("Actor", "Walk3", "AtDoor", 6.0f, 0.7f),
            Moment.Hide("Actor", 7.6f), Moment.Show("Front", 8.7f),
        }, 7.6f, 6.6f, 10.4f);
    }

    static Moment[] Order(List<Moment> m) => m.OrderBy(x => x.at).ToArray();

    // ---------- Mode, Volume ----------

    static NightMode BuildMode()
    {
        var root = new GameObject("Mode_Drive");
        var mode = root.AddComponent<DriveMode>();
        var mover = root.AddComponent<LaneMover>();
        mover.steering = LaneMover.Steering.Free;
        mover.motion = new LaneMotion { lanes = 3, laneWidth = LaneWidth, steerSpeed = 5f, jumpHeight = 0f };
        mover.acceleration = 400f;  // מתחילים כבר בנסיעה
        mover.brake = 16f;
        var follow = root.AddComponent<FollowCam>();
        follow.offset = new Vector3(0f, 2.5f, -6.4f);
        follow.lookAt = new Vector3(0f, 1.15f, 9f);
        follow.xFollow = 0.8f; follow.xSmooth = 0.16f; follow.rollPerSpeed = 0.25f; follow.speedFov = 6f;
        var source = root.AddComponent<AudioSource>();
        source.playOnAwake = false;
        var engine = root.AddComponent<AudioSource>();
        engine.playOnAwake = false; engine.loop = true; engine.volume = 0.5f;

        var so = new SerializedObject(mode);
        // הוכחת התנועה, במהירות יחסית (22 שלנו פחות 10 שלהם). depth = אורך שתי מכוניות. נבדק על 2000 seeds
        Set(so, "lanes.length", 500f); Set(so, "lanes.startClear", 48f); Set(so, "lanes.endClear", 30f);
        Set(so, "lanes.minGap", 30f); Set(so, "lanes.maxGap", 42f); Set(so, "lanes.depth", 9f);
        Set(so, "lanes.speed", 12f); Set(so, "lanes.laneChange", 0.9f); Set(so, "lanes.reaction", 0.5f);
        Set(so, "lanes.allowLow", false); Set(so, "lanes.gateRate", 0f); Set(so, "lanes.warmup", 0.1f);
        Set(so, "lanes.blackoutRate", 0.65f); Set(so, "lanes.blackoutMin", 0.6f); Set(so, "lanes.blackoutMax", 1f);
        so.FindProperty("lanes.lanes").intValue = 3;
        so.FindProperty("lanes.maxStraight").intValue = 3;
        so.FindProperty("lanes.maxAttempts").intValue = 8000;
        Set(so, "mover", mover); Set(so, "follow", follow); Set(so, "source", source); Set(so, "engine", engine);
        Set(so, "roadPrefab", Prefab("Drive_Road").GetComponent<DriveRoad>());
        Set(so, "vignettes", new[] { "Vignette_Office", "Vignette_Bar", "Vignette_CarPark" }.Select(n => Prefab(n).GetComponent<VignetteSet>()).ToArray());
        Set(so, "rainPrefab", Prefab("Drive_Rain"));
        Set(so, "locomotion", Locomotion);
        so.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Mode_Drive.prefab");
        Object.DestroyImmediate(root);
        return prefab.GetComponent<NightMode>();
    }

    // חד וחי: כמעט בלי גרעיניות, צבעים מלאים, Bloom חזק לאורות. Night7_Accident_Volume הישן לא השתנה
    static VolumeProfile BuildVolume()
    {
        string path = Root + "/Settings/Night7_Drive_Volume.asset";
        AssetDatabase.DeleteAsset(path);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        Phase6Builder.Add<FilmGrain>(p).intensity.Override(0.06f);
        Phase6Builder.Add<Vignette>(p).intensity.Override(0.33f);
        var color = Phase6Builder.Add<ColorAdjustments>(p);
        color.saturation.Override(12f);
        color.contrast.Override(4f);
        color.colorFilter.Override(new Color(0.92f, 0.96f, 1f));
        color.postExposure.Override(0.25f);
        var bloom = Phase6Builder.Add<Bloom>(p);
        bloom.intensity.Override(1.1f);
        bloom.threshold.Override(0.95f);
        bloom.scatter.Override(0.65f);
        Phase6Builder.Add<Tonemapping>(p).mode.Override(TonemappingMode.Neutral);
        AssetDatabase.SaveAssets();
        return p;
    }
}
