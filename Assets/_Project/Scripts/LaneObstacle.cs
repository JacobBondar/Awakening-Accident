using UnityEngine;

// מכשול על נתיב. בלי Collider: הפגיעה מחושבת מהמידות, כך שאי אפשר להיתקע בו ולא לפספס אותו בקצב פריימים נמוך.
public class LaneObstacle : MonoBehaviour
{
    public Vector3 size = new Vector3(1.7f, 1.5f, 1f);  // מה שרואים. נקבע ב-builder
    const float Forgive = 0.8f;                         // קפיצה כמעט מספיק גבוהה עוברת

    Vector3 homePos;
    Quaternion homeRot;
    Vector3 velocity, spin;
    float flying = -1f;                                 // שניות מאז שנפגע. שלילי = עומד

    public bool Gone => flying >= 0f;

    // אחרי ש-LaneLevelBuilder הציב אותו
    public void SetHome()
    {
        homePos = transform.localPosition;
        homeRot = transform.localRotation;
    }

    // האם גוף (חצי רוחב, חצי אורך) שעבר מ-z0 ל-z1 בגובה y נגע בתיבה שמרכזה ב-(cx, cz)
    public static bool Overlaps(float x, float y, float z0, float z1, float halfWidth, float halfLength, float cx, float cz, Vector3 size) =>
        Mathf.Abs(x - cx) < size.x * 0.5f + halfWidth
        && z1 + halfLength > cz - size.z * 0.5f && z0 - halfLength < cz + size.z * 0.5f
        && y < size.y * Forgive;

    // עף מהדרך, לצד שממנו השחקן לא בא
    public void Knock(float speed, float side)
    {
        flying = 0f;
        velocity = new Vector3(side * 3.5f, 4f, speed * 0.9f);
        spin = new Vector3(220f, 60f * side, -160f * side);
    }

    public void Restore()
    {
        flying = -1f;
        transform.localPosition = homePos;
        transform.localRotation = homeRot;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (flying < 0f) return;
        flying += Time.deltaTime;
        velocity += Vector3.down * 14f * Time.deltaTime;
        transform.localPosition += velocity * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime, Space.World);
        if (flying > 1.4f) gameObject.SetActive(false);
    }
}
