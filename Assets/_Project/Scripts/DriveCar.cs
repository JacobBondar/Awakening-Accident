using UnityEngine;

// מכונית בליל 7: שלנו, התנועה, ומי שפוגע בנו. פנסים, אורות בלם, והטיה של המרכב. החזית ל-+Z, הבסיס על y = 0
public class DriveCar : MonoBehaviour
{
    [SerializeField] Transform body;            // מה שנוטה
    [SerializeField] Light[] beams;             // פנסים אמיתיים (רק אצלנו ואצל מי שפוגע)
    [SerializeField] GameObject front;          // הזוהר וההשתקפות של הפנסים
    [SerializeField] Renderer[] tail;           // אורות אחוריים וההשתקפות שלהם על הכביש הרטוב
    [SerializeField] Material tailOn, tailBrake, streakOn, streakBrake;

    float[] beamPower;
    bool braking;

    void Awake()
    {
        beamPower = new float[beams.Length];
        for (int i = 0; i < beams.Length; i++) beamPower[i] = beams[i].intensity;
    }

    // 0 = כבויים, 1 = רגיל
    public void Headlights(float power)
    {
        for (int i = 0; i < beams.Length; i++) { beams[i].enabled = power > 0f; beams[i].intensity = beamPower[i] * power; }
        if (front != null) front.SetActive(power > 0f);
    }

    public void Brake(bool on)
    {
        if (on == braking) return;
        braking = on;
        foreach (var r in tail) r.sharedMaterial = r.sharedMaterial == tailOn || r.sharedMaterial == tailBrake ? (on ? tailBrake : tailOn) : (on ? streakBrake : streakOn);
    }

    // pitch חיובי = האף יורד (בלימה)
    public void Tilt(float pitch, float yaw, float roll) => body.localRotation = Quaternion.Euler(pitch, yaw, roll);
}
