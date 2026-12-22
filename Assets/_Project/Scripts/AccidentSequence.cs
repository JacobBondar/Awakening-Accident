using System.Collections;
using UnityEngine;

// ליל 7, התאונה. יושב על השורש של Level_Accident, עם Trigger (BoxCollider) במטר ה-100 של הכביש.
// כשהשחקן נכנס: הקלט נעצר, הצל מופיע בכביש 5 מ' לפניו, שני פנסים מתקרבים מקצה הכביש ב-25 מ'/שנ'
// עם צופר ורעידת מצלמה. במגע: הבזק לבן, מסך שחור וקו שטוח 2 שנ', ואז NightManager.CompleteNight().
// הרצף קורה פעם אחת בלבד. צפצוף המוניטור ברקע (MusicPlayer) נעצר בתחילת הרצף, והמוזיקה ברגע הפגיעה.
public class AccidentSequence : MonoBehaviour
{
    [SerializeField] Transform car;             // הפנסים: Spot Lights + קוואדים זוהרים. כבוי עד הרצף
    [SerializeField] Transform carStart;        // קצה הכביש
    [SerializeField] Transform rain;            // מערכת הגשם: נעה עם השחקן
    [SerializeField] AudioSource hornSource;    // על המכונית (3D)
    [SerializeField] float carSpeed = 25f;      // מ'/שנ'
    [SerializeField] float shadowAhead = 5f;    // מ' לפני השחקן
    [SerializeField] float maxShake = 0.25f;    // מ', ברגע הפגיעה
    [SerializeField] float impactDistance = 1.2f;
    [SerializeField] float whiteSeconds = 0.15f;
    [SerializeField] float flatlineSeconds = 2f;

    bool fired;
    Camera mainCam;
    CameraClearFlags savedClear;
    Color savedBackground;

    void Awake()
    {
        if (car) car.gameObject.SetActive(false);
    }

    // שמיים כחולים-שחורים: הערפל לא חל על ה-Skybox, לכן הרקע הוא צבע הערפל. מוחזר כשהשלב נמחק
    void Start()
    {
        mainCam = UnityEngine.Camera.main;
        if (mainCam == null) return;
        savedClear = mainCam.clearFlags;
        savedBackground = mainCam.backgroundColor;
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        mainCam.backgroundColor = RenderSettings.fogColor;
    }

    void OnDestroy()
    {
        if (mainCam == null) return;
        mainCam.clearFlags = savedClear;
        mainCam.backgroundColor = savedBackground;
    }

    void LateUpdate()
    {
        var nm = NightManager.Instance;
        if (rain && nm != null)
        {
            Vector3 p = nm.Player.position;
            rain.position = new Vector3(p.x, rain.position.y, p.z);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (fired)
        {
            Debug.Log("AccidentSequence: already played, ignoring trigger");
            return;
        }
        fired = true;
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        var nm = NightManager.Instance;
        nm.SetPlayerInput(false);
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.StopMonitor(); // הצפצוף ברקע נעצר: עכשיו זה אמיתי
        Transform player = nm.Player;
        var cam = nm.PlayerCamera;

        // השחקן מסתכל לאורך הכביש, והמצלמה מאחוריו: רואים את הצל ואת הפנסים באותו פריים
        Vector3 forward = transform.forward;
        player.rotation = Quaternion.LookRotation(forward);
        cam.SnapBehind(player);

        // הצל באמצע הכביש, 5 מ' לפני השחקן, פונה אליו
        float along = Vector3.Dot(player.position - transform.position, forward) + shadowAhead;
        Vector3 shadowPos = transform.position + forward * along; // מרכז הכביש (השורש של השלב יושב על קו האמצע)
        var shadow = nm.CreateShadowCopy(transform);
        shadow.transform.SetPositionAndRotation(shadowPos, Quaternion.LookRotation(-forward));
        Debug.Log("AccidentSequence: started (shadow in the road, headlights approaching)");

        yield return new WaitForSeconds(0.8f); // רגע של שקט מול הצל

        // הפנסים יוצאים מקצה הכביש ומתקרבים
        car.SetPositionAndRotation(carStart.position, Quaternion.LookRotation(-forward));
        car.gameObject.SetActive(true);
        if (hornSource) { hornSource.clip = MakeHorn(2.2f); hornSource.Play(); }

        float startDist = Vector3.Dot(car.position - player.position, forward);
        while (true)
        {
            car.position -= forward * carSpeed * Time.deltaTime;
            float d = Vector3.Dot(car.position - player.position, forward);
            cam.shake = maxShake * Mathf.Clamp01(1f - d / Mathf.Max(1f, startDist));
            if (d <= impactDistance) break;
            yield return null;
        }

        // פגיעה
        cam.shake = 0f;
        if (hornSource) hornSource.Stop();
        nm.Transition.Cover(Color.white);
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.FadeOutAll(0.1f); // שקט מיד אחרי הפגיעה
        yield return new WaitForSeconds(whiteSeconds);
        car.gameObject.SetActive(false);
        Destroy(shadow);
        yield return nm.Transition.Flatline(flatlineSeconds);

        nm.CompleteNight();
    }

    // צופר של מכונית: שני טונים (בערך 400 ו-500Hz) עם עיוות קל. נוצר בקוד, בלי קובץ
    public static AudioClip MakeHorn(float seconds)
    {
        int rate = 44100;
        var data = new float[(int)(rate * seconds)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float s = Mathf.Sin(2 * Mathf.PI * 405f * t) + Mathf.Sin(2 * Mathf.PI * 507f * t)
                    + 0.3f * Mathf.Sin(2 * Mathf.PI * 810f * t);
            s = (float)System.Math.Tanh(s * 1.6f);                       // עיוות: נשמע כמו צופר ולא כמו צליל נקי
            float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((seconds - t) / 0.05f);
            data[i] = 0.35f * s * env;
        }
        var clip = AudioClip.Create("Horn", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
