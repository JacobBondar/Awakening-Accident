using UnityEngine;

// תא הנהג בסרט הפתיחה (מכונית חונה, כביש, פגיעה): הגה, מנוע, מגבים, טיפות על השמשות. הכול לפי הזמן שמקבלים.
public class OpeningCabin : OpeningMotion
{
    public Transform body;              // מה שרועד. גם העוגן של הראש
    public Transform wheel;             // מסתובב סביב Z. הידיים הן ילדים שלו
    public Transform[] wipers;
    public Renderer[] glass;
    public GameObject[] engineLights;   // לוח השעונים
    public Transform[] needles;
    public float engineAt = -1f;        // מתי מתניעים. שלילי = כבר עובד
    public float wipersAt = -1f;

    // חייב להתאים לחומר RainGlass (_Arm)
    public const float WiperFrom = 5f, WiperSweep = 100f, WiperPeriod = 1.7f;

    public float Steer { get; set; }    // מעלות של ההגה, חיובי = ימינה. OpeningDrive קובע

    static readonly int ClockId = Shader.PropertyToID("_Clock"), WipeId = Shader.PropertyToID("_WipeClock");
    MaterialPropertyBlock block;
    Quaternion wheelRest;
    Quaternion[] needleRest;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        wheelRest = wheel.localRotation;
        needleRest = new Quaternion[needles.Length];
        for (int i = 0; i < needles.Length; i++) needleRest[i] = needles[i].localRotation;
    }

    public override void Evaluate(float t)
    {
        float run = t - engineAt;       // שניות מאז ההתנעה
        bool on = run >= 0f;
        foreach (var g in engineLights) if (g.activeSelf != on) g.SetActive(on);

        // התנעה: רעידה חזקה שנרגעת לטרטור
        float kick = on ? Mathf.Exp(-3.5f * run) : 0f, idle = on ? 1f : 0f;
        body.localPosition = new Vector3(Mathf.Sin(t * 61f) * 0.0025f * kick, Mathf.Sin(t * 47f) * (0.006f * kick + 0.0004f * idle), 0f);
        body.localRotation = Quaternion.Euler(Mathf.Sin(t * 39f) * 0.5f * kick, 0f, Mathf.Sin(t * 53f) * 0.8f * kick);

        wheel.localRotation = wheelRest * Quaternion.Euler(0f, 0f, -Steer);
        for (int i = 0; i < needles.Length; i++)
        {
            float swing = on ? 0.18f + 0.6f * Mathf.Exp(-4f * run) * Mathf.Sin(Mathf.Min(run * 6f, Mathf.PI)) : 0f; // קופצות ומתייצבות
            needles[i].localRotation = needleRest[i] * Quaternion.Euler(0f, 0f, -240f * swing);
        }

        float wipe = t - wipersAt, sweep = wipe > 0f ? (1f - Mathf.Cos(wipe / WiperPeriod * Mathf.PI * 2f)) * 0.5f : 0f;
        foreach (var w in wipers) w.localRotation = Quaternion.Euler(0f, 0f, WiperFrom + WiperSweep * sweep);
        block.SetFloat(ClockId, t + 20f);
        block.SetFloat(WipeId, wipe);
        foreach (var g in glass) g.SetPropertyBlock(block);
    }
}
