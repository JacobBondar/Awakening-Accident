using UnityEngine;

// מסובב את הגלגלים של האופניים לפי המהירות של השחקן (ThirdPersonController.CurrentSpeed)
public class BikeWheels : MonoBehaviour
{
    [SerializeField] Transform[] wheels;
    [SerializeField] float wheelRadius = 0.3f;
    ThirdPersonController player;

    void Start() => player = GetComponentInParent<ThirdPersonController>();

    void Update()
    {
        if (player == null || wheels == null) return;
        float worldRadius = wheelRadius * transform.lossyScale.y;
        float degrees = player.CurrentSpeed / Mathf.Max(0.01f, worldRadius) * Mathf.Rad2Deg * Time.deltaTime;
        foreach (var w in wheels)
            if (w != null) w.Rotate(Vector3.right, degrees, Space.Self);
    }
}
