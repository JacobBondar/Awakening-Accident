using UnityEngine;

public class Hazard : MonoBehaviour, IDanger
{
    public Vector3 DangerPoint => transform.position;
    public float DangerRadius => 1.1f;

    public Vector3 a, b; // נקבעים ע"י LevelBuilder
    public float speed = 1.5f;
    [SerializeField] float walkAnimSpeed = 1.4f; // מ'/שנ' שאנימציית ההליכה מציגה במהירות 1. מתאים את קצב הצעדים ל-speed
    [SerializeField] RuntimeAnimatorController animatorController; // ריק = בלי דמות (הקפסולה של לילות 1–2)
    float t;

    void Start()
    {
        var anim = GetComponentInChildren<Animator>();
        if (anim == null) return;
        if (animatorController != null) anim.runtimeAnimatorController = animatorController;
        anim.applyRootMotion = false;
        anim.speed = speed / Mathf.Max(0.01f, walkAnimSpeed);
    }

    void Update()
    {
        t += Time.deltaTime * speed / Mathf.Max(0.01f, Vector3.Distance(a, b));
        transform.position = Vector3.Lerp(a, b, Mathf.PingPong(t, 1f));

        // פונה לכיוון התנועה: אל b בחצי הראשון של המחזור, אל a בחצי השני
        Vector3 dir = Mathf.Repeat(t, 2f) < 1f ? b - a : a - b;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
    }

    void OnTriggerEnter(Collider other) => Touch(other);
    void OnTriggerStay(Collider other) => Touch(other); // נגעו בשנייה של החסינות אחרי מוות

    static void Touch(Collider other)
    {
        if (other.CompareTag("Player") && NightManager.Instance != null) NightManager.Instance.Kill(DeathCause.Hit);
    }
}
