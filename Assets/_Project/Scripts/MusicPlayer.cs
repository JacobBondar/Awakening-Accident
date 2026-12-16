using System.Collections;
using UnityEngine;

// מוזיקה ואווירה לכל לילה (שלב 9). NightManager.LoadNight קורא ל-PlayNight, ויש crossfade של 2 שנ'
// אל night.music ואל night.ambience. קליפ ריק = שקט, בלי שגיאה.
// כל ערוץ (מוזיקה, אווירה) הוא זוג AudioSource: אחד יוצא ואחד נכנס, כדי שהמעבר יהיה רך.
// בנוסף: צפצוף מוניטור שקט מאוד (880Hz כל שנייה, נוצר בקוד) מתחת לכל הלילות, כרמז לבית החולים.
// הוא נעצר ברצף התאונה, ובסוף מחליף אותו הצפצוף של EndingSequence.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    [SerializeField] float crossfadeSeconds = 2f;
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.5f;

    [Header("Monitor beep (background hint of the hospital)")]
    public bool monitorBeep = true;                         // תיבת הסימון: מכבה את הצפצוף ברקע
    [SerializeField, Range(0f, 1f)] float monitorVolume = 0.035f;
    [SerializeField] float monitorFrequency = 880f;
    [SerializeField] float monitorInterval = 1f;

    readonly AudioSource[] musicSources = new AudioSource[2];
    readonly AudioSource[] ambienceSources = new AudioSource[2];
    int musicActive, ambienceActive;
    Coroutine musicFade, ambienceFade;
    AudioSource monitor;
    bool monitorStopped;

    void Awake()
    {
        Instance = this;
        for (int i = 0; i < 2; i++)
        {
            musicSources[i] = Source($"Music {(char)('A' + i)}", true);
            ambienceSources[i] = Source($"Ambience {(char)('A' + i)}", true);
        }
        monitor = Source("Monitor Beep", true);
        monitor.clip = MakeBeepLoop(monitorFrequency, monitorInterval, 0.1f);
        monitor.volume = monitorVolume;
        monitor.Play();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        if (monitor == null) return;
        monitor.mute = !monitorBeep || monitorStopped;
        monitor.volume = monitorVolume;
    }

    AudioSource Source(string name, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f; // דו-ממדי
        s.volume = 0f;
        return s;
    }

    // ---------- לילות ----------

    public void PlayNight(NightProfile night)
    {
        monitorStopped = false; // לילה חדש: הצפצוף ברקע חוזר
        CrossTo(musicSources, ref musicActive, ref musicFade, night != null ? night.music : null, musicVolume);
        CrossTo(ambienceSources, ref ambienceActive, ref ambienceFade, night != null ? night.ambience : null, ambienceVolume);
        LogState(night != null ? night.name : "(none)");
    }

    void CrossTo(AudioSource[] pair, ref int active, ref Coroutine fade, AudioClip clip, float volume)
    {
        var current = pair[active];
        if (clip != null && current.clip == clip && current.isPlaying) return; // אותו קליפ: ממשיכים לנגן

        if (fade != null) StopCoroutine(fade);
        int next = 1 - active;
        var incoming = pair[next];
        incoming.Stop();
        incoming.clip = clip;
        incoming.volume = 0f;
        if (clip != null) incoming.Play();
        fade = StartCoroutine(Crossfade(current, incoming, clip != null ? volume : 0f, crossfadeSeconds));
        active = next;
    }

    static IEnumerator Crossfade(AudioSource outgoing, AudioSource incoming, float target, float seconds)
    {
        float startOut = outgoing.volume;
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            outgoing.volume = Mathf.Lerp(startOut, 0f, k);
            incoming.volume = Mathf.Lerp(0f, target, k);
            yield return null;
        }
        outgoing.volume = 0f;
        outgoing.Stop();
        outgoing.clip = null;
        incoming.volume = target;
        if (target <= 0f) { incoming.Stop(); incoming.clip = null; }
    }

    // ---------- התאונה והסוף ----------

    // הצפצוף ברקע נעצר (ברצף התאונה). חוזר בלילה הבא / אחרי טעינה מחדש
    public void StopMonitor()
    {
        monitorStopped = true;
        if (monitor != null) monitor.mute = true;
    }

    // הכול נעלם: מוזיקה, אווירה וצפצוף ברקע (רגע הפגיעה, ותחילת הסוף)
    public void FadeOutAll(float seconds)
    {
        StopMonitor();
        if (musicFade != null) StopCoroutine(musicFade);
        if (ambienceFade != null) StopCoroutine(ambienceFade);
        musicFade = StartCoroutine(FadeOut(musicSources, seconds));
        ambienceFade = StartCoroutine(FadeOut(ambienceSources, seconds));
    }

    static IEnumerator FadeOut(AudioSource[] pair, float seconds)
    {
        float a = pair[0].volume, b = pair[1].volume;
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float k = 1f - t / seconds;
            pair[0].volume = a * k;
            pair[1].volume = b * k;
            yield return null;
        }
        foreach (var s in pair) { s.volume = 0f; s.Stop(); s.clip = null; }
    }

    // לבדיקה (אי אפשר לשמוע בבדיקה אוטומטית): מצב כל ה-AudioSources
    public void LogState(string context)
    {
        var sb = new System.Text.StringBuilder($"MusicPlayer [{context}]:");
        foreach (var s in GetComponentsInChildren<AudioSource>())
            sb.Append($" {s.name}(clip {(s.clip ? s.clip.name : "none")}, playing {s.isPlaying}, vol {s.volume:0.###}, mute {s.mute})");
        Debug.Log(sb.ToString());
    }

    // קליפ בלולאה באורך interval: צפצוף קצר בהתחלה ואחריו שקט. בלולאה = צפצוף כל interval שנ'
    public static AudioClip MakeBeepLoop(float freq, float interval, float beepSeconds)
    {
        int rate = 44100;
        var data = new float[Mathf.Max(1, (int)(rate * interval))];
        int beepLen = Mathf.Min(data.Length, (int)(rate * beepSeconds));
        for (int i = 0; i < beepLen; i++)
        {
            float t = (float)i / rate;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((beepSeconds - t) / 0.02f); // בלי קליקים
            data[i] = 0.5f * env * Mathf.Sin(2 * Mathf.PI * freq * t);
        }
        var clip = AudioClip.Create($"Beep{freq:0}Hz", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
