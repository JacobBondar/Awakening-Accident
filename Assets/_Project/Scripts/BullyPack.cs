using System.Collections.Generic;
using UnityEngine;

// שלושה נערים על אופניים שרודפים אחרי הילד. המרחק הוא ChaseGap ולא פיזיקה, ולכן הוא הוגן וקבוע.
// הם עוקפים מכשולים או קופצים מעליהם בעצמם. RunnerMode מזיז אותם אחרי השחקן, באותו פריים.
public class BullyPack : MonoBehaviour
{
    [SerializeField] GameObject[] prefabs;              // Npc_Bully1-3
    [SerializeField] GameObject bikePrefab;
    [SerializeField] Material[] frames;                 // צבע שלדה לכל אחד, מחליף את Bike_Frame
    [SerializeField] RuntimeAnimatorController locomotion;
    [SerializeField] float height = 1.62f;              // גדולים מהילד
    [SerializeField] float bikeFor = 1.35f;             // הגובה שהאופניים נבנו בשבילו

    class Rider
    {
        public Transform body;
        public BikeWheels wheels;
        public float x, xVelocity, y, z, speed, behind, side, wobble;
        public int lane;
    }

    // behind = מטרים אחרי הראשון, side = הנתיב ביחס לשחקן
    static readonly (float behind, int side, float x)[] Formation = { (0f, 0, 0.55f), (0.9f, -1, 0.1f), (1.7f, 1, -0.1f) };

    readonly List<Rider> riders = new List<Rider>();
    LaneMotion lanes;
    LaneData data;
    Vector3 origin;
    float shown, shownVelocity, finishZ;
    bool finishing;

    public float Shown => shown;            // המרחק שרואים, מחליק אל ChaseGap.Value
    public float FrontZ { get; private set; }

    public void Init(LaneMotion lanes, LaneData data, Vector3 origin)
    {
        this.lanes = lanes;
        this.data = data;
        this.origin = origin;
        for (int i = 0; i < prefabs.Length; i++)
        {
            var body = new GameObject("Bully" + (i + 1)).transform;
            body.SetParent(transform, false);
            CharacterFactory.Spawn(prefabs[i], body, height, locomotion, out Animator anim);
            var bike = Instantiate(bikePrefab, body);
            bike.transform.localPosition = Vector3.zero;
            bike.transform.localRotation = Quaternion.identity;
            bike.transform.localScale = Vector3.one * (height / bikeFor);
            if (frames != null && frames.Length > 0)
                foreach (var r in bike.GetComponentsInChildren<Renderer>())
                    if (r.sharedMaterial != null && r.sharedMaterial.name == "Bike_Frame") r.sharedMaterial = frames[i % frames.Length];
            var ik = anim.gameObject.AddComponent<HeroIK>();
            ik.Init(height);
            if (bike.TryGetComponent(out BikeRig rig)) ik.Ride(rig, height);
            anim.SetBool("Riding", true);
            var f = Formation[i % Formation.Length];
            riders.Add(new Rider { body = body, wheels = bike.GetComponent<BikeWheels>(), behind = f.behind, side = f.x, wobble = i * 2.1f, lane = Mathf.Clamp(lanes.lanes / 2 + f.side, 0, lanes.lanes - 1) });
        }
    }

    public void ResetTo(float gap, int playerLane)
    {
        finishing = false;
        shown = gap;
        shownVelocity = 0f;
        for (int i = 0; i < riders.Count; i++)
        {
            var r = riders[i];
            r.lane = Mathf.Clamp(playerLane + Formation[i % Formation.Length].side, 0, lanes.lanes - 1);
            r.x = TargetX(r);
            r.xVelocity = r.y = 0f;
        }
        Tick(0f, 0f, playerLane, 0f, gap);
    }

    // בסוף: כל אחד ממשיך לבד ובולם לפני z. ‏minGap = לא מתחילים קרוב מזה לשחקן, כדי שהדלת תמיד תספיק
    public void Finish(float playerZ, float z, float minGap)
    {
        finishing = true;
        finishZ = z;
        shown = Mathf.Max(shown, minGap);
        foreach (var r in riders)
        {
            r.z = playerZ - shown - r.behind;
            r.speed = 9f;
        }
    }

    float TargetX(Rider r) => lanes.LaneX(r.lane) + r.side;

    public void Tick(float dt, float playerZ, int playerLane, float speed, float gap)
    {
        if (dt > 0f) shown = Mathf.SmoothDamp(shown, gap, ref shownVelocity, 0.35f, 99f, dt);
        FrontZ = float.MinValue;
        for (int i = 0; i < riders.Count; i++)
        {
            var r = riders[i];
            float v = speed;
            if (finishing)
            {
                float stop = finishZ - r.behind * 0.35f;
                r.speed = Mathf.Min(r.speed + 4f * dt, Mathf.Sqrt(2f * 11f * Mathf.Max(0f, stop - r.z)));
                r.z += r.speed * dt;
                v = r.speed;
            }
            else r.z = playerZ - shown - r.behind;

            r.lane = PickLane(playerLane + Formation[i % Formation.Length].side, r.z, r.lane);
            if (dt > 0f) r.x = Mathf.SmoothDamp(r.x, TargetX(r), ref r.xVelocity, 0.16f, 99f, dt);
            r.y = Hop(r.lane, r.z, v);

            if (r.wheels != null) r.wheels.Speed = v;
            float sway = v > 1f ? Mathf.Sin((Time.time + r.wobble) * 7f) * 3f : 0f; // דוחפים חזק על הדוושות
            r.body.position = origin + new Vector3(r.x, r.y, r.z);
            r.body.rotation = Quaternion.Euler(0f, Mathf.Clamp(r.xVelocity * 3f, -20f, 20f), sway - Mathf.Clamp(r.xVelocity * 4f, -22f, 22f));
            FrontZ = Mathf.Max(FrontZ, r.z);
        }
    }

    // הנתיב הרצוי, או הקרוב אליו שלא חסום בשורה הבאה
    int PickLane(int want, float z, int now)
    {
        want = Mathf.Clamp(want, 0, lanes.lanes - 1);
        int row = data.NextRow(z - 1f);
        if (row >= data.rows.Count || data.z[row] - z > 11f) return want;
        if (data.rows[row][now] != LaneCell.Blocked && data.z[row] - z < 4f) return now; // לא מחליפים רגע לפני מכשול
        for (int d = 0; d < lanes.lanes; d++)
            for (int s = -1; s <= 1; s += 2)
            {
                int l = want + d * s;
                if (l >= 0 && l < lanes.lanes && data.rows[row][l] != LaneCell.Blocked) return l;
            }
        return want;
    }

    float Hop(int lane, float z, float speed)
    {
        float half = Mathf.Max(0.5f, speed * lanes.airTime * 0.5f);
        for (int i = Mathf.Max(0, data.NextRow(z - half)); i < data.rows.Count && data.z[i] < z + half; i++)
        {
            if (data.rows[i][lane] != LaneCell.Low) continue;
            float k = (data.z[i] - z) / half;
            return 0.85f * (1f - k * k);
        }
        return 0f;
    }
}
