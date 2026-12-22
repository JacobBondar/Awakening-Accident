using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// מצלמה מאחורי הכתף. מתקרבת מיד כשיש קיר, ומתרחקת באיטיות אחרי שהוא נעלם.
// גובה הציר הוא הקרקע האחרונה של השחקן, לא הדמות: בקפיצה המצלמה לא עולה, ולכן לא נתקעת בתקרה ולא עושה Zoom.
// שיחים, גזעים ומחסומים (LevelProps) לא מזיזים את המצלמה. מה שעומד ממש ביניהם מוסתר.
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

    float yaw, pitch = 12f, currentDistance;
    float pivotY, pivotVelocity, clearFor, shoulderNow;
    ThirdPersonController controller;
    int propsMask;
    readonly RaycastHit[] hits = new RaycastHit[16];
    readonly List<Renderer> hidden = new List<Renderer>();

    void Awake()
    {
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

        float want = distance * zoom;
        Vector3 back = rot * Vector3.back;
        float allowed = want;
        // רדיוס קטן יותר מהבדיקה של הכתף: אחרת הכתף שכבר נוגעת בקיר נתקעת בו, והמצלמה קופצת לראש או חודרת לקיר
        if (Physics.SphereCast(shoulder, collisionRadius * 0.8f, back, out RaycastHit hit, want, collisionMask, QueryTriggerInteraction.Ignore))
            allowed = Mathf.Max(0.2f, hit.distance);

        clearFor = allowed < want ? 0f : clearFor + Time.deltaTime;
        if (allowed < currentDistance) currentDistance = allowed;
        else if (clearFor == 0f || clearFor > ReleaseDelay || zoom < 1f)
            currentDistance = Mathf.Lerp(currentDistance, allowed, Time.deltaTime * 4f);
        Vector3 pos = shoulder + back * currentDistance;
        if (shake > 0f && Time.timeScale > 0f) pos += Random.insideUnitSphere * shake; // בלי רעידה ב-Pause
        transform.SetPositionAndRotation(pos, rot);
        HideProps(pos, origin);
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

    void HideProps(Vector3 camPos, Vector3 look)
    {
        ShowHidden();
        if (propsMask == 0) return;
        Vector3 d = look - camPos;
        int n = Physics.SphereCastNonAlloc(camPos - d.normalized * 0.3f, 0.2f, d.normalized, hits, d.magnitude - 0.2f, propsMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            foreach (var r in hits[i].collider.GetComponentsInChildren<Renderer>())
            {
                if (r.forceRenderingOff) continue;
                r.forceRenderingOff = true;
                hidden.Add(r);
            }
    }

    void ShowHidden()
    {
        foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        hidden.Clear();
    }

    void OnDisable() => ShowHidden();
}
