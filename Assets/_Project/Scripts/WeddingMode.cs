using System.Collections;
using UnityEngine;

// לילה 4, 2002: החתונה. אוספים טבעת, עוגה וחליפה (ולובשים אותה), ואז אל הכלה מתחת לחופה.
// הצל מציץ כרגיל, ופעם אחת עומד מאחורי הבר ומרים כוס.
public class WeddingMode : CollectMode
{
    [SerializeField] WeddingParams hall = new WeddingParams();
    [SerializeField] WeddingKit kit;
    [SerializeField] GameObject suitPrefab;                 // Hero_Suit

    [Header("Shadow at the bar")]
    [SerializeField] RuntimeAnimatorController drink;       // הקליפ Drinking
    [SerializeField] GameObject glassPrefab;                // הראשית באמצע הכוס
    [SerializeField] HumanBodyBones glassHand = HumanBodyBones.LeftHand; // בקליפ Drinking הכוס בשמאל
    [SerializeField] float barDistance = 11f, toastSeconds = 5f, toastMax = 14f; // toastSeconds: כמה זמן רואים אותו

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioSource source, murmurSource;
    [SerializeField] AudioClip crowdMurmur, glassClink, trayCrash;

    WeddingData data;
    Transform barSpot, glass, hand, head;
    Camera cam;
    bool toasted, changed;
    Quaternion sunBefore;
    float reflectionBefore;

    public WeddingParams Hall => hall;
    public WeddingData HallData => data;
    public bool Toasted => toasted;
    public bool Toasting => glass != null;

    public override LevelInfo BuildLevel(Transform parent)
    {
        for (int k = 0; k < 10; k++)
        {
            int seed = Nm.Seed + k;
            data = WeddingGenerator.Generate(seed, hall, out int attempts);
            if (data == null) { Debug.LogError($"{Night.name}: no valid hall for seed {seed}, trying the next one"); continue; }
            Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, tour {data.tour:0} m, {data.tables.Count} tables");
            return WeddingHall.Build(data, hall, kit, seed, parent, out barSpot);
        }
        return null;
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        sunBefore = Nm.Sun.transform.rotation;
        reflectionBefore = RenderSettings.reflectionIntensity;
        changed = true;
        Nm.Sun.transform.rotation = Quaternion.Euler(72f, 20f, 0f);  // צללים קצרים, כמו מהנברשות
        RenderSettings.reflectionIntensity = 0.2f;                   // אחרת השמיים הכחולים משתקפים ברצפה
        Nm.PlayerCamera.maxPitch = 35f;     // מקום סגור. ApplyCamera קובע מחדש בכל לילה
        cam = Nm.PlayerCamera.GetComponent<Camera>();
        if (murmurSource == null || crowdMurmur == null) return;
        murmurSource.clip = crowdMurmur;
        murmurSource.loop = true;
        murmurSource.Play();
    }

    void OnDisable()
    {
        if (!changed) return;
        changed = false;
        RenderSettings.reflectionIntensity = reflectionBefore;
        if (Nm != null && Nm.Sun != null) Nm.Sun.transform.rotation = sunBefore;
    }

    public override void OnStarted()
    {
        base.OnStarted();
        Say("Mind the waiters!", 4f);
    }

    static void Say(string text, float seconds = 3f)
    {
        if (HudUI.Instance != null) HudUI.Instance.Subtitle(text, seconds);
    }

    protected override void OnCollected(Collectible c)
    {
        if (c.id == WeddingData.Suit)
        {
            Nm.SetCharacter(suitPrefab, Night.characterHeight);
            Say("The suit fits.");
        }
        else Say(c.id == WeddingData.Ring ? "The ring. Don't lose it." : "The cake is ready.");
        if (CanComplete && HudUI.Instance != null) HudUI.Instance.Objective("She is waiting under the chuppah", 8f);
    }

    public override IEnumerator DeathPose(DeathCause cause)
    {
        if (cause == DeathCause.Hit && source != null && trayCrash != null) source.PlayOneShot(trayCrash);
        return base.DeathPose(cause);
    }

    // ---------- הצל בבר ----------

    void Update()
    {
        if (toasted || Level == null || Nm.Busy || !MoveOn || Nm.Shadow == null) return;
        // רק כשלא רואים אותו עכשיו, כדי שלא יקפוץ מול העיניים ממקום למקום
        Vector3 now = cam.WorldToViewportPoint(Nm.Shadow.transform.position + Vector3.up);
        if (Nm.Shadow.Now != ShadowFigure.State.Waiting && now.z > 0f && now.x > -0.1f && now.x < 1.1f) return;
        float d = Vector3.Distance(Nm.Player.position, barSpot.position);
        if (d < barDistance && d > 3.2f && BarInView(0.2f)) StartCoroutine(Toast());
    }

    // הראש של מי שעומד מאחורי הבר נראה במסך, ולא רק בקצה
    bool BarInView(float edge)
    {
        Vector3 at = barSpot.position + Vector3.up * 1.55f, view = cam.WorldToViewportPoint(at);
        return view.z > 0f && view.x > edge && view.x < 1f - edge && !Physics.Linecast(cam.transform.position, at, LayerMask.GetMask("LevelWalls", "LevelProps"), QueryTriggerInteraction.Ignore);
    }

    const float RaiseFrom = 0.24f, RaiseTop = 0.43f; // חלק מהקליפ: היד מתחילה לעלות, והיד בגובה הראש

    IEnumerator Toast()
    {
        toasted = true;
        var shadow = Nm.Shadow;
        Vector3 to = Nm.Player.position - barSpot.position;
        to.y = 0f;
        shadow.HoldAt(barSpot.position, Quaternion.LookRotation(to));
        if (!shadow.TryGetComponent(out Animator anim)) anim = shadow.GetComponentInChildren<Animator>();
        var before = anim.runtimeAnimatorController;
        float speed = anim.speed;
        anim.runtimeAnimatorController = drink;
        anim.speed = 1f;
        anim.Play(0, 0, RaiseFrom);
        hand = anim.GetBoneTransform(glassHand);
        head = anim.GetBoneTransform(HumanBodyBones.Head);
        glass = Instantiate(glassPrefab, shadow.transform.parent).transform;
        if (source != null && glassClink != null) source.PlayOneShot(glassClink);

        float seen = 0f;
        for (float t = 0f; t < toastMax && seen < toastSeconds; t += Time.deltaTime)
        {
            float k = Mathf.Repeat(anim.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
            anim.speed = k > RaiseTop && k < RaiseTop + 0.07f ? 0.16f : 1f;     // נשאר רגע עם הכוס למעלה
            if (k > RaiseFrom + 0.42f || k < RaiseFrom - 0.02f) anim.Play(0, 0, RaiseFrom);
            if (BarInView(0.05f)) seen += Time.deltaTime;
            if (shadow == null) yield break;                        // הלילה נטען מחדש
            if (Vector3.Distance(Nm.Player.position, barSpot.position) < 2.7f && seen > 0.5f) break;
            yield return null;
        }
        Destroy(glass.gameObject);
        glass = null;
        shadow.Release();
        yield return new WaitForSeconds(shadow.hideSeconds + 0.05f); // נעלם לפני שהאנימציה מתחלפת
        if (anim == null) yield break;
        anim.runtimeAnimatorController = before;
        anim.speed = speed;
        if (seen < 1f) toasted = false;     // לא הסתכלו עליו: שיהיה עוד סיכוי
    }

    // הכוס בכף היד, ונוטה אל הפה כשהיד עולה
    void LateUpdate()
    {
        if (glass == null || hand == null || head == null) return;
        Vector3 toHead = head.position + Vector3.up * 0.05f - hand.position;
        float tilt = Mathf.InverseLerp(0.4f, 0.18f, toHead.magnitude) * 50f;
        Vector3 flat = new Vector3(toHead.x, 0f, toHead.z);
        Vector3 axis = flat.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right;
        glass.rotation = Quaternion.AngleAxis(tilt, axis);
        glass.position = hand.position + (hand.position - hand.parent.position).normalized * 0.09f + glass.up * 0.04f;
    }
}
