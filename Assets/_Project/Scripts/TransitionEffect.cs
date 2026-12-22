using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TransitionEffect : MonoBehaviour
{
    [SerializeField] Image flash;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip headPainClip; // כאב הראש בסוף לילה. ריק = צפצוף באורך ההבזק

    // המסך מכוסה (לבן או שחור), למשל אחרי הקו השטוח של ליל 7
    public bool Covered => flash.color.a >= 0.99f;

    // סוף לילה: הצליל מתחיל מיד, הלבן מתחיל אחרי delay (בזמן הזה רואים אותו תופס את הראש), ונשאר hold לפני השנה הבאה
    public IEnumerator FlashIn(float delay = 0.7f, float seconds = 0.35f, float hold = 0.3f)
    {
        audioSource.PlayOneShot(headPainClip != null ? headPainClip : MakeBeep(1000f, delay + seconds + hold));
        yield return new WaitForSeconds(delay);
        yield return Fade(Color.white, 0f, 1f, seconds);
        yield return new WaitForSeconds(hold);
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
