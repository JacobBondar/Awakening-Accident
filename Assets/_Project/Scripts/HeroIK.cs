using UnityEngine;

// מצמיד את הגוף של הגיבור לדברים בעולם בעזרת IK. על אותו אובייקט של ה-Animator (השכבה עם IK Pass).
// Ride: אגן על האוכף, ידיים על הכידון, רגליים על הדוושות.
// GrabHead: ידיים לצדי הראש, מכל פוזה (יושב, רוכב, נוהג). בהליכה הקליפ Agony עושה את זה טוב יותר (NightMode.EndPose).
[RequireComponent(typeof(Animator))]
public class HeroIK : MonoBehaviour
{
    // ביחס לגובה הדמות
    [SerializeField] float lean = 22f;             // מעלות קדימה
    [SerializeField] float hipsAboveSeat = 0.055f; // מעצם האגן עד מה שיושב על האוכף
    [SerializeField] float ballOfFoot = 0.075f;    // מהקרסול עד כרית כף הרגל
    [SerializeField] float ankleHeight = 0.05f;    // מהסוליה עד הקרסול
    [SerializeField] float palm = 0.045f;          // מפרק כף היד עד אמצע כף היד
    [SerializeField] float fingerCurl = 48f;

    [SerializeField] float headHalfWidth = 0.055f;  // מאמצע הראש עד כף היד
    [SerializeField] float headCenter = 0.06f;      // מעצם הראש (בסיס הגולגולת) עד אמצע הראש

    Animator anim;
    BikeRig bike;
    float height;
    float grab, grabSpeed;                          // 0 = ידיים בפוזה הרגילה, 1 = על הראש
    Vector3 bodyOffset;
    Vector3 headPos, headUp = Vector3.up;           // ביחס ל-transform, מסוף הפריים הקודם: בתוך OnAnimatorIK העצמות עוד לפני התזוזה של הגוף

    static readonly HumanBodyBones[] Fingers =
    {
        HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate,
        HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate,
        HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate,
        HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate,
    };

    void Awake() => anim = GetComponent<Animator>();

    public void Init(float characterHeight) => height = characterHeight;

    // הידיים עולות לראש תוך seconds
    public void GrabHead(float seconds) => grabSpeed = 1f / Mathf.Max(0.01f, seconds);

    public void Ride(BikeRig rig, float characterHeight)
    {
        bike = rig;
        height = characterHeight;
        bodyOffset = Vector3.zero;
    }

    // עוזב הכול: כידון וראש
    public void Clear()
    {
        bike = null;
        ReleaseHead();
    }

    public void ReleaseHead() => grab = grabSpeed = 0f;

    void Update() => grab = Mathf.Clamp01(grab + grabSpeed * Time.deltaTime);

    void OnAnimatorIK(int layer)
    {
        if (bike != null) RidePose();
        if (grab > 0f) HeadHands();
    }

    void HeadHands()
    {
        float w = Mathf.SmoothStep(0f, 1f, grab);
        var head = anim.GetBoneTransform(HumanBodyBones.Head);
        float big = head.localScale.x; // ראש גדול של ילד (BodyProportions)
        Transform b = transform;
        Vector3 up = b.TransformDirection(headUp);
        Vector3 center = b.TransformPoint(headPos) + up * headCenter * height * big + b.forward * 0.02f * height;
        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 side = b.right * i;
            Vector3 fingers = (up - b.forward * 0.35f - side * 0.25f).normalized;   // האצבעות למעלה ומעט אחורה, סביב הראש
            Quaternion rot = Quaternion.LookRotation(fingers, side);                // גב היד החוצה
            Vector3 pos = center + side * headHalfWidth * height * big - fingers * palm * height;
            var goal = i < 0 ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
            var hint = i < 0 ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
            if (bike != null) // מהכידון אל הראש
            {
                pos = Vector3.Lerp(anim.GetIKPosition(goal), pos, w) + b.forward * Mathf.Sin(w * Mathf.PI) * 0.06f * height;
                rot = Quaternion.Slerp(anim.GetIKRotation(goal), rot, w);
            }
            float k = bike != null ? 1f : w;
            anim.SetIKPositionWeight(goal, k); anim.SetIKRotationWeight(goal, k);
            anim.SetIKPosition(goal, pos); anim.SetIKRotation(goal, rot);
            anim.SetIKHintPositionWeight(hint, k);
            anim.SetIKHintPosition(hint, center + (side * 0.35f + b.forward * 0.2f - up * 0.12f) * height);
        }
        if (bike != null) // המבט יורד בכאב
        {
            anim.SetLookAtWeight(1f, 0.25f, 1f, 0f, 0.4f);
            anim.SetLookAtPosition(Vector3.Lerp(bike.transform.position + bike.transform.forward * 6f + Vector3.up * height * 0.8f, bike.transform.position + bike.transform.forward * height, w));
        }
    }

    void RidePose()
    {
        Transform b = bike.transform;

        anim.bodyRotation = b.rotation * Quaternion.Euler(lean, 0f, 0f);
        anim.bodyPosition = HipsTarget + b.TransformVector(bodyOffset);
        anim.SetLookAtWeight(1f, 0.1f, 0.8f, 0f, 0.6f);
        anim.SetLookAtPosition(b.position + b.forward * 6f + Vector3.up * height * 0.8f);

        Foot(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, bike.pedalL, -1f);
        Foot(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, bike.pedalR, 1f);
        Hand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, bike.gripL, -1f);
        Hand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, bike.gripR, 1f);
    }

    Vector3 HipsTarget => bike.seat.position + Vector3.up * hipsAboveSeat * height;

    void Foot(AvatarIKGoal goal, AvatarIKHint hint, Transform pedal, float side)
    {
        Transform b = bike.transform;
        // העקב עולה מעט כשהדוושה למטה
        float down = Mathf.InverseLerp(0.1f, -0.1f, b.InverseTransformPoint(pedal.position).y - b.InverseTransformPoint(bike.crank.position).y);
        Quaternion rot = b.rotation * Quaternion.Euler(Mathf.Lerp(2f, 16f, down), side * 4f, 0f);
        Set(goal, pedal.position + rot * new Vector3(0f, ankleHeight, -ballOfFoot) * height, rot);
        anim.SetIKHintPositionWeight(hint, 1f);
        anim.SetIKHintPosition(hint, b.TransformPoint(new Vector3(side * 0.12f, 0.6f, 1.2f)));
    }

    void Hand(AvatarIKGoal goal, AvatarIKHint hint, Transform grip, float side)
    {
        Transform b = bike.transform;
        Quaternion rot = b.rotation * Quaternion.Euler(12f, -side * 8f, 0f);
        Set(goal, grip.position + rot * new Vector3(0f, 0.012f, -palm) * height, rot);
        anim.SetIKHintPositionWeight(hint, 1f);
        anim.SetIKHintPosition(hint, b.TransformPoint(new Vector3(side * 0.6f, 0.5f, -0.3f)));
    }

    void Set(AvatarIKGoal goal, Vector3 pos, Quaternion rot)
    {
        anim.SetIKPositionWeight(goal, 1f);
        anim.SetIKRotationWeight(goal, 1f);
        anim.SetIKPosition(goal, pos);
        anim.SetIKRotation(goal, rot);
    }

    void LateUpdate()
    {
        var head = anim.GetBoneTransform(HumanBodyBones.Head);
        if (head != null)
        {
            headPos = transform.InverseTransformPoint(head.position);
            headUp = transform.InverseTransformDirection((head.position - anim.GetBoneTransform(HumanBodyBones.Neck).position).normalized);
        }
        if (bike == null) return;
        // bodyPosition הוא מרכז המסה ולא האגן: מתקנים לפי איפה האגן יצא בפועל
        var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
        bodyOffset = Vector3.ClampMagnitude(bodyOffset + bike.transform.InverseTransformVector(HipsTarget - hips.position), 0.5f);

        foreach (var f in Fingers)
        {
            var t = anim.GetBoneTransform(f);
            if (t != null) t.Rotate(bike.transform.right, fingerCurl * (1f - grab), Space.World); // האצבעות נסגרות סביב הכידון
        }
    }
}
