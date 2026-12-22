using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    bool used;

    void OnTriggerEnter(Collider other) => Touch(other, true);

    // גם Stay: אם נכנסו ליעד בזמן שהמשחק היה עסוק, הוא יעבוד מיד אחר כך
    void OnTriggerStay(Collider other) => Touch(other, false);

    void Touch(Collider other, bool entered)
    {
        if (used || !other.CompareTag("Player")) return;
        var nm = NightManager.Instance;
        if (nm == null) return;
        used = nm.CompleteNight();
        if (!used && entered && !nm.Busy) nm.Mode.OnGoalBlocked();
    }
}
