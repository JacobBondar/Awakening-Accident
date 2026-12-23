using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Stage11Night7Builder;

// צורות לסרט הפתיחה שמחזיקות מקרוב: כוסות ובקבוקים (חריטה), דשבורד (שיחול), הגה, דפים, שלטים.
// ה-Meshes בנכס משלהם, מתעדכנים במקום: בנייה חוזרת לא שוברת הפניות. לא נוגעים ב-Night7_Meshes.
static class Stage12OpeningProps
{
    const string MeshPath = "Assets/_Project/Prefabs/Opening/Opening_Meshes.asset";

    // ---------- Meshes ----------

    class Shape
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> tris = new List<int>();

        // מרובע עם נורמל לכל פינה. הסדר מתהפך לבד לפי הנורמל
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            int i = v.Count;
            v.AddRange(new[] { a, b, c, d }); n.AddRange(new[] { na, nb, nc, nd });
            uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            int i = v.Count;
            v.AddRange(new[] { a, b, c }); n.AddRange(new[] { normal, normal, normal });
            uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one });
            Tri(i, i + 1, i + 2);
        }

        void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (face.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0f) (b, c) = (c, b);
            tris.Add(a); tris.Add(b); tris.Add(c);
        }

        public Mesh Save(string name)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().FirstOrDefault(m => m.name == name);
            if (mesh == null)
            {
                mesh = new Mesh { name = name };
                if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null) AssetDatabase.CreateAsset(mesh, MeshPath);
                else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
            }
            mesh.Clear();
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }

    static Transform Object(Transform t, string name, Mesh mesh, Material m, Vector3 pos)
    {
        var p = Point(t, name, pos.x, pos.y, pos.z);
        p.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        p.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
        return p;
    }

    // סיבוב פרופיל סביב Y. זוגות (רדיוס, גובה) מלמטה: תחתית, צד, ואם רוצים חלל, חזרה פנימה. חלק סביב, קשה בין קטע לקטע
    internal static Mesh Lathe(string name, params float[] p)
    {
        const int Sides = 28;
        var s = new Shape();
        for (int k = 0; k + 3 < p.Length; k += 2)
        {
            float r0 = p[k], y0 = p[k + 1], r1 = p[k + 2], y1 = p[k + 3];
            var flat = new Vector2(y1 - y0, r0 - r1).normalized;
            if (flat == Vector2.zero) continue;
            for (int i = 0; i < Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides, b = (i + 1) * Mathf.PI * 2f / Sides;
                Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 na = da * flat.x + Vector3.up * flat.y, nb = db * flat.x + Vector3.up * flat.y;
                s.Quad(da * r0 + Vector3.up * y0, da * r1 + Vector3.up * y1, db * r1 + Vector3.up * y1, db * r0 + Vector3.up * y0, na, na, nb, nb);
            }
        }
        return s.Save(name);
    }

    internal static Transform Turn(Transform t, string name, Mesh mesh, Material m, float x, float y, float z) => Object(t, name, mesh, m, new Vector3(x, y, z));

    // פרופיל קמור (z, y) נמשך לאורך X. smooth: הפאות העליונות נראות מעוגלות
    internal static Transform Extrude(Transform t, string name, float x, float width, Material m, params float[] p)
    {
        var s = new Shape();
        int count = p.Length / 2;
        Vector3 At(int i, float side) => new Vector3(side * width * 0.5f, p[i % count * 2 + 1], p[i % count * 2]);
        Vector3 mid = Vector3.zero;
        for (int i = 0; i < count; i++) mid += At(i, 0f) / count;
        for (int i = 0; i < count; i++)
        {
            Vector3 a = At(i, -1f), b = At(i + 1, -1f), c = At(i + 1, 1f), d = At(i, 1f);
            var normal = Vector3.Cross(b - a, Vector3.right).normalized;
            if (Vector3.Dot(normal, (a + b) * 0.5f - new Vector3(a.x, mid.y, mid.z)) < 0f) normal = -normal;
            s.Quad(a, b, c, d, normal, normal, normal, normal);
            foreach (float side in new[] { -1f, 1f }) s.Flat(At(i, side), At(i + 1, side), mid + Vector3.right * side * width * 0.5f, Vector3.right * side);
        }
        return Object(t, name, s.Save("Extrude_" + name), m, new Vector3(x, 0f, 0f));
    }

    // טבעת סביב Z
    internal static Mesh Torus(string name, float radius, float thick)
    {
        const int Around = 48, Tube = 12;
        var s = new Shape();
        Vector3 N(int i, int k)
        {
            float a = i * Mathf.PI * 2f / Around, b = k * Mathf.PI * 2f / Tube;
            return new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
        }
        Vector3 P(int i, int k)
        {
            float a = i * Mathf.PI * 2f / Around;
            return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius + N(i, k) * thick;
        }
        for (int i = 0; i < Around; i++)
            for (int k = 0; k < Tube; k++)
                s.Quad(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), N(i, k), N(i + 1, k), N(i + 1, k + 1), N(i, k + 1));
        return s.Save(name);
    }

    // שמשה: ארבע פינות (שמאל למטה, שמאל למעלה, ימין למעלה, ימין למטה כשמסתכלים החוצה). ה-UV במטרים, 0 באמצע הקו התחתון
    internal static Renderer Pane(Transform t, string name, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var s = new Shape();
        Vector3 right = (d - a).normalized, origin = (a + d) * 0.5f, out_ = Vector3.Cross(right, b - a).normalized, up = Vector3.Cross(out_, right);
        s.Quad(a, b, c, d, out_, out_, out_, out_);
        for (int i = 0; i < 4; i++) s.uv[i] = new Vector2(Vector3.Dot(s.v[i] - origin, right), Vector3.Dot(s.v[i] - origin, up));
        var r = Object(t, name, s.Save("Pane_" + name), m, Vector3.zero).GetComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    // קורה בין שתי נקודות
    internal static Transform Beam(Transform t, string name, Vector3 a, Vector3 b, float w, float h, Material m)
    {
        var c = Cube(t, name, 0f, 0f, 0f, w, h, Vector3.Distance(a, b), m);
        c.localPosition = (a + b) * 0.5f;
        c.localRotation = Quaternion.LookRotation(b - a);
        return c;
    }

    // ---------- דברים ----------

    // yaw = לאן מסתכל מי שקורא (0 = +Z, 90 = +X). pitch 90 = שוכב על שולחן
    internal static TextMeshPro Sign(Transform t, string text, float x, float y, float z, float pitch, float yaw, float height, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var l = Point(t, "Text", x, y, z, pitch, yaw).gameObject.AddComponent<TextMeshPro>();
        l.text = text;
        l.fontSize = height * 13f;
        l.alignment = align;
        l.textWrappingMode = TextWrappingModes.NoWrap;
        l.color = color;
        l.rectTransform.sizeDelta = new Vector2(4f, 2f);
        return l;
    }

    // דף מודפס על השולחן: כותרת, שורות, ומספרים בצד. קורא שפונה ל-+X
    internal static void Page(Transform t, float x, float y, float z, float yaw, int seed, Material paper, Material ink, Material mark = null)
    {
        var rng = new System.Random(seed);
        var p = Point(t, "Page", x, y, z, 0f, yaw);
        Cube(p, "Sheet", 0f, 0f, 0f, 0.29f, 0.002f, 0.205f, paper);
        Cube(p, "Ink", 0.12f, 0.0015f, 0.035f, 0.009f, 0.001f, 0.09f, ink);
        for (int i = 0; i < 11; i++)
        {
            float w = 0.06f + 0.05f * (float)rng.NextDouble(), row = 0.09f - i * 0.0195f;
            Cube(p, "Ink", row, 0.0015f, 0.085f - w * 0.5f, 0.0035f, 0.001f, w, ink);
            Cube(p, "Ink", row, 0.0015f, -0.065f, 0.0035f, 0.001f, 0.03f, ink);
        }
        if (mark != null) Cube(p, "Mark", -0.03f, 0.002f, -0.065f, 0.018f, 0.001f, 0.05f, mark);
    }

    static readonly float[] Bottle = { 0f, 0f, 0.041f, 0f, 0.041f, 0.17f, 0.036f, 0.195f, 0.016f, 0.225f, 0.014f, 0.29f, 0.017f, 0.29f, 0.017f, 0.305f, 0f, 0.305f };
    static readonly float[] Square = { 0f, 0f, 0.047f, 0f, 0.047f, 0.145f, 0.042f, 0.165f, 0.017f, 0.175f, 0.017f, 0.215f, 0.021f, 0.215f, 0.021f, 0.235f, 0f, 0.235f };

    internal static void BottleAt(Transform t, float x, float y, float z, bool tall, Material m, Material label, float size = 1f)
    {
        var b = Turn(t, "Bottle", tall ? Lathe("Bottle_Tall", Bottle) : Lathe("Bottle_Short", Square), m, x, y, z);
        b.localScale = Vector3.one * size;
        var l = Turn(b, "Label", tall ? Lathe("Label_Tall", 0.0418f, 0.05f, 0.0418f, 0.12f) : Lathe("Label_Short", 0.0478f, 0.035f, 0.0478f, 0.105f), label, 0f, 0f, 0f);
        l.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // כוס וויסקי: קיר דק, תחתית עבה. liquid = הנוזל, בגובה 1 = מלאה
    internal static Material frost;      // לכוס שביד

    internal static Transform Tumbler(Transform t, string name, float x, float y, float z, Material glass, Material thick, Material drink, float full, out Transform liquid)
    {
        var g = Point(t, name, x, y, z);
        Turn(g, "Wall", Lathe("Glass_Wall", 0.036f, 0.012f, 0.0415f, 0.125f, 0.039f, 0.125f, 0.034f, 0.014f), glass, 0f, 0f, 0f);
        Turn(g, "Base", Lathe("Glass_Base", 0f, 0f, 0.034f, 0f, 0.036f, 0.012f, 0f, 0.013f), thick, 0f, 0f, 0f);
        Turn(g, "Rim", Lathe("Glass_Rim", 0.042f, 0.1235f, 0.042f, 0.1255f, 0.0385f, 0.1255f), thick, 0f, 0f, 0f);
        // פס מט עם חיתוכים סביב החצי העליון: מסתיר את האצבעות שמאחור, אחרת הן נראות כאילו הן בתוך הכוס
        if (frost != null)
        {
            Turn(g, "Frost", Lathe("Glass_Frost", 0.0392f, 0.055f, 0.0420f, 0.112f), frost, 0f, 0f, 0f);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10f;
                var cut = Cube(g, "Cut", Mathf.Cos(a) * 0.0408f, 0.083f, Mathf.Sin(a) * 0.0408f, 0.0018f, 0.056f, 0.0026f, thick);
                cut.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, -2.8f);
            }
        }
        liquid = Turn(g, "Liquid", Lathe("Glass_Liquid", 0f, 0f, 0.0335f, 0f, 0.037f, 0.082f, 0f, 0.082f), drink, 0f, 0.0135f, 0f);
        liquid.localScale = new Vector3(1f, full, 1f);
        return g;
    }
}
