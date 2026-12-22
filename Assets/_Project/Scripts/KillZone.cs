using UnityEngine;

public enum DeathCause { Hit, Hole, Caught, Crash }

// כל מגע = מוות. גם Stay: אם נכנסו בשנייה של החסינות אחרי מוות, זה יתפוס מיד אחריה
public class KillZone : MonoBehaviour
{
    public DeathCause cause = DeathCause.Hole;

    void OnTriggerEnter(Collider other) => Touch(other);
    void OnTriggerStay(Collider other) => Touch(other);

    void Touch(Collider other)
    {
        if (other.CompareTag("Player") && NightManager.Instance != null) NightManager.Instance.Kill(cause);
    }
}
