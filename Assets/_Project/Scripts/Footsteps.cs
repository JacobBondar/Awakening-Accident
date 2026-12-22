using UnityEngine;

// צעדים (שלב 9): על השחקן. מנגן קליפ אקראי מ-clips לפי המהירות של ThirdPersonController,
// כל 1.8 / max(speed, 0.1) שנ' (stepFactor). בלי קליפים = שקט, בלי שגיאה.
// לא מנגן כשהבקר כבוי (פתיחה, מעבר, סוף), באוויר, או בלילה על אופניים.
[RequireComponent(typeof(ThirdPersonController))]
public class Footsteps : MonoBehaviour
{
    [SerializeField] AudioClip[] clips;              // ריק = שקט. גוררים לכאן קבצים מ-Assets/_Project/Audio/SFX
    [SerializeField] AudioSource source;
    [SerializeField] float stepFactor = 1.8f;        // המרווח בשניות = stepFactor / max(speed, 0.1)
    [SerializeField] float minSpeed = 0.2f;          // מתחת לזה: עומד
    [SerializeField, Range(0f, 1f)] float volume = 0.6f;

    ThirdPersonController tpc;
    CharacterController cc;
    float timer;

    void Awake()
    {
        tpc = GetComponent<ThirdPersonController>();
        TryGetComponent(out cc);
    }

    void Update()
    {
        float speed = tpc.CurrentSpeed;
        var nm = NightManager.Instance;
        bool riding = nm != null && nm.Riding;
        bool grounded = cc == null || cc.isGrounded;
        if (!tpc.InputEnabled || riding || !grounded || speed < minSpeed)
        {
            timer = 0f; // הצעד הראשון מיד כשמתחילים ללכת
            return;
        }
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = stepFactor / Mathf.Max(speed, 0.1f);
        Step();
    }

    void Step()
    {
        if (clips == null || clips.Length == 0 || source == null) return;
        var clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;
        source.pitch = Random.Range(0.92f, 1.08f);
        source.PlayOneShot(clip, volume);
    }
}
