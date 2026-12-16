using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    bool used;

    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;
        NightManager.Instance.CompleteNight();
    }
}
