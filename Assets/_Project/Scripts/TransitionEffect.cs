using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TransitionEffect : MonoBehaviour
{
    [SerializeField] Image flash;
    [SerializeField] AudioSource audioSource;
    [SerializeField] float beepSeconds = 2.5f;
    [SerializeField] float flashSeconds = 0.3f;

    AudioClip beep;

    void Awake() => beep = MakeBeep(1000f, beepSeconds);

    // המסך מכוסה (לבן או שחור), למשל אחרי הקו השטוח של ליל 7
    public bool Covered => flash.color.a >= 0.99f;

    public IEnumerator FlashIn()
    {
        audioSource.PlayOneShot(beep);
        yield return new WaitForSeconds(beepSeconds - flashSeconds);
        for (float t = 0; t < flashSeconds; t += Time.deltaTime)
        {
            flash.color = new Color(1, 1, 1, t / flashSeconds);
            yield return null;
        }
        flash.color = Color.white;
        yield return new WaitForSeconds(0.5f);
    }

    // מעבר חלק של כיסוי המסך (מוות: לשחור ובחזרה)
    public IEnumerator Fade(Color color, float from, float to, float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            flash.color = new Color(color.r, color.g, color.b, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        flash.color = new Color(color.r, color.g, color.b, to);
    }

    // מכסה את המסך בצבע אחד מיד (הבזק לבן ברגע הפגיעה)
    public void Cover(Color color) => flash.color = color;

    // קו שטוח: מסך שחור וצפצוף רצוף של 1000Hz
    public IEnumerator Flatline(float seconds)
    {
        flash.color = Color.black;
        audioSource.PlayOneShot(MakeBeep(1000f, seconds));
        yield return new WaitForSeconds(seconds);
    }

    public void Clear() => flash.color = new Color(1, 1, 1, 0);

    static AudioClip MakeBeep(float freq, float seconds)
    {
        int rate = 44100;
        var data = new float[(int)(rate * seconds)];
        for (int i = 0; i < data.Length; i++)
            data[i] = 0.2f * Mathf.Sin(2 * Mathf.PI * freq * i / rate);
        var clip = AudioClip.Create("Beep", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
