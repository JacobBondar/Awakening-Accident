using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// מצלמה מאחורי הכתף. מתקרבת בהדרגה לפני שקיר נכנס מאחוריה (מסתכלת קדימה לפי הסיבוב וההליכה), ומתרחקת לאט אחרי שהוא נעלם.
// רק אם המצלמה עצמה כבר הייתה נכנסת לקיר או מאחוריו היא מתקרבת מיד.
// גובה הציר הוא הקרקע האחרונה של השחקן, לא הדמות: בקפיצה המצלמה לא עולה, ולכן לא נתקעת בתקרה ולא עושה Zoom.
// שיחים, גזעים ומחסומים (LevelProps) לא מזיזים את המצלמה. מה שעומד ממש ביניהם נעשה שקוף למחצה.
public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] Transform target;          // CameraTarget של השחקן
    [SerializeField] LayerMask collisionMask;   // LevelWalls + Default
    public float distance = 3.5f;
    public float shoulderOffset = 0.5f;
    public float sensitivity = 0.12f;
    public float minPitch = -25f, maxPitch = 60f;
    public float collisionRadius = 0.25f;
    public float zoom = 1f;                     // 0 = צמוד לראש, 1 = מרחק מלא (משמש את הפתיחה)
    public bool inputEnabled = true;
    public bool watchOnly;                      // המצלמה נשארת במקום ומסתכלת על השחקן (נפילה לבור)
    public float shake;                         // מטרים. רעידה (ליל 7: הפנסים מתקרבים). 0 = בלי

    const float PivotSmooth = 0.12f, ReleaseDelay = 0.15f;
    const float PullIn = 0.08f;                                     // שניות. קיר שכבר נוגע בשוליים של המצלמה
    static readonly float[] Ahead = { 0.07f, 0.13f, 0.2f };        // שניות קדימה: איפה היא תהיה אם הסיבוב וההליכה יימשכו
    const float Whisker = 6f, WhiskerTime = 0.25f;                  // מעלות לכל צד, גם כשלא מסתובבים
    const float HardRadius = 0.1f;                                  // מטרים. כאן נגמר המרווח: אף פעם לא עוברים קיר

    float yaw, pitch = 12f, currentDistance;
    float pivotY, pivotVelocity, clearFor, shoulderNow;
    float lastYaw, yawRate;
    Vector3 lastTarget, velocity;
    ThirdPersonController controller;
    int propsMask;
    readonly RaycastHit[] hits = new RaycastHit[16];
    const float PropAlpha = 0.45f, PropFade = 0.2f;                 // כמה רואים אביזר שמסתיר את השחקן, ותוך כמה שניות
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), SurfaceId = Shader.PropertyToID("_Surface");
    class FadedProp { public Renderer renderer; public Material[] original; public float alpha = 1f; public bool blocking, swapped; }
    readonly List<FadedProp> faded = new List<FadedProp>();
    readonly Dictionary<Material, Material> seeThrough = new Dictionary<Material, Material>();
    MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        int props = LayerMask.NameToLayer("LevelProps");
        propsMask = props >= 0 ? 1 << props : 0;
        if (target) controller = target.GetComponentInParent<ThirdPersonController>();
    }
    bool wasLocked;

    public void SnapBehind(Transform player)
    {
        watchOnly = false;
        yaw = player.eulerAngles.y;
        pitch = 12f;
        currentDistance = distance * zoom;
        if (target) pivotY = target.position.y;
        pivotVelocity = 0f;
        shoulderNow = shoulderOffset;
        lastYaw = yaw; yawRate = 0f;
        if (target) lastTarget = target.position;
        velocity = Vector3.zero;
    }

    void UpdatePivot()
    {
        float y = target.position.y;
        if (Mathf.Abs(y - pivotY) > 3f) { pivotY = y; pivotVelocity = 0f; }            // הועבר למקום אחר
        else if (controller && controller.Airborne) pivotY = Mathf.Min(pivotY, y);      // באוויר: מחכים. נופלים מתחת לקרקע: יורדים איתו
        else pivotY = Mathf.SmoothDamp(pivotY, y, ref pivotVelocity, PivotSmooth);      // מחליק גם מדרגות
    }

    public IEnumerator WakeZoom(float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            zoom = Mathf.SmoothStep(0.08f, 1f, t / seconds);
            yield return null;
        }
        zoom = 1f;
    }

    void LateUpdate()
    {
        if (!target) return;
        if (watchOnly)
        {
            var look = Quaternion.LookRotation(target.position - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 6f);
            return;
        }
        var mouse = Mouse.current;
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        // נעילת הסמן שולחת delta גדול בפריים הראשון: מתעלמים מהעכבר בפריים שבו הסמן ננעל
        if (inputEnabled && mouse != null && locked && wasLocked)
        {
            Vector2 d = mouse.delta.ReadValue() * sensitivity;
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, minPitch, maxPitch);
        }
        wasLocked = locked;

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        UpdatePivot();
        Vector3 origin = target.position;
        origin.y = pivotY;
        Vector3 shoulder = origin + rot * Vector3.right * ShoulderWidth(origin, rot) * zoom;
        if (Physics.SphereCast(origin, collisionRadius, shoulder - origin, out RaycastHit sh,
                (shoulder - origin).magnitude, collisionMask, QueryTriggerInteraction.Ignore))
            shoulder = origin + (shoulder - origin).normalized * Mathf.Max(0f, sh.distance - 0.02f);

        float want = distance * zoom, dt = Time.deltaTime;
        Vector3 back = rot * Vector3.back;
        // רדיוס קטן יותר מהבדיקה של הכתף: אחרת הכתף שכבר נוגעת בקיר נתקעת בו, והמצלמה קופצת לראש או חודרת לקיר
        float allowed = Room(shoulder, back, collisionRadius * 0.8f, want);
        float hard = allowed < want ? Room(shoulder, back, HardRadius, want) : want;

        // כמה מהר להתקרב: כל בדיקה קדימה אומרת כמה מקום יהיה, ותוך כמה זמן צריך להגיע לשם
        TrackMotion(dt);
        float room = allowed, rate = (currentDistance - allowed) / PullIn;
        foreach (float t in Ahead) Look(origin + velocity * t, yaw + yawRate * t, t, want, ref room, ref rate);
        Look(origin, yaw - Whisker, WhiskerTime, want, ref room, ref rate);
        Look(origin, yaw + Whisker, WhiskerTime, want, ref room, ref rate);

        clearFor = room < want ? 0f : clearFor + dt;
        if (room < currentDistance) currentDistance = Mathf.Max(room, currentDistance - Mathf.Max(0f, rate) * dt);
        else if (clearFor == 0f || clearFor > ReleaseDelay || zoom < 1f)
            currentDistance = Mathf.Lerp(currentDistance, room, Mathf.Min(dt, 0.04f) * 4f);
        currentDistance = Mathf.Min(currentDistance, hard);
        Vector3 pos = shoulder + back * currentDistance;
        if (shake > 0f && Time.timeScale > 0f) pos += Random.insideUnitSphere * shake; // בלי רעידה ב-Pause
        transform.SetPositionAndRotation(pos, rot);
        FadeProps(pos, origin, dt);
    }

    float Room(Vector3 from, Vector3 back, float radius, float want) =>
        Physics.SphereCast(from, radius, back, out RaycastHit hit, want, collisionMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0.2f, hit.distance) : want;

    void Look(Vector3 origin, float toYaw, float seconds, float want, ref float room, ref float rate)
    {
        Quaternion rot = Quaternion.Euler(pitch, toYaw, 0f);
        Vector3 side = rot * Vector3.right * shoulderNow * zoom;
        if (Physics.Raycast(origin, side, side.magnitude + 0.05f, collisionMask, QueryTriggerInteraction.Ignore)) side = Vector3.zero;
        float free = Room(origin + side, rot * Vector3.back, collisionRadius * 0.8f, want);
        room = Mathf.Min(room, free);
        rate = Mathf.Max(rate, (currentDistance - free) / seconds);
    }

    // מהירות הסיבוב וההליכה, מוחלקות
    void TrackMotion(float dt)
    {
        if (dt <= 0f) return;
        float k = 1f - Mathf.Exp(-dt / 0.04f);
        yawRate = Mathf.Lerp(yawRate, Mathf.Clamp((yaw - lastYaw) / dt, -500f, 500f), k);
        Vector3 v = (target.position - lastTarget) / dt;
        v.y = 0f;
        velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude(v, 8f), k);
        lastYaw = yaw;
        lastTarget = target.position;
    }

    // כמה מקום יש לכתף לאורך כל הקו שהמצלמה עוברת בו, ועוד קצת לפני השחקן. מצמצמים את הכתף בהדרגה
    // לפני שפינה או בליטה בקיר נכנסת מאחוריה, במקום שהמצלמה תקפוץ אל הראש
    float ShoulderWidth(Vector3 origin, Quaternion rot)
    {
        Vector3 right = rot * Vector3.right, back = rot * Vector3.back;
        float free = shoulderOffset;
        for (float k = -0.8f; k <= currentDistance; k += 0.4f)
        {
            Vector3 dir = k < 0f ? -back : back;
            if (k != 0f && Physics.Raycast(origin, dir, Mathf.Abs(k) + 0.1f, collisionMask, QueryTriggerInteraction.Ignore)) continue;
            if (Physics.SphereCast(origin + back * k, collisionRadius, right, out RaycastHit h, shoulderOffset, collisionMask, QueryTriggerInteraction.Ignore))
                free = Mathf.Min(free, Mathf.Max(0f, h.distance - 0.05f));
        }
        shoulderNow = Mathf.MoveTowards(shoulderNow, free, Time.deltaTime * (free < shoulderNow ? 2.5f : 0.8f));
        return shoulderNow;
    }

    // מה שעומד בין המצלמה לשחקן נעשה שקוף למחצה בהדרגה, ולא נעלם: רואים גם אותו וגם את הדמות
    void FadeProps(Vector3 camPos, Vector3 look, float dt)
    {
        foreach (var f in faded) f.blocking = false;
        Vector3 d = look - camPos;
        int n = propsMask == 0 ? 0 : Physics.SphereCastNonAlloc(camPos - d.normalized * 0.3f, 0.2f, d.normalized, hits, d.magnitude - 0.2f, propsMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            foreach (var r in hits[i].collider.GetComponentsInChildren<Renderer>())
            {
                var f = faded.Find(x => x.renderer == r);
                if (f == null) faded.Add(f = new FadedProp { renderer = r, original = r.sharedMaterials });
                f.blocking = true;
            }

        for (int i = faded.Count - 1; i >= 0; i--)
        {
            var f = faded[i];
            if (!f.renderer) { faded.RemoveAt(i); continue; } // השלב נבנה מחדש
            f.alpha = Mathf.MoveTowards(f.alpha, f.blocking ? PropAlpha : 1f, dt * (1f - PropAlpha) / PropFade);
            if (f.alpha >= 1f && !f.blocking) { Restore(f); faded.RemoveAt(i); }
            else Apply(f);
        }
    }

    void Apply(FadedProp f)
    {
        if (!f.swapped)
        {
            f.renderer.sharedMaterials = System.Array.ConvertAll(f.original, SeeThrough);
            f.swapped = true;
        }
        for (int i = 0; i < f.original.Length; i++)
        {
            if (!CanFade(f.original[i])) continue;
            Color c = f.original[i].GetColor(BaseColorId);
            c.a = f.alpha;
            block.SetColor(BaseColorId, c);
            f.renderer.SetPropertyBlock(block, i);
        }
    }

    static void Restore(FadedProp f)
    {
        if (!f.renderer || !f.swapped) return;
        for (int i = 0; i < f.original.Length; i++) f.renderer.SetPropertyBlock(null, i);
        f.renderer.sharedMaterials = f.original;
    }

    // רק URP Lit/Unlit אטום. זכוכית וחומרים מיוחדים נשארים כמו שהם
    static bool CanFade(Material m) => m && m.HasProperty(BaseColorId) && m.HasProperty(SurfaceId) && m.GetFloat(SurfaceId) < 0.5f;

    // עותק שקוף אחד לכל חומר. ZWrite דולק, כדי שלא יראו את החלקים הפנימיים של המודל
    Material SeeThrough(Material m)
    {
        if (!CanFade(m)) return m;
        if (seeThrough.TryGetValue(m, out var t)) return t;
        t = new Material(m) { name = m.name + " (see-through)" };
        t.SetFloat(SurfaceId, 1f);
        t.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        t.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        t.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        t.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        t.SetFloat("_ZWrite", 1f);
        t.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        t.SetOverrideTag("RenderType", "Transparent");
        t.renderQueue = (int)RenderQueue.Transparent;
        return seeThrough[m] = t;
    }

    void OnDisable()
    {
        foreach (var f in faded) Restore(f);
        faded.Clear();
    }

    void OnDestroy()
    {
        foreach (var m in seeThrough.Values) Destroy(m); // נוצרו בזמן ריצה
    }
}