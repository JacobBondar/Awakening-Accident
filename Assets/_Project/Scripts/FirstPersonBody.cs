using UnityEngine;

// הגוף שלו כשרואים דרך העיניים: בלי ראש, בלי שיער ובלי צל (צל בלי ראש היה מסגיר). ליד VignetteActor, אחרי ש-PoseIK סיים.
[DefaultExecutionOrder(100)]
public class FirstPersonBody : MonoBehaviour
{
    Transform head;

    public Transform Head => head;

    void Start()
    {
        var anim = GetComponentInChildren<Animator>();
        head = anim.GetBoneTransform(HumanBodyBones.Head);
        foreach (var r in anim.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (r.name.Contains("Hair") || r.name.Contains("Eyelash")) r.enabled = false;
        }
        foreach (var s in anim.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true; // המצלמה בתוך הגוף: שלא ייעלם
    }

    void LateUpdate()
    {
        if (head != null) head.localScale = Vector3.one * 0.001f;
    }
}
