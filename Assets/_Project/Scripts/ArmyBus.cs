using System.Collections.Generic;
using UnityEngine;

// האוטובוס ביעד: מנוע רועד, אגזוז, מהבהבים, ומתגייסים שעולים אחד אחד. ככל שהשחקן מתקרב התור מתקצר.
// ה-GoalTrigger יושב על אותו אובייקט. הדלת בנקודה x = 0, והשחקן מגיע מ-+Z המקומי.
public class ArmyBus : MonoBehaviour
{
    [SerializeField] Transform body;            // רועד
    [SerializeField] Transform doorFront, doorInside;
    [SerializeField] Recruit[] queue;           // לפי הסדר, הראשון הכי קרוב לדלת
    [SerializeField] Renderer[] blinkers;       // נדלקים ונכבים כל הזמן
    [SerializeField] Renderer[] headlights;     // מהבהבים עם הצופר
    [SerializeField] Transform[] puffs;         // עננות אגזוז
    [SerializeField] Vector3 puffFrom, puffDrift = new Vector3(0.7f, 1.1f, 0.35f);
    [SerializeField] AudioSource engine, horn;  // הקליפים מגיעים מ-EnlistMode. ריק = שקט

    Vector3 bodyHome;
    float time, honkUntil;

    void Awake()
    {
        if (body != null) bodyHome = body.localPosition;
        foreach (var r in headlights) r.enabled = false;
    }

    public void Init(AudioClip engineClip, AudioClip hornClip)
    {
        if (horn != null) horn.clip = hornClip;
        if (engine != null && engineClip != null)
        {
            engine.clip = engineClip;
            engine.loop = true;
            engine.Play();
        }
        foreach (var r in queue) r.StandAt(r.transform.position, r.transform.rotation);
    }

    public void ResetTo()
    {
        foreach (var r in queue) r.ResetTo();
        honkUntil = 0f;
    }

    // הדרך מהמדרכה אל תוך האוטובוס
    public List<Vector3> DoorPath() => new List<Vector3> { doorFront.position, doorInside.position };

    public void BoardNext()
    {
        foreach (var r in queue)
            if (!r.Moving && !r.Gone) { r.Go(DoorPath(), 1.5f); return; }
    }

    public void Honk()
    {
        honkUntil = time + 1.2f;
        if (horn != null && horn.clip != null) horn.Play();
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        time += Time.deltaTime;
        if (body != null)
            body.localPosition = bodyHome + new Vector3(0f, Mathf.Sin(time * 47f) * 0.006f + Mathf.Sin(time * 31f) * 0.004f, 0f);

        bool on = Mathf.Repeat(time, 0.8f) < 0.42f;
        foreach (var r in blinkers) r.enabled = on;
        bool flash = time < honkUntil && Mathf.Repeat(honkUntil - time, 0.4f) > 0.18f;
        foreach (var r in headlights) r.enabled = flash;

        for (int i = 0; i < puffs.Length; i++)
        {
            float k = Mathf.Repeat(time * 0.55f + (float)i / puffs.Length, 1f);
            puffs[i].localPosition = puffFrom + puffDrift * k;
            puffs[i].localScale = Vector3.one * (0.42f * Mathf.Sin(k * Mathf.PI));
        }
    }
}
