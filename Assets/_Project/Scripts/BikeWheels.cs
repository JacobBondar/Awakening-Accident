using UnityEngine;

// מסובב את הגלגלים והדוושות של האופניים לפי המהירות של השחקן (NightManager.PlayerSpeed)
public class BikeWheels : MonoBehaviour
{
    [SerializeField] Transform[] wheels;
    [SerializeField] float wheelRadius = 0.3f;
    [SerializeField] float gear = 0.28f; // סיבובי דוושה לכל סיבוב גלגל
    BikeRig rig;
    public float Speed { get; set; } = -1f; // מ'/שנ'. שלילי = המהירות של השחקן (הרודפים קובעים בעצמם)

    void Start() => TryGetComponent(out rig);

    void Update()
    {
        var nm = NightManager.Instance;
        if (nm == null || wheels == null) return;
        float worldRadius = wheelRadius * transform.lossyScale.y;
        float degrees = (Speed >= 0f ? Speed : nm.PlayerSpeed) / Mathf.Max(0.01f, worldRadius) * Mathf.Rad2Deg * Time.deltaTime;
        foreach (var w in wheels)
            if (w != null) w.Rotate(Vector3.right, degrees, Space.Self);

        if (rig == null || rig.crank == null) return;
        rig.crank.Rotate(Vector3.right, degrees * gear, Space.Self);
        rig.pedalL.rotation = rig.pedalR.rotation = transform.rotation; // הדוושות נשארות אופקיות
    }
}
