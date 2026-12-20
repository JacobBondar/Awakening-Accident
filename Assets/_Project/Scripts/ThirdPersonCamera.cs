using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// מצלמה מאחורי הכתף. מתקרבת מיד כשיש קיר, ומתרחקת באיטיות כשהוא נעלם.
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
    public float shake;                         // מטרים. רעידה (ליל 7: הפנסים מתקרבים). 0 = בלי

    float yaw, pitch = 12f, currentDistance;
    bool wasLocked;

    public void SnapBehind(Transform player)
    {
        yaw = player.eulerAngles.y;
        pitch = 12f;
        currentDistance = distance * zoom;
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
        Vector3 origin = target.position;
        Vector3 shoulder = origin + rot * Vector3.right * shoulderOffset * zoom;
        if (Physics.SphereCast(origin, collisionRadius, shoulder - origin, out RaycastHit sh,
                shoulderOffset * zoom, collisionMask, QueryTriggerInteraction.Ignore))
            shoulder = origin + (shoulder - origin).normalized * sh.distance;

        float want = distance * zoom;
        Vector3 back = rot * Vector3.back;
        float allowed = want;
        if (Physics.SphereCast(shoulder, collisionRadius, back, out RaycastHit hit, want, collisionMask, QueryTriggerInteraction.Ignore))
            allowed = Mathf.Max(0.2f, hit.distance);

        currentDistance = allowed < currentDistance ? allowed : Mathf.Lerp(currentDistance, allowed, Time.deltaTime * 4f);
        Vector3 pos = shoulder + back * currentDistance;
        if (shake > 0f && Time.timeScale > 0f) pos += Random.insideUnitSphere * shake; // בלי רעידה ב-Pause
        transform.SetPositionAndRotation(pos, rot);
    }
}
