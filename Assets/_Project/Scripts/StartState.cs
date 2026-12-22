using UnityEngine;

// דמות ברקע שמתחילה במצב מסוים של הבקר (מחיאות כפיים, הליכה במקום)
public class StartState : MonoBehaviour
{
    public string state = "Idle";

    void OnEnable()
    {
        if (TryGetComponent(out Animator anim)) anim.Play(state, 0, 0f);
    }
}
