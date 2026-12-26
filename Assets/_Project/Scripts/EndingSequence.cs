using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// הסוף (שלב 8). NightManager מפעיל את Play() אחרי הקו השטוח של ליל 7 (המסך כבר שחור).
// בונה את Level_Hospital, מכבה את השחקן, ומציב את המצלמה במבט מהמיטה אל התקרה.
// עיניים נפתחות לאט (IntroSequence, זמנים כפולים), Depth of Field מטשטוש מלא לחד ב-5 שנ',
// צפצוף מוניטור 880Hz כל 0.85 שנ', והאישה והבן ליד המיטה.
// אחר כך "AWAKENING ACCIDENT" על שחור, קרדיטים, וחזרה לתפריט הראשי (השמירה נמחקת).
public class EndingSequence : MonoBehaviour
{
    [Header("Room")]
    [SerializeField] GameObject hospitalPrefab;         // Level_Hospital, עם הילדים BedCamera ו-FocusPoint
    [SerializeField] VolumeProfile hospitalVolume;      // Hospital_Volume, עם Depth of Field (Bokeh)
    [SerializeField] Color sunColor = new Color(0.9f, 0.95f, 1f);
    [SerializeField] float sunIntensity = 0.35f;
    [SerializeField] float cameraFov = 60f;
    [SerializeField] float parentsAnimSpeed = 0.45f;    // תנועה איטית של האישה והבן

    [Header("Timing (seconds)")]
    [SerializeField] float darkSeconds = 2f;            // שחור עם צפצוף, לפני שהעיניים נפתחות
    [SerializeField] float eyeSlowdown = 2f;            // זמני הפתיחה של IntroSequence, כפול 2
    [SerializeField] float focusSeconds = 5f;           // טשטוש מלא -> חד
    [SerializeField] float holdSeconds = 4f;            // מסתכלים על האישה והבן
    [SerializeField] float fadeSeconds = 2f;            // לשחור
    [SerializeField] float titleSeconds = 4f;
    [SerializeField] float creditsSecondsPerLine = 0.7f;

    [Header("Monitor beep")]
    [SerializeField] AudioSource beepSource;
    [SerializeField] float beepFrequency = 880f;
    [SerializeField] float beepInterval = 0.85f;
    [SerializeField, Range(0f, 1f)] float beepVolume = 0.35f;

    [Header("Screen")]
    [SerializeField] Image black;                       // EndingCanvas/Black (מעל הכול)
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text creditsText;
    [SerializeField] TextAsset creditsFile;             // Assets/_Project/Text/Credits.txt. ריק = השדה credits
    [SerializeField, TextArea(6, 20)] string credits =
        "AWAKENING ACCIDENT\n\nA game by\nJacob Bondar\nShelly Chausovsky\nAlon Liberman\n\nMusic: (team)\n\n" +
        "Art: Kenney (CC0), Mixamo\nMade with Unity";

    public bool Playing { get; private set; }

    VolumeProfile runtimeProfile;
    float focusDistance = 2.3f;

    void Awake()
    {
        if (black) black.color = new Color(0f, 0f, 0f, 0f);
        SetAlpha(title, 0f);
        SetAlpha(creditsText, 0f);
    }

    void OnDestroy()
    {
        if (runtimeProfile != null) Destroy(runtimeProfile);
    }

    public IEnumerator Play()
    {
        if (Playing) yield break;
        Playing = true;
        var nm = NightManager.Instance;
        Debug.Log("EndingSequence: started (hospital)");

        // השחקן: בלי קלט, בלי דמות, ובלי המצלמה של גוף שלישי
        nm.SetPlayerInput(false);
        nm.Player.gameObject.SetActive(false);
        var cam = nm.PlayerCamera;
        cam.shake = 0f;
        cam.enabled = false;
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.FadeOutAll(0.5f);

        // החדר במקום השלב של ליל 7
        foreach (Transform child in nm.LevelRoot) Destroy(child.gameObject);
        var room = Instantiate(hospitalPrefab, nm.LevelRoot);
        room.name = hospitalPrefab.name;
        foreach (var a in room.GetComponentsInChildren<Animator>())
        {
            a.speed = parentsAnimSpeed;
            a.Play(0, 0, Random.value); // השניים לא באותו רגע של התנועה
        }

        // מצלמה קבועה מהמיטה אל התקרה
        var eye = room.transform.Find("BedCamera");
        if (eye != null) cam.transform.SetPositionAndRotation(eye.position, eye.rotation);
        else Debug.LogError("EndingSequence: Level_Hospital has no BedCamera");
        if (cam.TryGetComponent(out Camera c)) c.fieldOfView = cameraFov;
        // נקודת הפוקוס: הנקודה בתקרה שמול העיניים (FocusPoint בחדר)
        var focusPoint = room.transform.Find("FocusPoint");
        if (focusPoint != null) focusDistance = Vector3.Distance(cam.transform.position, focusPoint.position);

        // מראה: בלי ערפל, אור יום חלש מהחלון, Volume משלו (עותק, כדי לא לשנות את הנכס)
        RenderSettings.fog = false;
        nm.Sun.color = sunColor;
        nm.Sun.intensity = sunIntensity;
        DepthOfField dof = null;
        if (hospitalVolume != null)
        {
            runtimeProfile = Instantiate(hospitalVolume);
            nm.GlobalVolume.sharedProfile = runtimeProfile;
            runtimeProfile.TryGet(out dof);
        }
        Focus(dof, 0f);

        // עדיין שחור: עיניים סגורות מתחת לשחור של הקו השטוח, ואז מורידים אותו
        nm.Intro.CloseEyes();
        nm.Transition.Clear();

        // צפצוף המוניטור: קליפ בלולאה באורך 0.85 שנ' = צפצוף כל 0.85 שנ'
        if (beepSource != null)
        {
            beepSource.clip = MusicPlayer.MakeBeepLoop(beepFrequency, beepInterval, 0.15f);
            beepSource.loop = true;
            beepSource.volume = beepVolume;
            beepSource.Play();
        }
        LogAudio();

        yield return new WaitForSeconds(darkSeconds);
        yield return ShadersReady();

        // עיניים נפתחות לאט, והפוקוס חוזר במקביל
        Debug.Log($"EndingSequence: eyes opening ({IntroSequence.OpenSeconds(eyeSlowdown):0.0}s), focus {focusSeconds}s to {focusDistance:0.00}m");
        bool focused = false;
        StartCoroutine(FocusIn(dof, () => focused = true));
        yield return nm.Intro.OpenEyes(eyeSlowdown);
        yield return new WaitUntil(() => focused);
        Debug.Log("EndingSequence: sharp");

        yield return new WaitForSeconds(holdSeconds);

        // לשחור, והצפצוף נחלש איתו
        for (float t = 0; t < fadeSeconds; t += Time.deltaTime)
        {
            float k = t / fadeSeconds;
            black.color = new Color(0f, 0f, 0f, k);
            if (beepSource != null) beepSource.volume = beepVolume * (1f - k);
            yield return null;
        }
        black.color = Color.black;
        if (beepSource != null) beepSource.Stop();

        // כותרת
        Debug.Log("EndingSequence: title");
        yield return Fade(title, 0f, 1f, 1.5f);
        yield return new WaitForSeconds(titleSeconds);
        yield return Fade(title, 1f, 0f, 1.5f);
        yield return new WaitForSeconds(0.5f);

        // קרדיטים
        string text = creditsFile != null ? creditsFile.text : credits;
        creditsText.text = text;
        int lines = text.Split('\n').Length;
        Debug.Log($"EndingSequence: credits ({lines} lines, from {(creditsFile != null ? creditsFile.name : "serialized string")})");
        yield return Fade(creditsText, 0f, 1f, 1.5f);
        yield return new WaitForSeconds(Mathf.Max(5f, lines * creditsSecondsPerLine));
        yield return Fade(creditsText, 1f, 0f, 1.5f);
        yield return new WaitForSeconds(1f);

        ReturnToMainMenu();
    }

    // רק בעורך: בפעם הראשונה Unity מהדר ברקע את ה-Shaders של החדר (אין כאן ערפל, ולכן הם לא הודרו בלילות),
    // ועד שהוא מסיים כל החדר תכלת. נשארים בשחור עם הצפצוף עד שהם מוכנים. בבילד הכול כבר מהודר
    static IEnumerator ShadersReady()
    {
#if UNITY_EDITOR
        float start = Time.realtimeSinceStartup;
        for (int ready = 0; ready < 5 && Time.realtimeSinceStartup - start < 60f;)
        {
            ready = UnityEditor.ShaderUtil.anythingCompiling ? 0 : ready + 1;
            yield return null;
        }
        Debug.Log($"EndingSequence: shaders ready after {Time.realtimeSinceStartup - start:0.0}s");
#else
        yield break;
#endif
    }

    // 0 = טשטוש מלא, 1 = חד. Bokeh עם עדשה של 100 מ"מ. כמות הטשטוש של התקרה נקבעת מראש
    // (blur = 200 * (1-k)^1.5, ביחידות של אחוז מגובה החיישן), וממנה מחשבים את מרחק הפוקוס:
    // blur = (f^2 / N) / (P - f) * (1 - P/d)  =>  P = (c + blur*f) / (blur + c/d).
    // כך הטשטוש יורד בהדרגה לאורך כל 5 השניות, ולא נעלם בבת אחת (הקשר בין P לטשטוש הוא היפרבולי).
    // בסוף הצמצם נסגר (N עד 16), כדי שגם האישה והבן, שקרובים יותר מהתקרה, יהיו חדים
    void Focus(DepthOfField dof, float k)
    {
        if (dof == null) return;
        k = Mathf.Clamp01(k);
        dof.active = k < 1f;
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        const float f = 0.1f; // מטרים
        float n = Mathf.Lerp(1f, 16f, k * k * k * k);
        float c = f * f / n / 0.024f * 100f;
        float blur = 200f * Mathf.Pow(1f - k, 1.5f);
        float d = Mathf.Max(focusDistance, 0.5f);
        float p = (c + blur * f) / (blur + c / d);
        dof.focusDistance.Override(Mathf.Max(p, f + 0.02f));
        dof.focalLength.Override(f * 1000f);
        dof.aperture.Override(n);
    }

    IEnumerator FocusIn(DepthOfField dof, System.Action done)
    {
        for (float t = 0; t < focusSeconds; t += Time.deltaTime)
        {
            Focus(dof, t / focusSeconds);
            yield return null;
        }
        Focus(dof, 1f);
        done();
    }

    static IEnumerator Fade(TMP_Text text, float from, float to, float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            SetAlpha(text, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        SetAlpha(text, to);
    }

    static void SetAlpha(TMP_Text text, float a)
    {
        if (text == null) return;
        var col = text.color; col.a = a; text.color = col;
        text.gameObject.SetActive(a > 0f);
    }

    void LogAudio()
    {
        if (beepSource != null)
            Debug.Log($"EndingSequence beep: clip {(beepSource.clip ? beepSource.clip.name : "none")} " +
                      $"({(beepSource.clip ? beepSource.clip.length : 0f):0.00}s loop {beepSource.loop}), playing {beepSource.isPlaying}, vol {beepSource.volume:0.00}");
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.LogState("ending");
    }

    // אחרי הקרדיטים: המשחק נגמר, השמירה נמחקת (Continue יהיה אפור) וחוזרים לתפריט הראשי
    void ReturnToMainMenu()
    {
        SaveSystem.Clear();
        Debug.Log("[Save] Cleared (ending finished), returning to main menu");
        GameSession.LoadMainMenu();
    }
}
