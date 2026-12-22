using UnityEngine;

// משנה את יחסי הגוף של דמות (ראש גדול יותר לילד, גפיים קצרות לתינוק) בלי מודל נוסף.
// ה-Animator לא כותב Scale של עצמות, ולכן מספיק להציב אותו פעם אחת.
[RequireComponent(typeof(Animator))]
public class BodyProportions : MonoBehaviour
{
    [SerializeField] float headScale = 1f;

    void Awake() => Apply();

    public void Apply()
    {
        if (!TryGetComponent(out Animator anim) || !anim.isHuman) return;
        var head = anim.GetBoneTransform(HumanBodyBones.Head);
        if (head != null) head.localScale = Vector3.one * headScale;
    }
}
