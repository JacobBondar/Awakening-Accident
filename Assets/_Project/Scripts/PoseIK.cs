using UnityEngine;

// פוזה לדמות בסצנת פתיחה: אגן על מושב, ידיים ורגליים על נקודות, ומבט. מי שמזיז את הנקודות מזיז את הגוף.
// על האובייקט של ה-Animator, עם PlayerLocomotion (לשכבה יש IK Pass). כל נקודה יכולה להיות ריקה.
// יד: Z של הנקודה = כיוון האצבעות, Y = גב היד, והמיקום = אמצע כף היד. רגל: הנקודה על הרצפה, Z = קדימה.
public class PoseIK : MonoBehaviour
{
    public Transform seat, handL, handR, footL, footR, look;
    public float height = 1.8f, lean = 6f, curlL = 20f, curlR = 20f;

    // ביחס לגובה הדמות, כמו ב-HeroIK
    const float HipsAboveSeat = 0.055f, AnkleHeight = 0.05f, Ankle = 0.06f, Palm = 0.045f;

    static readonly HumanBodyBones[] LeftFingers = Fingers(HumanBodyBones.LeftIndexProximal), RightFingers = Fingers(HumanBodyBones.RightIndexProximal);

    // ארבע אצבעות, שני פרקים ראשונים בכל אחת. הסדר ב-enum: אצבע, ובתוכה Proximal, Intermediate, Distal
    static HumanBodyBones[] Fingers(HumanBodyBones index)
    {
        var all = new HumanBodyBones[8];
        for (int i = 0; i < 4; i++) { all[i * 2] = index + i * 3; all[i * 2 + 1] = index + i * 3 + 1; }
        return all;
    }

    Animator anim;
    Vector3 bodyOffset;

    void Awake() => anim = GetComponent<Animator>();

    Vector3 Hips => seat.position + Vector3.up * HipsAboveSeat * height;

    void OnAnimatorIK(int layer)
    {
        if (seat != null)
        {
            anim.bodyRotation = transform.rotation * Quaternion.Euler(lean, 0f, 0f);
            anim.bodyPosition = Hips + bodyOffset;
        }
        Hand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, handL, -1f);
        Hand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, handR, 1f);
        Foot(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, footL, -1f);
        Foot(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, footR, 1f);
        if (look == null) return;
        anim.SetLookAtWeight(1f, 0.15f, 0.9f, 0f, 0.55f);
        anim.SetLookAtPosition(look.position);
    }

    void Hand(AvatarIKGoal goal, AvatarIKHint hint, Transform at, float side)
    {
        if (at == null) return;
        Goal(goal, at.position - at.forward * Palm * height, at.rotation);
        // המרפק למטה וקצת החוצה
        Hint(hint, Vector3.Lerp(at.position, transform.TransformPoint(Local(side * 0.2f, 0.62f, 0f)), 0.6f) + (Vector3.down * 0.15f + transform.right * side * 0.12f) * height);
    }

    void Foot(AvatarIKGoal goal, AvatarIKHint hint, Transform at, float side)
    {
        if (at == null) return;
        Goal(goal, at.position + at.rotation * new Vector3(0f, AnkleHeight, -Ankle) * height, at.rotation);
        Hint(hint, transform.TransformPoint(Local(side * 0.09f, 0.45f, 0.8f)));
    }

    // נקודה ביחס לגובה הדמות. ה-transform כבר מוקטן לגובה, ולכן מחלקים בסקייל
    Vector3 Local(float x, float y, float z) => new Vector3(x, y, z) * (height / transform.lossyScale.y);

    void Goal(AvatarIKGoal goal, Vector3 pos, Quaternion rot)
    {
        anim.SetIKPositionWeight(goal, 1f); anim.SetIKRotationWeight(goal, 1f);
        anim.SetIKPosition(goal, pos); anim.SetIKRotation(goal, rot);
    }

    void Hint(AvatarIKHint hint, Vector3 pos)
    {
        anim.SetIKHintPositionWeight(hint, 1f);
        anim.SetIKHintPosition(hint, pos);
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return; // Pause: האצבעות כבר מכופפות, וה-Animator לא מאפס אותן
        if (seat != null) // bodyPosition הוא מרכז המסה: מתקנים לפי איפה האגן יצא בפועל
            bodyOffset = Vector3.ClampMagnitude(bodyOffset + Hips - anim.GetBoneTransform(HumanBodyBones.Hips).position, 0.6f);
        Curl(LeftFingers, handL, curlL);
        Curl(RightFingers, handR, curlR);
    }

    void Curl(HumanBodyBones[] fingers, Transform at, float degrees)
    {
        if (at == null) return;
        foreach (var f in fingers)
        {
            var bone = anim.GetBoneTransform(f);
            if (bone != null) bone.Rotate(at.right, degrees, Space.World);
        }
    }
}
