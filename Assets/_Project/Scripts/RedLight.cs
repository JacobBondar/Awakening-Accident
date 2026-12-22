using System.Collections;
using UnityEngine;

// הסוף של ליל 7, על קטע הצומת. אי אפשר למנוע אותו: העיניים נעצמות, נפתחות מול רמזור אדום, הצל עומד במעבר החצייה
// והחושך יורד ממנו: זה הוא. ואז מכונית מהצד. המיקום שלה מחושב מהזמן שנשאר, ולכן היא תמיד מגיעה.
public class RedLight : MonoBehaviour
{
    [Header("Places")]
    [SerializeField] Transform halt;                // האף של המכונית נעצר כאן, כבר באמצע הצומת
    [SerializeField] Transform himself;             // במעבר החצייה, פונה אל המכונית
    [SerializeField] Light faceLight;               // כבוי עד שהחושך יורד
    [SerializeField] DriveCar otherCar;             // כבויה עד הסוף
    [SerializeField] float length = 50f;

    [Header("Seconds")]
    [SerializeField] float closing = 0.7f;          // העפעפיים יורדים
    [SerializeField] float asleep = 1.3f;
    [SerializeField] float liftAt = 1.8f, liftSeconds = 1.4f;   // מרגע שהעיניים נפתחו
    [SerializeField] float hornAt = 3.95f, turnAt = 4.4f, hitAt = 5.15f;
    [SerializeField] float whiteSeconds = 0.15f, flatlineSeconds = 2f;

    [Header("The other car")]
    [SerializeField] float otherSpeed = 26f;
    [SerializeField] float otherNose = 3.1f;        // מאמצע המכונית שלנו עד אמצע שלו, ברגע המגע

    [Header("Audio (empty = silent, the horn has a generated default)")]
    [SerializeField] AudioSource source, hornSource;
    [SerializeField] AudioClip brakeScreech, horn, crashHit;

    public float StopZ => halt.localPosition.z;
    public bool Covers(float worldZ) => worldZ > transform.position.z + 1f && worldZ < transform.position.z + length - 1f;

    // הדברים של הנהיגה שהסוף צריך
    public struct Ride
    {
        public NightManager nm;
        public LaneMover mover;
        public FollowCam follow;
        public Camera cam;
        public DriveCar car;
        public float carLength;
        public System.Action<float> focus;          // מרחק הפוקוס של המצלמה
        public GameObject heroPrefab;
        public RuntimeAnimatorController locomotion;
    }

    void Awake()
    {
        otherCar.gameObject.SetActive(false);
        faceLight.enabled = false;
    }

    public IEnumerator Play(Ride r)
    {
        var nm = r.nm;
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.StopMonitor(); // הצפצוף ברקע נעצר: עכשיו זה אמיתי

        // הצל, ומתחתיו אותו אדם בדיוק באותה פוזה, מוסתר
        var shadow = nm.CreateShadowCopy(transform);
        shadow.transform.SetPositionAndRotation(himself.position, himself.rotation);
        shadow.transform.localScale *= 1.004f;      // מכסה את האדם שמתחת בלי ריצוד
        var skin = shadow.GetComponent<ShadowSkin>();
        var man = CharacterFactory.Spawn(r.heroPrefab, transform, 1.8f, r.locomotion, out _);
        man.transform.SetPositionAndRotation(himself.position, himself.rotation);
        var body = man.GetComponentsInChildren<Renderer>();
        foreach (var b in body) b.enabled = false;

        // נרדם. המכונית ממשיכה לבד באמצע הכביש, לא משנה מה השחקן לוחץ
        float stop = halt.position.z - r.mover.Origin.z - r.carLength * 0.5f, speed = r.mover.Speed;
        float left = stop - r.mover.Z, brakeFrom = stop - Mathf.Max(18f, left - speed * (closing + asleep));
        r.mover.AutoDrive(0f, stop + 200f, speed);
        for (float t = 0f; r.mover.Z < brakeFrom; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / closing);
            nm.Intro.SetEyes(k < 0.45f ? Mathf.SmoothStep(0f, 0.75f, k / 0.45f) : k < 0.6f ? 0.75f - (k - 0.45f) * 2.6f : Mathf.SmoothStep(0.36f, 1f, (k - 0.6f) / 0.4f));
            yield return null;
        }
        nm.Intro.SetEyes(1f);

        // אור אדום. בולם בכל הכוח: AutoDrive מאט לפי brake * 0.6
        r.mover.brake = speed * speed / (1.2f * (stop - r.mover.Z)) * 1.02f;
        r.mover.AutoDrive(0f, stop, speed);
        r.car.Brake(true);
        Play(brakeScreech);
        r.follow.enabled = false;
        Transform cam = r.cam.transform;
        Vector3 offset = cam.position - r.car.transform.position;
        Quaternion startRot = cam.rotation;
        float startFov = r.cam.fieldOfView, shake = 0f;
        Vector3 face = himself.position + Vector3.up * 1.52f;
        bool honked = false;
        otherCar.gameObject.SetActive(false);

        for (float t = 0f; t < hitAt; t += Time.deltaTime)
        {
            nm.Intro.SetEyes(1f - Mathf.SmoothStep(0f, 1f, t / 0.3f));
            Vector3 car = r.car.transform.position;

            // החושך יורד ממנו
            float lift = Mathf.SmoothStep(0f, 1f, (t - liftAt) / liftSeconds);
            if (lift > 0f && !faceLight.enabled) { faceLight.enabled = true; foreach (var b in body) b.enabled = true; }
            skin.Alpha = 1f - lift;
            faceLight.intensity = lift * 5f;
            r.car.Headlights(Mathf.Lerp(1f, 0.12f, Mathf.InverseLerp(0.8f, 2.2f, t))); // מקרוב הפנסים שורפים את התמונה

            // המצלמה: מאחור, מעל הגג, ועד הפנים שלו
            float k = Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 2.3f);
            Vector3 pos = car + Vector3.Lerp(offset, new Vector3(0.1f, 1.58f, 1.1f), k);
            Quaternion toFace = Quaternion.LookRotation(Vector3.Lerp(himself.position + Vector3.up, face, k) - pos);
            Quaternion rot = Quaternion.Slerp(startRot, toFace, Mathf.SmoothStep(0f, 1f, t / 0.9f));
            float fov = Mathf.Lerp(startFov, 14.5f, k);
            r.focus(Vector3.Distance(pos, face));

            // המכונית מהצד: כמה זמן נשאר עד הפגיעה קובע איפה היא
            if (t >= hornAt - 0.4f)
            {
                otherCar.gameObject.SetActive(true);
                otherCar.transform.position = new Vector3(car.x - otherNose - otherSpeed * (hitAt - t), car.y, car.z + 0.2f);
                float near = Mathf.InverseLerp(hornAt - 0.4f, hitAt, t);
                shake = 0.05f * near * near;
            }
            if (t >= hornAt && !honked)
            {
                honked = true;
                hornSource.clip = horn != null ? horn : AccidentSequence.MakeHorn(hitAt - hornAt + 0.1f);
                hornSource.Play();
            }
            float turn = Mathf.SmoothStep(0f, 1f, (t - turnAt) / 0.28f);
            if (turn > 0f)
            {
                rot = Quaternion.Slerp(rot, Quaternion.LookRotation(otherCar.transform.position + new Vector3(2f, 0.7f, 0f) - pos), turn);
                fov = Mathf.Lerp(fov, 58f, turn);
                r.focus(Mathf.Lerp(Vector3.Distance(pos, face), 12f, turn));
            }
            if (Time.timeScale > 0f) pos += Random.insideUnitSphere * shake;
            cam.SetPositionAndRotation(pos, rot);
            r.cam.fieldOfView = fov;
            yield return null;
        }

        // פגיעה: לבן, שחור, קו שטוח. NightManager ממשיך משם ל-EndingSequence כי המסך כבר מכוסה
        hornSource.Stop();
        nm.Transition.Cover(Color.white);
        nm.Intro.SetEyes(0f);
        Play(crashHit);
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.FadeOutAll(0.1f);
        yield return new WaitForSeconds(whiteSeconds);
        otherCar.gameObject.SetActive(false);
        r.car.Headlights(0f);
        yield return nm.Transition.Flatline(flatlineSeconds);
    }

    void Play(AudioClip clip) { if (clip != null) source.PlayOneShot(clip); }
}
