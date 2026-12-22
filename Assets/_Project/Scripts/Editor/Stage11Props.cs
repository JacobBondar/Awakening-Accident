using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// עזרים לבניית אביזרים מצורות פשוטות: לילות 4 ו-5
public static class Stage11Props
{
    const string Root = "Assets/_Project";

    // ---------- חומרים ----------

    public static Material Flat(string name, Color c, float smooth = 0.1f)
    {
        var m = Phase6Builder.Mat(name, c);
        m.SetFloat("_Smoothness", smooth);
        return m;
    }

    public static Material Glow(string name, Color c, float strength) => Phase6Builder.Emissive(name, c, strength);

    // שקוף, משני הצדדים. glow > 0: גם זוהר
    public static Material Clear(string name, Color c, float glow = 0f, float smooth = 0.3f)
    {
        var m = glow > 0f ? Phase6Builder.Emissive(name, c, glow) : Phase6Builder.Mat(name, c);
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_Cull", 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- צורות ----------

    public static Transform Node(Transform parent, string name, Vector3 pos, float yaw = 0f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    public static Transform Box(Transform t, Vector3 pos, Vector3 size, Material m, Vector3 euler = default, string name = "Box")
    {
        var b = Phase6Builder.Prim(PrimitiveType.Cube, t, name, m);
        b.localPosition = pos; b.localScale = size; b.localRotation = Quaternion.Euler(euler);
        return b;
    }

    // עומד על pos
    public static Transform Cyl(Transform t, Vector3 pos, float diameter, float height, Material m, string name = "Cylinder")
    {
        var c = Phase6Builder.Prim(PrimitiveType.Cylinder, t, name, m);
        c.localPosition = pos + Vector3.up * height / 2f; c.localScale = new Vector3(diameter, height / 2f, diameter);
        return c;
    }

    public static Transform Ball(Transform t, Vector3 pos, Vector3 size, Material m, string name = "Ball")
    {
        var c = Phase6Builder.Prim(PrimitiveType.Sphere, t, name, m);
        c.localPosition = pos; c.localScale = size;
        return c;
    }

    public static Transform Bar(Transform t, Vector3 a, Vector3 b, float d, Material m, string name = "Bar")
    {
        var c = Phase6Builder.Prim(PrimitiveType.Cylinder, t, name, m);
        c.localPosition = (a + b) / 2f; c.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); c.localScale = new Vector3(d, (b - a).magnitude / 2f, d);
        return c;
    }

    public static Transform Shape(Transform t, string name, Mesh mesh, Material m, Vector3 pos = default, Vector3 euler = default)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(t, false);
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    public static void NoShadow(Transform t)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public static Light Point(Transform t, Vector3 pos, Color c, float range, float intensity)
    {
        var l = Node(t, "Light", pos).gameObject.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        return l;
    }

    // כתב תלת ממדי. נקרא על ידי מי שמסתכל לכיוון +Z של הכתב (יעד: yaw 180 כדי לפנות ל-+Z)
    public static void Text(Transform t, string text, Vector3 pos, float yaw, float height, Color c)
    {
        var tmp = Node(t, "Text", pos, yaw).gameObject.AddComponent<TextMeshPro>();
        tmp.text = text; tmp.color = c; tmp.fontSize = height * 10f; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(6f, height * 1.5f);
    }

    // ---------- Colliders ----------

    public static void Solid(Transform t, Vector3 center, Vector3 size, string layer = "LevelProps")
    {
        var b = t.gameObject.AddComponent<BoxCollider>();
        b.center = center; b.size = size;
        t.gameObject.layer = Stage11LevelBuilder.EnsureLayer(layer);
    }

    // עמוד שמונה צלעות מארבע תיבות
    public static void SolidRound(Transform t, float radius, float height)
    {
        float r = radius * 0.98f;
        for (int i = 0; i < 4; i++)
            Solid(Node(t, "Collider", Vector3.zero, i * 45f), Vector3.up * height / 2f, new Vector3(2f * r * Mathf.Cos(Mathf.PI / 8f), height, 2f * r * Mathf.Sin(Mathf.PI / 8f)));
    }

    public static void SolidCapsule(Transform t, Vector3 basePos, float radius, float height)
    {
        var c = t.gameObject.AddComponent<CapsuleCollider>();
        c.center = basePos + Vector3.up * height / 2f; c.radius = radius; c.height = height;
        t.gameObject.layer = Stage11LevelBuilder.EnsureLayer("LevelProps");
    }

    // ---------- Meshes (נשמרים כנכסים, באותו GUID) ----------

    static Mesh SaveMesh(string folder, string name, Vector3[] v, int[] tri, bool twoSided)
    {
        if (twoSided)
        {
            // משטח דק: אותם קודקודים שוב, הפוכים
            int n = v.Length;
            var back = new List<int>(tri);
            for (int i = 0; i < tri.Length; i += 3) { back.Add(tri[i] + n); back.Add(tri[i + 2] + n); back.Add(tri[i + 1] + n); }
            v = v.Concat(v).ToArray();
            tri = back.ToArray();
        }
        Phase6Builder.Folder(folder);
        string path = $"{folder}/{name}.asset";
        // כותבים לתוך הנכס הקיים: CopySerialized משאיר את הצורה הישנה על המסך
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear();
        mesh.SetVertices(v);
        mesh.SetUVs(0, v.Select(p => new Vector2(p.x + p.z, p.y)).ToArray());
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // גוף סיבוב: זוגות (רדיוס, גובה) מלמטה למעלה, סביב Y. from-to במעלות (0 = +Z), חלק מהמעגל = פתוח ודו צדדי
    public static Mesh Lathe(string folder, string name, int segments, (float r, float y)[] p, float from = 0f, float to = 360f)
    {
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int s = 0; s <= segments; s++)
        {
            float a = Mathf.Lerp(from, to, s / (float)segments) * Mathf.Deg2Rad;
            foreach (var (r, y) in p) v.Add(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r));
        }
        int n = p.Length;
        for (int s = 0; s < segments; s++)
            for (int i = 0; i < n - 1; i++)
            {
                int a = s * n + i, b = a + n;
                tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        return SaveMesh(folder, name, v.ToArray(), tri.ToArray(), to - from < 359f);
    }

    // טבעת שוכבת (סביב Y)
    public static Mesh Torus(string folder, string name, float radius, float thick, int segments = 32, int sides = 10)
    {
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int s = 0; s <= segments; s++)
            for (int i = 0; i <= sides; i++)
            {
                float a = s * 2f * Mathf.PI / segments, b = i * 2f * Mathf.PI / sides, r = radius + Mathf.Cos(b) * thick;
                v.Add(new Vector3(Mathf.Sin(a) * r, Mathf.Sin(b) * thick, Mathf.Cos(a) * r));
            }
        int n = sides + 1;
        for (int s = 0; s < segments; s++)
            for (int i = 0; i < sides; i++)
            {
                int a = s * n + i, b = a + n;
                tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        return SaveMesh(folder, name, v.ToArray(), tri.ToArray(), false);
    }

    // בד מתוח בין ארבע פינות, שקוע באמצע
    public static Mesh Cloth(string folder, string name, float width, float depth, float sag, int n = 10)
    {
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int x = 0; x <= n; x++)
            for (int z = 0; z <= n; z++)
            {
                float a = x * 2f / n - 1f, b = z * 2f / n - 1f;
                v.Add(new Vector3(a * width / 2f, -sag * (1f - a * a * 0.6f) * (1f - b * b * 0.6f), b * depth / 2f));
            }
        for (int x = 0; x < n; x++)
            for (int z = 0; z < n; z++)
            {
                int a = x * (n + 1) + z, b = a + n + 1;
                tri.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        return SaveMesh(folder, name, v.ToArray(), tri.ToArray(), true);
    }

    // צללית קמורה בציר Z-Y (מאחור קדימה), מתוחה לרוחב. top = הרוחב למעלה. לכיסוי Colliders של מכוניות
    public static Mesh Prism(string folder, string name, Vector2[] profile, float baseY, float width, float topWidth)
    {
        float maxY = profile.Max(p => p.y);
        var line = new List<Vector2> { new Vector2(profile[0].x, baseY) };
        line.AddRange(profile);
        line.Add(new Vector2(profile[^1].x, baseY));
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int s = -1; s <= 1; s += 2)
            foreach (var p in line) v.Add(new Vector3(s * Mathf.Lerp(width, topWidth, Mathf.InverseLerp(baseY, maxY, p.y)) / 2f, p.y, p.x));
        int n = line.Count;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            tri.AddRange(new[] { i, n + j, n + i, i, j, n + j });
            if (i > 0 && i < n - 1) { tri.AddRange(new[] { 0, i + 1, i }); tri.AddRange(new[] { n, n + i, n + i + 1 }); }
        }
        return SaveMesh(folder, name, v.ToArray(), tri.ToArray(), false);
    }

    // לוח מרובע עם חור עגול באמצע, הפנים למעלה
    public static Mesh HolePlate(string folder, string name, float size, float radius, int segments = 32)
    {
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int s = 0; s <= segments; s++)
        {
            float a = s * 2f * Mathf.PI / segments, x = Mathf.Sin(a), z = Mathf.Cos(a);
            float k = size / 2f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            v.Add(new Vector3(x * radius, 0f, z * radius)); v.Add(new Vector3(x * k, 0f, z * k));
            if (s == 0) continue;
            int i = s * 2 - 2;
            tri.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
        }
        return SaveMesh(folder, name, v.ToArray(), tri.ToArray(), false);
    }

    // חץ שטוח על הרצפה, מצביע אל +Z
    public static Mesh Chevron(string folder, string name, float width, float length, float thick)
    {
        float w = width / 2f, tip = length / 2f, back = -length / 2f;
        var v = new[] { new Vector3(0f, 0f, tip - thick), new Vector3(0f, 0f, tip), new Vector3(w, 0f, back + thick), new Vector3(w, 0f, back), new Vector3(-w, 0f, back + thick), new Vector3(-w, 0f, back) };
        return SaveMesh(folder, name, v, new[] { 0, 1, 2, 0, 2, 3, 0, 4, 1, 0, 5, 4 }, false);
    }

    // ---------- אנשים ואנימציה ----------

    // Controller עם מצב אחד, ואם צריך עם IK
    public static AnimatorController Loop(string name, string clip, bool ik = false)
    {
        var ctrl = Phase6Builder.SingleClipController(name, clip, Stage11AnimBuilder.Clip(clip));
        var layers = ctrl.layers;
        layers[0].iKPass = ik;
        ctrl.layers = layers;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    public static GameObject Person(Transform parent, GameObject prefab, Vector3 pos, float yaw, float height, RuntimeAnimatorController ctrl)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
        go.transform.localScale *= height / Phase6Builder.Bounds(go).size.y;
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (!go.TryGetComponent(out Animator a)) a = go.GetComponentInChildren<Animator>();
        a.runtimeAnimatorController = ctrl; a.applyRootMotion = false;
        return go;
    }

    public static Transform Bone(GameObject go, string name) => go.GetComponentsInChildren<Transform>().First(t => t.name == name);

    // ---------- שמירה ----------

    public static GameObject Save(GameObject go, string folder)
    {
        Phase6Builder.Folder(folder);
        var p = PrefabUtility.SaveAsPrefabAsset(go, $"{folder}/{go.name}.prefab");
        Object.DestroyImmediate(go);
        return p;
    }

    public static T Asset<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a != null) return a;
        a = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    // Collectible: Trigger סביב, model מסתובב, טבעת זוהרת על הרצפה וחץ מעל
    public static Transform Item(Transform stand, string folder, string id, string label, Transform model, Color glow, float reach)
    {
        var item = Node(stand, "Item_" + id, Vector3.zero);
        item.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        var col = item.gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true; col.center = Vector3.up * 0.8f; col.radius = reach;
        var c = item.gameObject.AddComponent<Collectible>();
        c.id = id; c.label = label;
        model.SetParent(item, true);
        var so = new SerializedObject(c);
        so.FindProperty("model").objectReferenceValue = model;
        so.ApplyModifiedPropertiesWithoutUndo();
        var ring = Shape(item, "FloorRing", Torus(folder, "ItemFloorRing", 0.72f, 0.025f, 40, 6), Glow("Item_Ring", new Color(1f, 0.58f, 0.1f), 1.3f), Vector3.up * 0.03f);
        // חץ זוהר מעל הפריט, שרואים מעל ראשי האורחים (עמוד אור שקוף מכסה את המסך כשהמצלמה בתוכו)
        var beam = Shape(item, "Marker", Lathe(folder, "ItemMarker", 20, new[] { (0f, 0f), (0.13f, 0.24f), (0.1f, 0.29f), (0f, 0.3f) }), Glow("Item_Marker", new Color(1f, 0.58f, 0.1f), 1.3f), Vector3.up * 2.15f);
        NoShadow(ring); NoShadow(beam);
        Point(item, new Vector3(0f, 1.9f, 0.5f), glow, 4f, 3f);
        return item;
    }
}
