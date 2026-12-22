using UnityEngine;

// פריט לאיסוף: מסתובב, עולה ויורד, ונאסף במגע. צריך Collider מסוג Trigger על אותו אובייקט. ה-Mode מחליט מה קורה (CollectMode)
public class Collectible : MonoBehaviour
{
    public string id;               // "ring"
    public string label;            // "the ring", כמו שמופיע על המסך
    public AudioClip pickup;        // ריק = שקט
    [SerializeField] Transform model;        // מה שמסתובב. ריק = הכול
    [SerializeField] float spin = 60f, bob = 0.06f;

    Vector3 rest;

    void Start()
    {
        if (model == null) model = transform;
        rest = model.localPosition;
    }

    void Update()
    {
        model.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
        model.localPosition = rest + Vector3.up * Mathf.Sin(Time.time * 2f) * bob;
    }

    void OnTriggerEnter(Collider other) => Touch(other);
    void OnTriggerStay(Collider other) => Touch(other);

    void Touch(Collider other)
    {
        var nm = NightManager.Instance;
        if (!other.CompareTag("Player") || nm == null || nm.Busy || !(nm.Mode is CollectMode mode)) return;
        gameObject.SetActive(false);
        mode.Collect(this);
    }
}
