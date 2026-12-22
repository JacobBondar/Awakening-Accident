using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// שלב 11 (A9): אופני ילדים לדמות בגובה 1.3 מ', עם נקודות אחיזה ל-HeroIK. מחליף את Bike.prefab באותו נתיב. הקדמה +Z
public static class Stage11BikeBuilder
{
    const string Path = "Assets/_Project/Prefabs/Art/Bike.prefab";
    const float R = 0.26f, CrankLength = 0.1f;

    [MenuItem("AwakeningAccident/Stage 11/Build Bike")]
    public static void Build()
    {
        var frame = Mat("Bike_Frame"); var tire = Mat("Bike_Tire"); var metal = Mat("Bike_Metal");
        var root = new GameObject("Bike");
        Transform t = root.transform;

        Vector3 rear = P(R, -0.42f), front = P(R, 0.46f), bb = P(0.29f, 0f), cluster = P(0.53f, -0.13f);
        Vector3 headTop = P(0.68f, 0.31f), headLow = P(0.55f, 0.35f), stem = P(0.78f, 0.28f);

        var wf = Wheel(t, "WheelFront", front, tire, metal);
        var wr = Wheel(t, "WheelRear", rear, tire, metal);

        Tube(t, "TopTube", cluster, headTop + Vector3.down * 0.03f, 0.018f, frame);
        Tube(t, "DownTube", bb, headLow, 0.02f, frame);
        Tube(t, "SeatTube", bb, cluster + (cluster - bb).normalized * 0.02f, 0.018f, frame);
        Tube(t, "HeadTube", headLow, headTop, 0.022f, frame);
        Tube(t, "SeatPost", cluster, P(0.6f, -0.165f), 0.012f, metal);
        foreach (float x in new[] { -0.045f, 0.045f })
        {
            Vector3 o = Vector3.right * x;
            Tube(t, "ChainStay", bb + o * 0.6f, rear + o, 0.011f, frame);
            Tube(t, "SeatStay", cluster + o * 0.5f, rear + o, 0.01f, frame);
            Tube(t, "Fork", headLow + o, front + o, 0.012f, frame);
        }
        Tube(t, "ForkCrown", headLow + Vector3.left * 0.05f, headLow + Vector3.right * 0.05f, 0.014f, frame);
        Tube(t, "Stem", headTop, stem, 0.014f, metal);

        Ball(t, "SeatBack", P(0.615f, -0.21f), new Vector3(0.15f, 0.05f, 0.13f), tire);
        Ball(t, "SeatNose", P(0.62f, -0.12f), new Vector3(0.07f, 0.045f, 0.2f), tire);

        var rig = root.AddComponent<BikeRig>();
        rig.seat = Point(t, "Seat", P(0.64f, -0.185f));

        // כידון: מוט ישר וידיות גומי שפונות מעט אחורה
        Transform Grip(string name, float side)
        {
            Vector3 inner = stem + Vector3.right * side * 0.14f, outer = stem + new Vector3(side * 0.25f, 0.005f, -0.04f);
            Tube(t, "Bar", stem, inner, 0.011f, metal);
            Tube(t, "GripRubber", inner, outer, 0.016f, tire);
            return Point(t, name, Vector3.Lerp(inner, outer, 0.5f));
        }
        rig.gripL = Grip("GripL", -1f); rig.gripR = Grip("GripR", 1f);

        rig.crank = Point(t, "Crank", bb);
        var ring = Phase6Builder.Prim(PrimitiveType.Cylinder, rig.crank, "Chainring", metal);
        ring.localPosition = Vector3.right * 0.045f; ring.localRotation = Quaternion.Euler(0, 0, 90f); ring.localScale = new Vector3(0.13f, 0.004f, 0.13f);
        Transform Pedal(string name, float side)
        {
            Vector3 axis = Vector3.right * side * 0.06f, end = axis + Vector3.up * side * CrankLength;
            Tube(rig.crank, "CrankArm", axis, end, 0.009f, metal);
            var p = Point(rig.crank, name, end + Vector3.right * side * 0.045f);
            var box = Phase6Builder.Prim(PrimitiveType.Cube, p, "PedalPlate", tire);
            box.localPosition = Vector3.down * 0.01f; box.localScale = new Vector3(0.08f, 0.02f, 0.07f);
            return p;
        }
        rig.pedalL = Pedal("PedalL", -1f); rig.pedalR = Pedal("PedalR", 1f);

        var so = new SerializedObject(root.AddComponent<BikeWheels>());
        var arr = so.FindProperty("wheels"); arr.arraySize = 2;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = wf; arr.GetArrayElementAtIndex(1).objectReferenceValue = wr;
        so.FindProperty("wheelRadius").floatValue = R;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);

        // IK Pass בשכבה הראשית
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Stage11AnimBuilder.ControllerPath);
        var layers = ctrl.layers; layers[0].iKPass = true; ctrl.layers = layers;
        EditorUtility.SetDirty(ctrl);

        // ה-prefab נבנה מחדש, אז מחברים אותו שוב ללילה 2
        var n2 = AssetDatabase.LoadAssetAtPath<NightProfile>("Assets/_Project/Nights/Night2_80s.asset");
        n2.vehiclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        EditorUtility.SetDirty(n2);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 bike built");
    }

    static Vector3 P(float y, float z) => new Vector3(0f, y, z);
    static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{n}.mat");

    static Transform Point(Transform parent, string name, Vector3 pos)
    {
        var p = new GameObject(name).transform;
        p.SetParent(parent, false); p.localPosition = pos;
        return p;
    }

    static void Tube(Transform parent, string name, Vector3 a, Vector3 b, float r, Material m)
    {
        var c = Phase6Builder.Prim(PrimitiveType.Cylinder, parent, name, m);
        c.localPosition = (a + b) / 2f;
        c.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        c.localScale = new Vector3(r * 2f, (b - a).magnitude / 2f, r * 2f);
    }

    static void Ball(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
    {
        var s = Phase6Builder.Prim(PrimitiveType.Sphere, parent, name, m);
        s.localPosition = pos; s.localScale = size;
    }

    // צמיג מקטעי צינור במעגל, וחישורים
    static Transform Wheel(Transform parent, string name, Vector3 pos, Material tire, Material metal)
    {
        var w = Point(parent, name, pos);
        const int n = 20;
        Vector3 On(int i, float r) { float a = i * Mathf.PI * 2f / n; return new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * r; }
        for (int i = 0; i < n; i++)
        {
            Tube(w, "Tire", On(i, R - 0.02f) * 1.0f, On(i + 1, R - 0.02f), 0.02f, tire);
            if (i % 2 == 0) Tube(w, "Spoke", Vector3.zero, On(i, R - 0.03f), 0.003f, metal);
        }
        Tube(w, "Hub", Vector3.left * 0.05f, Vector3.right * 0.05f, 0.018f, metal);
        return w;
    }
}
