using System.Collections.Generic;
using UnityEngine;

// הכביש של ליל 7: קטעים מוכנים בשורה, צומת עם רמזור בסוף, מכוניות לפי TrafficRun, וכמה אורות אמיתיים שעוברים מפנס לפנס.
// הכול לפי המרחק שנסענו (Tick), בלי מצב. אחרי מוות פשוט חוזרים ל-0.
public class DriveRoad : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] GameObject[] segments;         // קטע כביש לאורך +Z, מתחיל ב-0
    [SerializeField] RedLight crossing;             // באורך של קטע אחד
    [SerializeField] DriveCar[] cars;               // התנועה, כל אחת בגודל carSize או פחות
    [SerializeField] DriveCar[] oncoming;           // בכביש שממול, רק לתפאורה
    [SerializeField] Light lampLight;
    public Vector3 carSize = new Vector3(1.9f, 1.6f, 4.5f);

    [Header("Must match the segments (Stage11Night7Builder)")]
    [SerializeField] float segmentLength = 50f;
    [SerializeField] float lampGap = 12.5f, lampX = 4.3f, lampHeight = 7.4f;    // לסירוגין: ימין, שמאל
    [SerializeField] float oncomingX = -10.4f;

    [Header("Look")]
    [SerializeField] int lampLights = 9;
    [SerializeField] float oncomingGap = 85f, oncomingSpeed = 0.9f;             // מהירות ביחס למהירות שלנו

    const int Behind = 1, Beyond = 4;               // קטעים לפני ההתחלה ואחרי הצומת

    TrafficRun run;
    readonly List<(DriveCar car, int row, float x)> traffic = new List<(DriveCar, int, float)>();
    readonly List<Transform> facing = new List<Transform>();
    Light[] lamps;
    (DriveCar car, Vector3 push, float yaw, float gap, float time) hit;  // gap: המרחק בינינו ברגע הפגיעה

    public RedLight Crossing { get; private set; }
    public float FinishZ { get; private set; }      // כאן הנהיגה נגמרת והרמזור מתחיל

    // finale = כמה מטרים לפני העצירה הסוף מתחיל
    public LevelInfo Build(TrafficRun traffic, LaneMotion lanes, int seed, float finale, Transform parent)
    {
        transform.SetParent(parent, false);
        run = traffic;
        var rng = new System.Random(seed);
        int last = Mathf.CeilToInt((run.RoadLength + finale - crossing.StopZ) / segmentLength);
        for (int i = -Behind; i <= last + Beyond; i++)
            if (i != last) Place(segments[rng.Next(segments.Length)], new Vector3(0f, 0f, i * segmentLength));
        Crossing = Place(crossing.gameObject, new Vector3(0f, 0f, last * segmentLength)).GetComponent<RedLight>();
        FinishZ = last * segmentLength + crossing.StopZ - finale;

        for (int r = 0; r < run.data.rows.Count; r++)
            for (int l = 0; l < lanes.lanes; l++)
                if (run.data.rows[r][l] != LaneCell.Free)
                    this.traffic.Add((Place(cars[rng.Next(cars.Length)].gameObject, Vector3.zero).GetComponent<DriveCar>(), r, lanes.LaneX(l)));
        for (int i = 0; i < 5; i++)
        {
            var t = Place(oncoming[rng.Next(oncoming.Length)].gameObject, Vector3.zero).transform;
            t.localRotation = Quaternion.Euler(0f, 180f, 0f);
            facing.Add(t);
        }

        lamps = new Light[lampLights];
        for (int i = 0; i < lampLights; i++) lamps[i] = Instantiate(lampLight, transform);

        // רצפה אחת לכל הכביש, בלי קוליידרים על המכוניות: הפגיעות מחושבות
        float from = -Behind * segmentLength, to = (last + Beyond + 1) * segmentLength;
        var floor = gameObject.AddComponent<BoxCollider>();
        floor.center = new Vector3(0f, -0.5f, (from + to) * 0.5f);
        floor.size = new Vector3(120f, 1f, to - from);

        var spawn = new GameObject("SpawnPoint").transform;
        spawn.SetParent(transform, false);
        var info = gameObject.AddComponent<LevelInfo>();
        info.spawnPoint = spawn;
        info.route.Add(transform.position);
        info.route.Add(transform.TransformPoint(new Vector3(0f, 0f, FinishZ)));
        Tick(0f, 0f);
        return info;
    }

    GameObject Place(GameObject prefab, Vector3 pos)
    {
        var go = Instantiate(prefab, transform);
        go.transform.localPosition = pos;
        return go;
    }

    public void Tick(float z, float dt)
    {
        hit.time += dt;
        foreach (var (car, row, x) in traffic)
        {
            var pos = new Vector3(x, 0f, run.RowZ(row, z));
            float yaw = 0f;
            if (hit.car == car) // נדחף קדימה והצידה, ונעצר
            {
                float k = 1f - Mathf.Exp(-3f * hit.time);
                pos += hit.push * k;
                pos.z = z + hit.gap + hit.push.z * k;   // נשאר לפנינו: אנחנו עדיין מהירים ממנו, ובלי זה ניכנס לתוכו
                yaw = hit.yaw * k;
            }
            car.transform.localPosition = pos;
            car.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // ממול: מיקום קבוע ביחס למרחק, ומי שעבר אותנו חוזר לסוף התור
        float moved = z * oncomingSpeed;
        int first = Mathf.CeilToInt((z + moved - 25f) / oncomingGap);
        for (int i = 0; i < facing.Count; i++)
        {
            int k = first + i, slot = (k % facing.Count + facing.Count) % facing.Count;
            facing[slot].localPosition = new Vector3(oncomingX - (k % 2 == 0 ? 0f : 3.2f), 0f, k * oncomingGap - moved);
        }

        // האורות האמיתיים תמיד בפנסים הקרובים, מקצת מאחורי המצלמה והלאה
        int lamp = Mathf.CeilToInt((z - 14f) / lampGap);
        for (int i = 0; i < lamps.Length; i++)
        {
            int k = lamp + i, slot = (k % lamps.Length + lamps.Length) % lamps.Length;
            float side = k % 2 == 0 ? 1f : -1f;
            lamps[slot].transform.localPosition = new Vector3(side * lampX, lampHeight, k * lampGap);
            lamps[slot].enabled = !Crossing.Covers(transform.TransformPoint(new Vector3(0f, 0f, k * lampGap)).z);
        }
    }

    public void Crash(int row, int lane, LaneMotion lanes, float fromX, float z)
    {
        float x = lanes.LaneX(lane), side = x >= fromX ? 1f : -1f;
        foreach (var t in traffic)
            if (t.row == row && Mathf.Abs(t.x - x) < 0.1f) hit = (t.car, new Vector3(side * 0.5f, 0f, 1.4f), side * 20f, run.RowZ(row, z) - z, 0f);
        if (hit.car != null) hit.car.Brake(true);
    }

    public void Restore()
    {
        if (hit.car != null) hit.car.Brake(false);
        hit = default;
        Tick(0f, 0f);
    }

    public void HideTraffic()
    {
        foreach (var t in traffic) t.car.gameObject.SetActive(false);
        foreach (var t in facing) t.gameObject.SetActive(false); // שלא יעמדו באמצע הצומת
    }
}
