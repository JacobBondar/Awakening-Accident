using UnityEngine;

// מסובב את הגלגלים והדוושות של האופניים לפי המהירות של השחקן (ThirdPersonController.CurrentSpeed)
public class BikeWheels : MonoBehaviour
{
    [SerializeField] Transform[] wheels;
    [SerializeField] float wheelRadius = 0.3f;
    [SerializeField] float gear = 0.28f; // סיבובי דוושה לכל סיבוב גלגל
    ThirdPersonController player;
    BikeRig rig;

    void Start()
    {
        player = GetComponentInParent<ThirdPersonController>();
        TryGetComponent(out rig);
    }

    void Update()
    {
        if (player == null || wheels == null) return;
        float worldRadius = wheelRadius * transform.lossyScale.y;
        float degrees = player.CurrentSpeed / Mathf.Max(0.01f, worldRadius) * Mathf.Rad2Deg * Time.deltaTime;
        foreach (var w in wheels)
            if (w != null) w.Rotate(Vector3.right, degrees, Space.Self);

        if (rig == null || rig.crank == null) return;
        rig.crank.Rotate(Vector3.right, degrees * gear, Space.Self);
        rig.pedalL.rotation = rig.pedalR.rotation = transform.rotation; // הדוושות נשארות אופקיות
    }
}
