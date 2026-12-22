using UnityEngine;

// מצלמה של לילה שנוסע קדימה (OwnsCamera): מאחור ומלמעלה, עוקבת לרוחב באיחור קטן, שדה הראייה נפתח עם המהירות.
// Cut = צילום קבוע (פתיחה, המחסן), Follow = חזרה חלקה אל השחקן. יושבת על ה-Mode ומזיזה את המצלמה הראשית.
[DefaultExecutionOrder(100)]
public class FollowCam : MonoBehaviour
{
    public Vector3 offset = new Vector3(0f, 2.6f, -4.9f);
    public Vector3 lookAt = new Vector3(0f, 1.05f, 6.5f);
    public float xFollow = 0.85f, xSmooth = 0.09f;
    public float jumpFollow = 0.25f;        // כמה מהקפיצה המצלמה עולה איתו
    public float rollPerSpeed = 0.35f;      // מעלות לכל מ'/שנ' לרוחב
    public float baseFov = 65f, speedFov = 9f;

    [System.NonSerialized] public float speed01;    // 0 עומד, 1 המהירות הגבוהה ביותר
    [System.NonSerialized] public float pullBack;   // מטרים אחורה, כדי לראות את הרודפים
    [System.NonSerialized] public float sideSpeed;  // מהירות לרוחב של השחקן

    Camera cam;
    Transform target;
    float groundY, x, xVelocity, back, backVelocity, fov, roll, shake;
    Vector3 shotPos, shotLook;
    float shot, shotFrom, shotSeconds, shotTime;    // shot: 1 = הצילום הקבוע, 0 = מאחורי השחקן

    public void Init(Camera camera, Transform player)
    {
        cam = camera;
        target = player;
        Snap();
    }

    // מיד מאחורי השחקן, בלי החלקה (התחלה, אחרי מוות)
    public void Snap()
    {
        shot = shotSeconds = 0f;
        groundY = target.position.y;
        x = target.position.x * xFollow;
        xVelocity = backVelocity = roll = shake = 0f;
        back = pullBack;
        fov = baseFov;
        LateUpdate();
    }

    public void Cut(Vector3 pos, Vector3 look)
    {
        shotPos = pos;
        shotLook = look;
        shot = 1f;
        shotSeconds = 0f;
        LateUpdate();
    }

    public void Follow(float seconds)
    {
        shotFrom = shot;
        shotTime = 0f;
        shotSeconds = Mathf.Max(0.01f, seconds);
    }

    public void Shake(float meters) => shake = Mathf.Max(shake, meters);

    void LateUpdate()
    {
        if (cam == null || target == null) return;
        float dt = Time.deltaTime;
        if (shotSeconds > 0f && shot > 0f)
        {
            shotTime += dt;
            shot = shotFrom * (1f - Mathf.SmoothStep(0f, 1f, shotTime / shotSeconds));
            if (shotTime >= shotSeconds) shot = shotSeconds = 0f;
        }

        Vector3 p = target.position;
        if (dt > 0f)
        {
            x = Mathf.SmoothDamp(x, p.x * xFollow, ref xVelocity, xSmooth);
            back = Mathf.SmoothDamp(back, pullBack, ref backVelocity, 0.35f);
            fov = Mathf.Lerp(fov, baseFov + speedFov * speed01, 1f - Mathf.Exp(-3f * dt));
            roll = Mathf.Lerp(roll, -sideSpeed * rollPerSpeed, 1f - Mathf.Exp(-10f * dt));
            shake = Mathf.MoveTowards(shake, 0f, dt * 0.6f);
        }

        float up = groundY + (p.y - groundY) * jumpFollow;
        Vector3 pos = new Vector3(x + offset.x, up + offset.y + back * 0.18f, p.z + offset.z - back);
        Vector3 look = new Vector3(x + lookAt.x, up + lookAt.y, p.z + lookAt.z);
        Quaternion rot = Quaternion.LookRotation(look - pos) * Quaternion.Euler(0f, 0f, roll);
        float view = fov;
        if (shot > 0f)
        {
            // סיבוב סביב השחקן: עובר לידו בצד, והמבט נשאר עליו באמצע הדרך
            float arc = Mathf.Sin(shot * Mathf.PI), side = Mathf.Sign(shotPos.x - p.x);
            pos = Vector3.Lerp(pos, shotPos, shot) + Vector3.right * side * 2.4f * arc;
            look = Vector3.Lerp(Vector3.Lerp(look, shotLook, shot), p + Vector3.up * 0.9f, arc);
            rot = Quaternion.LookRotation(look - pos) * Quaternion.Euler(0f, 0f, roll * (1f - shot));
            view = Mathf.Lerp(fov, baseFov - 10f, shot);
        }
        if (shake > 0f && Time.timeScale > 0f) pos += Random.insideUnitSphere * shake; // בלי רעידה ב-Pause
        cam.transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = view;
    }
}
