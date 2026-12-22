using UnityEngine;

// יד ימין של המלצר מחזיקה מגש מעל הכתף. על האובייקט של ה-Animator (צריך IK Pass); המגש הוא ילד של אותו אובייקט
[RequireComponent(typeof(Animator))]
public class ServingTray : MonoBehaviour
{
    [SerializeField] Transform palm;    // מתחת למגש

    Animator anim;

    void Awake() => anim = GetComponent<Animator>();

    void OnAnimatorIK(int layer)
    {
        if (palm == null) return;
        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
        anim.SetIKPosition(AvatarIKGoal.RightHand, palm.position);
        anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 1f);
        anim.SetIKRotation(AvatarIKGoal.RightHand, Quaternion.LookRotation(palm.right, Vector3.down)); // כף היד למעלה
        anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 1f);
        anim.SetIKHintPosition(AvatarIKHint.RightElbow, palm.position + palm.right * 0.25f - Vector3.up * 0.5f);
    }
}
