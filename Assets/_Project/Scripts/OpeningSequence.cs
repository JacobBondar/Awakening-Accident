using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// סרט הפתיחה (שלב 12): משרד, בר, מכונית, כביש, פגיעה, חושך. רק אחרי New Game (GameSession.TakeOpening).
// NightManager יוצר אותו, מחכה ל-Play, ומיד טוען את לילה 1. שעון אחד מזיז הכול, בזמן מוקטן: Pause עובד לבד.
// את הפנים שלו לא רואים אף פעם, וגם לא את הצל: זה הגילוי של ליל 7.
public class OpeningSequence : MonoBehaviour
{
    // כל הזמנים מתחילת הפתיחה. clip ריק = שקט
    [Serializable]
    public class Sound
    {
        public string name;
        public AudioClip clip;
        public float at, end;               // end: מתי לולאה נגמרת. 0 = עד סוף הקליפ
        public bool loop;
        [Range(0f, 1f)] public float volume = 1f;
        [NonSerialized] public AudioSource source;
        [NonSerialized] public bool played;
    }

    // מופיעה רק כל עוד אין קליפ לצליל הזה
    [Serializable]
    public class Caption
    {
        public string text, sound;
        public float at, seconds = 2f;
    }

    [SerializeField] NightProfile look;                 // ליל 7: אותו ערב, אותו מזג אוויר
    [SerializeField] OpeningScene[] scenes;
    [SerializeField] Sound[] sounds;
    [SerializeField] Caption[] captions;
    [SerializeField] TMP_Text captionText, promptText;
    [SerializeField] RawImage lids;                     // Awakening/EyeLids. העפעפיים הרכים של הסרט, במקום אלה של IntroSequence
    [SerializeField] float promptSeconds = 3f;          // כמה זמן הלחיצה השנייה עוד מדלגת

    const float MaxStep = 0.1f;                         // פריים כבד לא מקפיץ את הסרט
    const float KeysFrom = 0.6f;                        // ה-Enter של New Game לא נחשב
    const float SoundFade = 0.4f, SkipFade = 0.25f, EndFade = 0.7f, NearClip = 0.03f, Reflections = 0.08f;

    static readonly int ClosedId = Shader.PropertyToID("_Closed"), LampsId = Shader.PropertyToID("_Lamps"), GlareId = Shader.PropertyToID("_Glare");

    Material lidMaterial;
    NightManager nm;
    Camera cam;
    Volume lens;
    DepthOfField dof;
    ColorAdjustments color;
    int quietFrame;
    float armedUntil = -1f, soundLevel = 1f, baseExposure;
    bool looked;
    CameraClearFlags savedClear;
    Color savedBackground;
    float savedNear, savedReflections;

    public float Clock { get; private set; }
    public int SceneIndex { get; private set; } = -1;
    public bool Skipping { get; private set; }
    public bool SkipArmed => Clock < armedUntil && !Skipping;
    public float Lids { get; private set; }
    public float Length { get { float s = 0f; foreach (var x in scenes) s += x.seconds; return s; } }
    public float StartOf(int scene) { float s = 0f; for (int i = 0; i < scene; i++) s += scenes[i].seconds; return s; }
    public int SceneCount => scenes.Length;
    public string CaptionNow => captionText.alpha > 0f ? captionText.text : "";
    public float CaptionAlpha => captionText.alpha;

    void Awake()
    {
        captionText.alpha = promptText.alpha = 0f;
        lids.material = lidMaterial = new Material(lids.material);
        lidMaterial.SetFloat(ClosedId, 1f);
        foreach (var s in scenes) foreach (var p in s.parts) p.SetActive(false);
    }

    public IEnumerator Play(NightManager manager)
    {
        nm = manager;
        ApplyLook();
        SetEyes(1f);
        nm.Intro.SetEyes(0f);           // מכאן העפעפיים של הסרט מכסים
        // מחממים כל סצנה פריים אחד בעיניים עצומות: ככה המעברים לא נתקעים
        for (int i = scenes.Length - 1; i >= 0; i--)
        {
            Show(i);
            scenes[i].Evaluate(0f, 0f, cam);
            yield return null;
        }
        Tick();
        yield return null;

        float length = Length;
        while (Clock < length)
        {
            if (SkipPressed()) { yield return Skip(); break; }
            Tick();
            yield return null;
            Clock += Mathf.Min(Time.deltaTime, MaxStep);
        }

        Debug.Log($"Opening: {(Skipping ? "skipped" : "finished")} at {Clock:0.0}");
        nm.Intro.CloseEyes();           // שחור גם אחרי שהסרט נעלם
        SetEyes(1f);
        captionText.alpha = promptText.alpha = 0f;
        StopSounds();
        Restore();
    }

    // ---------- מהלך ----------

    void Tick()
    {
        int i = 0;
        float t = Clock;
        while (i + 1 < scenes.Length && t >= scenes[i].seconds) t -= scenes[i++].seconds;
        if (i != SceneIndex) Show(i);
        var s = scenes[i];
        s.Evaluate(t, Clock, cam);
        SetEyes(OpeningScene.At(s.lids, t));
        Glare(s, t);
        Blur(OpeningScene.At(s.blur, t));
        color.postExposure.Override(baseExposure + OpeningScene.At(s.exposure, t));
        PlaySounds();
        Captions();
    }

    void Show(int index)
    {
        SceneIndex = index;
        var on = scenes[index].parts;
        foreach (var s in scenes)
            foreach (var p in s.parts)
                if (p.activeSelf && Array.IndexOf(on, p) < 0) p.SetActive(false);
        foreach (var p in on) p.SetActive(true);
    }

    void SetEyes(float closed) => lidMaterial.SetFloat(ClosedId, Lids = closed);

    // הפנסים של מי שפוגע בנו: שני כתמים שגדלים ככל שהוא קרוב, ובסוף כל המסך
    void Glare(OpeningScene s, float t)
    {
        float amount = s.glareFrom != null && s.glareFrom.gameObject.activeInHierarchy ? OpeningScene.At(s.glare, t) : 0f;
        if (amount <= 0f) { lidMaterial.SetVector(GlareId, new Vector4(0f, 1f, 0f, 1f)); return; }
        Vector3 a = s.glareFrom.TransformPoint(new Vector3(-0.64f, 0.7f, 2.2f)), b = s.glareFrom.TransformPoint(new Vector3(0.64f, 0.7f, 2.2f));
        Vector3 p = cam.WorldToViewportPoint(a), q = cam.WorldToViewportPoint(b);
        float far = Mathf.Max(0.8f, Vector3.Distance(cam.transform.position, (a + b) * 0.5f));
        lidMaterial.SetVector(LampsId, new Vector4(p.x, p.y, q.x, q.y));
        lidMaterial.SetVector(GlareId, new Vector4(amount, 0.62f / far, OpeningScene.At(s.glareFill, t), cam.aspect));
    }

    // ---------- דילוג: לחיצה ראשונה מראה את ההודעה, השנייה מדלגת ----------

    bool SkipPressed()
    {
        // לא קוראים מקש בזמן Pause, וגם לא בפריים של Resume (אותו Enter שלחץ על הכפתור)
        if (PauseMenu.IsPaused || Time.timeScale <= 0f) { quietFrame = Time.frameCount + 1; return false; }
        var kb = Keyboard.current;
        if (kb == null || Clock < KeysFrom || Time.frameCount <= quietFrame) return false;
        if (!kb.spaceKey.wasPressedThisFrame && !kb.enterKey.wasPressedThisFrame && !kb.numpadEnterKey.wasPressedThisFrame && !kb.eKey.wasPressedThisFrame) return false;
        if (SkipArmed) return true;
        armedUntil = Clock + promptSeconds;
        return false;
    }

    IEnumerator Skip()
    {
        Skipping = true;
        armedUntil = -1f;
        captionText.alpha = promptText.alpha = 0f;
        float from = Lids;
        for (float t = 0f; t < SkipFade; t += Time.deltaTime)
        {
            float k = t / SkipFade;
            SetEyes(Mathf.Lerp(from, 1f, k));
            soundLevel = 1f - k;
            foreach (var s in sounds) if (s.source != null) s.source.volume = s.volume * soundLevel;
            yield return null;
        }
    }

    // ---------- צליל וכתוביות ----------

    void MakeSource(Sound s)
    {
        s.source = gameObject.AddComponent<AudioSource>();
        s.source.playOnAwake = false;
        s.source.clip = s.clip;
        s.source.loop = s.loop;
    }

    void PlaySounds()
    {
        foreach (var s in sounds)
        {
            if (s.clip == null || Clock < s.at) continue;
            if (s.source == null) MakeSource(s);
            bool over = s.end > s.at && Clock >= s.end;
            if (!s.played && !s.loop && Clock > s.at + 0.5f) s.played = true;   // הרגע עבר (קפיצה בבדיקות)
            if (!s.played && !over)
            {
                s.played = true;
                s.source.Play();
            }
            if (over) { if (s.source.isPlaying) s.source.Stop(); continue; }
            // לולאה נכנסת ויוצאת ברכות. צליל בודד מתחיל מיד, במלוא העוצמה
            float level = s.loop ? Mathf.Clamp01((Clock - s.at) / SoundFade) : 1f;
            if (s.loop && s.end > s.at) level = Mathf.Min(level, Mathf.Clamp01((s.end - Clock) / 0.1f));
            s.source.volume = s.volume * level * soundLevel * Mathf.Clamp01((Length - Clock) / EndFade);
        }
    }

    void StopSounds() { foreach (var s in sounds) if (s.source != null) s.source.Stop(); }

    bool HasClip(string sound)
    {
        foreach (var s in sounds) if (s.name == sound) return s.clip != null;
        return false;
    }

    void Captions()
    {
        captionText.alpha = 0f;
        foreach (var c in captions)
        {
            float t = Clock - c.at;
            if (t < 0f || t > c.seconds || HasClip(c.sound)) continue;
            captionText.text = c.text;
            captionText.alpha = Mathf.Clamp01(Mathf.Min(t / 0.6f, (c.seconds - t) / 0.7f));
        }
        promptText.alpha = SkipArmed ? Mathf.Clamp01((armedUntil - Clock) / 0.4f) : 0f;
    }

    // תפריט ה-Pause שקוף למחצה: בלי זה הטקסט מופיע מאחורי הכפתורים
    void Update()
    {
        bool show = !PauseMenu.IsPaused;
        if (captionText.enabled != show) captionText.enabled = promptText.enabled = show;
        if (Skipping) promptText.alpha = 0f;
    }

    // ---------- מראה ----------

    void ApplyLook()
    {
        nm.ApplyLook(look);
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.StopMonitor();   // חוזר עם לילה 1
        cam = nm.PlayerCamera.GetComponent<Camera>();
        savedClear = cam.clearFlags;
        savedBackground = cam.backgroundColor;
        savedNear = cam.nearClipPlane;
        savedReflections = RenderSettings.reflectionIntensity;
        looked = true;
        cam.clearFlags = CameraClearFlags.SolidColor;   // הערפל לא חל על השמיים
        cam.backgroundColor = look.fogColor;
        cam.nearClipPlane = NearClip;                   // הידיים וההגה קרובים
        RenderSettings.reflectionIntensity = Reflections;

        baseExposure = look.volumeProfile.TryGet(out ColorAdjustments c) ? c.postExposure.value : 0f;
        lens = gameObject.AddComponent<Volume>();
        lens.isGlobal = true;
        lens.priority = 20f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        dof = profile.Add<DepthOfField>();
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        color = profile.Add<ColorAdjustments>();
        lens.sharedProfile = profile;
    }

    // עדשה שמתארכת לאט: ב-0 הכול חד, ב-1 נשארות צורות וכתמי אור. הפוקוס בערך באורך היד, ומתקרב עם השתייה
    void Blur(float k)
    {
        dof.active = k > 0.001f;
        if (!dof.active) return;
        dof.focalLength.Override(45f * Mathf.Sqrt(k));
        dof.focusDistance.Override(1f - 0.35f * k);
        dof.aperture.Override(2f);
    }

    // מה ש-LoadNight לא מאפס בעצמו. מותר לקרוא פעמיים
    void Restore()
    {
        if (!looked) return;
        looked = false;
        RenderSettings.reflectionIntensity = savedReflections;
        if (lens != null) lens.enabled = false;
        if (cam == null) return;
        cam.clearFlags = savedClear;
        cam.backgroundColor = savedBackground;
        cam.nearClipPlane = savedNear;
    }

    void OnDestroy()
    {
        Restore();
        Destroy(lidMaterial);
        if (lens != null && lens.sharedProfile != null) Destroy(lens.sharedProfile);    // נוצר בזמן ריצה
    }

#if UNITY_EDITOR
    // לבדיקות ולצילומים בלבד, רק קדימה
    public void Seek(float clock) => Clock = Mathf.Max(Clock, clock);
#endif
}
