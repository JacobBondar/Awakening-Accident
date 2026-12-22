using System.Collections.Generic;
using UnityEngine;

// בונה מסלול נתיבים מ-LaneData: כביש לכיוון +Z, מכשולים, רחוב בצדדים, מסתורים לצל, ויעד בסוף. דטרמיניסטי לפי seed
public static class LaneLevelBuilder
{
    const float Behind = 45f, Beyond = 45f, VergeWidth = 60f;

    public static LevelInfo Build(LaneData d, LaneKit kit, LaneMotion lanes, int seed, Transform parent)
    {
        var root = new GameObject("Level_Lanes").transform;
        root.SetParent(parent, false);
        var rng = new System.Random(seed);
        float half = lanes.lanes * lanes.laneWidth * 0.5f;      // חצי רוחב הכביש
        float from = -Behind, to = d.length + Beyond, mid = (from + to) * 0.5f, len = to - from;

        // קרקע: שלושה לוחות, המדרכה גבוהה ב-12 ס"מ
        Slab(root, "Road", kit.roadMaterial, new Vector3(0f, -0.1f, mid), new Vector3(half * 2f + 0.6f, 0.2f, len));
        float walk = half + 0.3f + kit.sidewalkWidth * 0.5f;
        for (int s = -1; s <= 1; s += 2)
        {
            Slab(root, "Sidewalk", kit.sidewalkMaterial, new Vector3(s * walk, -0.04f, mid), new Vector3(kit.sidewalkWidth, 0.32f, len));
            float inner = half + 0.3f + kit.sidewalkWidth;
            Slab(root, "Verge", kit.vergeMaterial, new Vector3(s * (inner + VergeWidth * 0.5f), -0.02f, mid), new Vector3(VergeWidth, 0.2f, len));
        }
        Lines(root, kit.lineMaterial, lanes, from, to);
        LevelBuilder.AddFallZone(root, new Vector3(0f, -6f, mid), new Vector2(VergeWidth * 2f + 20f, len));

        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(root, false);

        var info = root.gameObject.AddComponent<LevelInfo>();
        info.spawnPoint = spawn;
        for (float z = 0f; z < d.length; z += 25f) info.route.Add(root.TransformPoint(new Vector3(0f, 0f, z)));
        info.route.Add(root.TransformPoint(new Vector3(0f, 0f, d.length)));

        var track = root.gameObject.AddComponent<LaneTrack>();
        track.Data = d;
        Obstacles(d, kit, lanes, rng, root, track);

        var goal = Object.Instantiate(kit.goal, root);
        goal.transform.localPosition = new Vector3(0f, 0f, d.length + kit.goalDistance);
        track.Shed = goal.GetComponentInChildren<ShedGoal>();
        var finish = new GameObject("Finish") { layer = LayerMask.NameToLayer("Ignore Raycast") };
        finish.transform.SetParent(root, false);
        finish.transform.localPosition = new Vector3(0f, 2f, d.length + 1f);
        var box = finish.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(half * 2f + 2f, 6f, 4f);
        finish.AddComponent<GoalTrigger>();

        Roadside(d, kit, rng, root, half, info);
        return info;
    }

    static void Obstacles(LaneData d, LaneKit kit, LaneMotion lanes, System.Random rng, Transform root, LaneTrack track)
    {
        for (int i = 0; i < d.rows.Count; i++)
        {
            var row = new LaneObstacle[d.rows[i].Length];
            // בשורה של קפיצה כל הנמוכים זהים: נקרא מיד כ"לקפוץ"
            var low = kit.low[rng.Next(kit.low.Length)];
            for (int l = 0; l < row.Length; l++)
            {
                var cell = d.rows[i][l];
                if (cell == LaneCell.Free) continue;
                var prefab = cell == LaneCell.Low ? low : kit.blocked[rng.Next(kit.blocked.Length)];
                var o = Object.Instantiate(prefab, root);
                o.transform.localPosition = new Vector3(lanes.LaneX(l), 0f, d.z[i]);
                o.transform.localRotation = cell == LaneCell.Low ? Quaternion.identity : Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 8f, 0f);
                o.SetHome();
                row[l] = o;
            }
            track.obstacles.Add(row);
        }
    }

    // מהכביש החוצה: פנסים ובלוקים על המדרכה, גדר, עצים, בתים
    static void Roadside(LaneData d, LaneKit kit, System.Random rng, Transform root, float half, LevelInfo info)
    {
        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        float walk = half + 0.3f, fenceX = walk + kit.sidewalkWidth, end = d.length + kit.goalDistance;
        var blocks = new List<(int side, float z)>();

        int side = rng.Next(2) * 2 - 1;
        for (float z = 24f; kit.cover.Length > 0 && z < d.length - 8f; z += kit.coverGap * R(0.8f, 1.2f))
        {
            var go = Place(kit.cover[rng.Next(kit.cover.Length)], root, new Vector3(side * (walk + 1.55f), 0.12f, z), 0f);
            blocks.Add((side, z));
            if (rng.NextDouble() < 0.7) side = -side;
            Physics.SyncTransforms();
            // רק הפינות הקרובות לשחקן שומרות על מסתור אמיתי, אבל ShadowFigure בודק את זה בעצמו
            if (go.TryGetComponent(out BoxCollider box)) info.AddBox(box.bounds);
        }

        for (int s = -1; s <= 1; s += 2)
        {
            for (float z = -Behind + 5f; z < end; z += kit.lampGap)
                if (kit.lamp != null && !blocks.Exists(b => b.side == s && Mathf.Abs(b.z - z) < 3.5f))
                    Place(kit.lamp, root, new Vector3(s * (walk + 0.35f), 0.12f, z + (s > 0 ? 0f : kit.lampGap * 0.5f)), s > 0 ? -90f : 90f);

            for (float z = -Behind + kit.fenceLength * 0.5f; kit.fence != null && z < end + 3f; z += kit.fenceLength)
                Place(kit.fence, root, new Vector3(s * (fenceX + 0.1f), 0.08f, z), 0f);

            for (float z = -Behind; kit.trees.Length > 0 && z < end + 20f; z += R(5f, 10f))
                Place(kit.trees[rng.Next(kit.trees.Length)], root, new Vector3(s * (fenceX + R(1.6f, 3f)), 0.08f, z), R(0f, 360f)).transform.localScale *= R(0.8f, 1.15f);

            for (float z = -Behind + R(0f, 6f); kit.houses.Length > 0 && z < end + 25f; z += kit.houseGap * R(0.9f, 1.25f))
                Place(kit.houses[rng.Next(kit.houses.Length)], root, new Vector3(s * (fenceX + 9.5f + R(0f, 1.5f)), 0.08f, z), s > 0 ? 90f : -90f).transform.localScale *= kit.houseScale;
        }
        // סוגר את הרחוב מאחורי המחסן
        for (float x = -fenceX - 6f; kit.trees.Length > 0 && x <= fenceX + 6f; x += 3f)
            Place(kit.trees[rng.Next(kit.trees.Length)], root, new Vector3(x, 0f, end + 14f + R(0f, 3f)), R(0f, 360f)).transform.localScale *= 1.2f;
    }

    static GameObject Place(GameObject prefab, Transform root, Vector3 pos, float yaw)
    {
        var go = Object.Instantiate(prefab, root);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return go;
    }

    static void Slab(Transform root, string name, Material mat, Vector3 pos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // סימוני הכביש ב-Mesh אחד: קו רצוף בשוליים, מקוטע בין הנתיבים (המקטעים הם תחושת המהירות)
    static void Lines(Transform root, Material mat, LaneMotion lanes, float from, float to)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        void Quad(float x, float z0, float z1, float w)
        {
            int i = v.Count;
            v.Add(new Vector3(x - w, 0f, z0)); v.Add(new Vector3(x - w, 0f, z1)); v.Add(new Vector3(x + w, 0f, z1)); v.Add(new Vector3(x + w, 0f, z0));
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        float half = lanes.lanes * lanes.laneWidth * 0.5f;
        Quad(-half + 0.05f, from, to, 0.05f);
        Quad(half - 0.05f, from, to, 0.05f);
        for (int l = 1; l < lanes.lanes; l++)
            for (float z = from; z < to; z += 5f) Quad(-half + l * lanes.laneWidth, z, z + 2.2f, 0.06f);

        var mesh = new Mesh { name = "RoadLines" };
        mesh.SetVertices(v);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject("RoadLines");
        go.transform.SetParent(root, false);
        go.transform.localPosition = Vector3.up * 0.015f;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }
}
