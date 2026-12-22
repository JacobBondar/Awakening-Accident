using UnityEngine;

// שחקן בסצנת פתיחה. נוצר כשהסצנה נדלקת. הולך לבד לפי המהירות שבה מזיזים אותו (Cue), או יושב.
public class VignetteActor : MonoBehaviour
{
    [SerializeField] GameObject prefab;
    [SerializeField] RuntimeAnimatorController locomotion;  // PlayerLocomotion
    [SerializeField] float height = 1.8f;
    [SerializeField] bool seated;
    [SerializeField] float sway;                            // מעלות. שיכור: מתנדנד מצד לצד כשהוא הולך ועומד
    [SerializeField] float lean = 6f, curlL = 20f, curlR = 20f;
    [SerializeField] Transform seat, handL, handR, footL, footR, look;

    static readonly int SpeedId = Animator.StringToHash("Speed"), RidingId = Animator.StringToHash("Riding");

    Animator anim;
    Vector3 last;
    float speed;

    void Awake()
    {
        CharacterFactory.Spawn(prefab, transform, height, locomotion, out anim);
        var ik = anim.gameObject.AddComponent<PoseIK>();
        ik.height = height; ik.lean = lean; ik.curlL = curlL; ik.curlR = curlR;
        ik.seat = seat; ik.handL = handL; ik.handR = handR; ik.footL = footL; ik.footR = footR; ik.look = look;
    }

    // כאן ולא ב-Awake: הסצנה נדלקת מחדש כשמגיע תורה, ו-Animator שכבה שוכח את הפרמטרים שלו
    void OnEnable()
    {
        last = transform.position;
        speed = 0f;
        if (!seated) return;
        anim.SetBool(RidingId, true);
        anim.Play(RidingId, 0, 0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector3 d = transform.position - last;
        d.y = 0f;
        last = transform.position;
        speed = Mathf.Lerp(speed, Mathf.Min(d.magnitude / dt, 3f), 1f - Mathf.Exp(-10f * dt));
        anim.SetFloat(SpeedId, speed);
        if (sway <= 0f) return;
        float a = Time.time * 1.9f;
        anim.transform.localRotation = Quaternion.Euler(Mathf.Sin(a * 0.7f) * sway * 0.4f, Mathf.Sin(a * 0.5f) * sway * 1.5f, Mathf.Sin(a) * sway);
        anim.transform.localPosition = new Vector3(Mathf.Sin(a) * -0.02f * sway, 0f, 0f);
    }
}
