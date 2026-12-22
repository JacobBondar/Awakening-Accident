using UnityEngine;

// מצמיד את הגוף של הגיבור לדברים בעולם בעזרת IK. על אותו אובייקט של ה-Animator (השכבה עם IK Pass).
// Ride: אגן על האוכף, ידיים על הכידון, רגליים על הדוושות.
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

    Animator anim;
    BikeRig bike;
    float height;
    Vector3 bodyOffset;

    static readonly HumanBodyBones[] Fingers =
    {
        HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate,
        HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate,
        HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate,
        HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate,
    };

    void Awake() => anim = GetComponent<Animator>();

    public void Ride(BikeRig rig, float characterHeight)
    {
        bike = rig;
        height = characterHeight;
        bodyOffset = Vector3.zero;
    }

    public void Clear() => bike = null;

    void OnAnimatorIK(int layer)
    {
        if (bike == null) return;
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
        if (bike == null) return;
        // bodyPosition הוא מרכז המסה ולא האגן: מתקנים לפי איפה האגן יצא בפועל
        var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
        bodyOffset = Vector3.ClampMagnitude(bodyOffset + bike.transform.InverseTransformVector(HipsTarget - hips.position), 0.5f);

        foreach (var f in Fingers)
        {
            var t = anim.GetBoneTransform(f);
            if (t != null) t.Rotate(bike.transform.right, fingerCurl, Space.World); // האצבעות נסגרות סביב הכידון
        }
    }
}
