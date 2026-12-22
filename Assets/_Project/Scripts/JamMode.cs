using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// לילה 5, 2014: פקק תנועה. סושי לאישה, ואז אל המשטרה שלוקחת אותו לבית החולים.
// סכנות: אופנועים במעברים בין הנתיבים ובורות ביוב פתוחים. הצל נשאר רחוק מאחור (JamShadow).
public class JamMode : CollectMode
{
    [SerializeField] JamParams street = new JamParams();
    [SerializeField] JamKit kit;

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioSource source, hornsSource;
    [SerializeField] AudioClip carHorns;            // לולאה: הפקק
    [SerializeField] AudioClip policeTalk;          // בסוף
    [SerializeField] AudioClip babyCry;             // בסוף, אחרי שהניידת יוצאת

    JamData data;
    JamRefs refs;
    JamShadow shadow;

    public JamParams Street => street;
    public JamData StreetData => data;
    public JamShadow Follower => shadow;
    public IEnumerable<JamBike> Bikes => refs.bikes.Select(b => b.bike);

    public override LevelInfo BuildLevel(Transform parent)
    {
        for (int k = 0; k < 10; k++)
        {
            int seed = Nm.Seed + k;
            data = JamGenerator.Generate(seed, street, out int attempts);
            if (data == null) { Debug.LogError($"{Night.name}: no valid street for seed {seed}, trying the next one"); continue; }
            Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, {data.cars.Count} cars, route {data.route.Count * data.cell:0} m, {data.exposure:0.0} m between motorbikes, refuge every {data.worstRefuge:0.0} m");
            return JamStreet.Build(data, street, kit, seed, parent, out refs);
        }
        return null;
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        for (int i = 0; i < refs.bikes.Count; i++)
        {
            var (bike, path, laneFrom, marks) = refs.bikes[i];
            bike.Init(path, laneFrom, marks, Nm.Player, Nm.Seed * 31 + i);
        }

        // הצל עומד רק איפה שאפשר ללכת, ולא במעבר של אופנועים
        var spots = new List<Vector3>();
        var grid = level.grids[0];
        for (int x = 0; x < grid.walk.GetLength(0); x++)
            for (int y = 2; y < grid.walk.GetLength(1); y += 2)
            {
                var c = new Vector2Int(x, y);
                if (!grid.walk[x, y] || JamGenerator.InBikeGap(data, street, data.World(c))) continue;
                spots.Add(grid.World(c) + Vector3.up * (Mathf.Abs(data.World(c).x) > street.curb ? JamStreet.PavementTop : 0f));
            }
        shadow = Nm.CreateShadowCopy(level.transform).AddComponent<JamShadow>();
        shadow.Init(spots, Nm.Player, Nm.PlayerCamera.GetComponent<Camera>());

        if (hornsSource == null || carHorns == null) return;
        hornsSource.clip = carHorns;
        hornsSource.loop = true;
        hornsSource.Play();
    }

    static void Say(string text, float seconds = 3f)
    {
        if (HudUI.Instance != null) HudUI.Instance.Subtitle(text, seconds);
    }

    public override void OnStarted()
    {
        base.OnStarted();
        Say("Motorbikes! When the arrows flash, get between the cars.     Space  jump", 7f);
    }

    protected override void OnCollected(Collectible c)
    {
        Say("Phone: The baby is coming! Now!", 4f);
        if (HudUI.Instance != null) HudUI.Instance.Objective("The baby is coming! Reach the police", 8f);
    }

    // בור: מספיק שמרכז הגוף מעליו והרגליים לא באוויר. בלי זה רצים מעליו, כי הקפסולה כמעט ברוחב החור
    void Update()
    {
        if (Level == null || Nm.Busy || !MoveOn) return;
        Vector3 me = Level.transform.InverseTransformPoint(Nm.Player.position);
        if (me.y > 0.12f || me.y < -1f) return;
        foreach (var h in data.manholes)
            if ((new Vector2(me.x, me.z) - h).magnitude < JamGenerator.HoleRadius * 0.8f) { hole = Level.transform.TransformPoint(new Vector3(h.x, 0f, h.y)); Nm.Kill(DeathCause.Hole); return; }
    }

    Vector3 hole;

    // נשאב לאמצע הבור ונופל, והמצלמה מסתכלת מלמעלה
    public override IEnumerator DeathPose(DeathCause cause)
    {
        if (cause != DeathCause.Hole || (Nm.Player.position - hole).magnitude > 2f || !Nm.Player.TryGetComponent(out CharacterController cc)) { yield return base.DeathPose(cause); yield break; }
        Nm.PlayerCamera.watchOnly = true;
        cc.enabled = false;             // PlacePlayer מדליק
        Vector3 from = Nm.Player.position;
        float fall = 0f;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            fall += 9.8f * 1.5f * t * Time.deltaTime;
            Vector3 p = Vector3.Lerp(from, hole, t / 0.12f);
            Nm.Player.position = new Vector3(p.x, from.y - fall, p.z);
            yield return null;
        }
    }

    public override void OnRespawn()
    {
        foreach (var b in Bikes) b.ResetTo();
        shadow.ResetTo();
    }

    // ---------- הסוף: נכנס לניידת, והיא נוסעת עם אורות ----------

    public override IEnumerator BeforeEnd()
    {
        foreach (var b in Bikes) b.Stop();
        if (hornsSource != null) hornsSource.Stop();
        if (source != null && policeTalk != null) source.PlayOneShot(policeTalk);
        Say("Officer: Get in! We'll take you to the hospital.", 3.5f);
        yield return Nm.Transition.Fade(Color.black, 0f, 1f, 0.35f);

        // השחקן בתוך הניידת: מוסתר, וזז איתה. watchOnly מסתכל עליו מהצד, וכך המצלמה עוקבת אחרי הניידת
        var car = refs.police.transform;
        if (Nm.Player.TryGetComponent(out CharacterController cc)) cc.enabled = false;
        Nm.Controller.Animator.gameObject.SetActive(false);
        Nm.Player.position = car.position;
        var cam = Nm.PlayerCamera;
        cam.watchOnly = true;
        cam.transform.position = car.TransformPoint(new Vector3(-3.3f, 1.5f, 9f));
        cam.transform.rotation = Quaternion.LookRotation(car.position + Vector3.up * 1f - cam.transform.position);
        shadow.HoldAt(car.TransformPoint(new Vector3(-0.2f, 0f, -11.5f)), cam.transform.position);
        refs.police.Siren();
        yield return Nm.Transition.Fade(Color.black, 1f, 0f, 0.35f);
        Nm.Transition.Clear();

        Vector3 left = refs.gateL.localPosition, right = refs.gateR.localPosition;
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
            refs.gateL.localPosition = left + new Vector3(-1.9f * k, 0f, 0.35f * k);
            refs.gateR.localPosition = right + new Vector3(1.9f * k, 0f, 0.35f * k);
            yield return null;
        }

        if (source != null && babyCry != null) source.PlayOneShot(babyCry);
        float speed = 0f;
        for (float t = 0f; t < 2.6f; t += Time.deltaTime)
        {
            speed = Mathf.Min(16f, speed + 9f * Time.deltaTime);
            car.position += car.forward * speed * Time.deltaTime;
            Nm.Player.position = car.position;
            yield return null;
        }
        StartCoroutine(KeepDriving(car, speed)); // ממשיכה לנסוע בזמן ההבזק
    }

    IEnumerator KeepDriving(Transform car, float speed)
    {
        while (car != null && car.gameObject.activeInHierarchy)
        {
            car.position += car.forward * speed * Time.deltaTime;
            Nm.Player.position = car.position;
            yield return null;
        }
    }

    // הוא בתוך הניידת: אין תפיסת ראש, רק ההבזק
    public override IEnumerator EndPose() { yield break; }
}
