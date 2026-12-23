using System;
using UnityEngine;

// הנסיעה בסרט הפתיחה, עד הפגיעה: המסלול שלנו, התנועה, הפנסים, הגשם, והמכונית מהצד. הכול פונקציה של הזמן.
// הכביש עומד והמכונית זזה (+Z), כמו בליל 7.
public class OpeningDrive : OpeningMotion
{
    [Serializable]
    public class Mover
    {
        public Transform car;
        public DriveCar lights;         // ריק = ממול
        public float x, z, speed;       // המקום בזמן 0. מהירות שלילית = ממול
    }

    public OpeningCabin cabin;
    public Transform rain;
    public Transform[] lamps;           // אורות אמיתיים שעוברים מפנס לפנס
    public Mover[] traffic;
    public Light[] beams;               // הפנסים שלנו
    public float beamPower = 260f;

    [Header("Our car")]
    public OpeningScene.Key[] path;     // x לפי הזמן
    public float startZ, speed = 16f;
    public float brakeAt, brake = 7f;
    public float jerkAt;                // ההגה נזרק ימינה

    [Header("The car that hits us, from -X")]
    public DriveCar other;
    public float hitAt, otherSpeed = 26f, otherNose = 3.1f, otherFrom = 1.5f;   // otherFrom: כמה שניות לפני הפגיעה היא מופיעה

    [Header("Must match the road (Stage11Night7Builder)")]
    public float lampGap = 12.5f, lampX = 4.3f, lampHeight = 7.4f, crossingZ = 250f, crossingLength = 50f;

    public float Z(float t)
    {
        float b = Mathf.Max(0f, Mathf.Min(t, hitAt) - brakeAt);
        return startZ + speed * Mathf.Min(t, hitAt) - 0.5f * brake * b * b;
    }

    public float X(float t) => OpeningScene.At(path, t);

    // הכיוון שאליו המכונית באמת נוסעת, במעלות
    float Heading(float t) => Mathf.Atan2(X(t + 0.08f) - X(t - 0.08f), Z(t + 0.08f) - Z(t - 0.08f) + 0.001f) * Mathf.Rad2Deg;

    public override void Evaluate(float t)
    {
        t = Mathf.Min(t, hitAt);
        float z = Z(t), x = X(t), yaw = Heading(t), turn = (Heading(t + 0.2f) - Heading(t - 0.05f)) * 4f;
        float jerk = Mathf.SmoothStep(0f, 1f, (t - jerkAt) / 0.35f), braking = Mathf.SmoothStep(0f, 1f, (t - brakeAt) / 0.25f);
        // האף מצביע פחות ממה שהמכונית זזה, והגוף נשען החוצה: ככה הראש לא מסתחרר
        cabin.transform.localPosition = new Vector3(x, 0f, z);
        cabin.transform.localRotation = Quaternion.Euler(braking * 1.6f, yaw * 0.7f + jerk * 9f, Mathf.Clamp(turn * 0.05f, -2.2f, 2.2f) + jerk * 3f);
        cabin.Steer = Mathf.Clamp(yaw * 1.4f + turn * 0.9f, -75f, 75f) + jerk * 95f;

        foreach (var m in traffic) m.car.localPosition = new Vector3(m.x, 0f, m.z + m.speed * t);

        // מכונית או מעקה קרובים: הפנסים נחלשים, אחרת הם שורפים את התמונה (כמו RedLight עם הפנים שלו)
        float dim = Mathf.Lerp(1f, 0.16f, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x) - 2.4f) / 1.8f));
        foreach (var m in traffic)
        {
            float ahead = m.z + m.speed * t - z;
            if (m.lights != null) m.lights.Brake(ahead > 0f && ahead < 17f);    // בולם מולנו
            if (ahead < 0f || ahead > 45f) continue;
            float near = Mathf.InverseLerp(45f, 12f, ahead) * (1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(m.x - x) - 3.5f) / 3f));
            dim = Mathf.Min(dim, Mathf.Lerp(1f, 0.07f, near));
        }
        foreach (var b in beams) b.intensity = beamPower * dim;

        rain.localPosition = new Vector3(x, 13f, z + 14f + speed * 0.6f);

        int first = Mathf.CeilToInt((z - 14f) / lampGap);
        for (int i = 0; i < lamps.Length; i++)
        {
            int k = first + i, slot = (k % lamps.Length + lamps.Length) % lamps.Length;
            float at = k * lampGap;
            lamps[slot].localPosition = new Vector3(k % 2 == 0 ? lampX : -lampX, lampHeight, at);
            bool on = at < crossingZ + 1f || at > crossingZ + crossingLength - 1f;  // לצומת יש אורות משלו
            if (lamps[slot].gameObject.activeSelf != on) lamps[slot].gameObject.SetActive(on);
        }

        bool coming = t > hitAt - otherFrom;
        if (other.gameObject.activeSelf != coming) other.gameObject.SetActive(coming);
        if (coming) other.transform.localPosition = new Vector3(x - otherNose - otherSpeed * (hitAt - t), 0f, z + 0.2f);
    }
}
