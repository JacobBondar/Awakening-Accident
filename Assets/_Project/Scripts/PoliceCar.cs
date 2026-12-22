using UnityEngine;

// ניידת עם אורות מהבהבים, אדום וכחול לסירוגין. Siren: לנסיעה בסוף הלילה
public class PoliceCar : MonoBehaviour
{
    [SerializeField] Renderer[] red, blue;
    [SerializeField] Light redLight, blueLight;     // ריק = רק הפנסים עצמם (הניידות שברקע)
    [SerializeField] AudioSource source;
    [SerializeField] AudioClip siren;               // ריק = שקט
    [SerializeField] float period = 0.9f;

    float t;

    public void Siren()
    {
        period = 0.45f;
        if (source == null || siren == null) return;
        source.clip = siren;
        source.loop = true;
        source.Play();
    }

    void Update()
    {
        t += Time.deltaTime / period;
        float k = Mathf.Repeat(t, 1f);
        bool pulse = Mathf.Repeat(k * 4f, 1f) < 0.6f;   // שני הבזקים לכל צד
        Set(red, redLight, k < 0.5f && pulse);
        Set(blue, blueLight, k >= 0.5f && pulse);
    }

    static void Set(Renderer[] lamps, Light l, bool on)
    {
        foreach (var r in lamps) r.enabled = on;
        if (l != null) l.enabled = on;
    }
}
