using System.Collections.Generic;
using UnityEngine;

// חייל או זוג חיילים שצועדים הלוך וחזור על קו. בקצה עוצרים, מצדיעים לפעמים ומסתובבים. להתנגש בהם = מוות.
// צריך Collider מסוג Trigger ו-Rigidbody קינמטי. הבקר: Npc_Basic (Idle, Walk, Salute)
public class SoldierPatrol : MonoBehaviour, IDanger
{
    public static readonly List<SoldierPatrol> All = new List<SoldierPatrol>();

    public Vector3 DangerPoint => transform.position;
    public float DangerRadius => radius;

    [SerializeField] float radius = 1.1f;           // לשחקן האוטומטי: מטרים שבהם המגע כבר אפשרי
    [SerializeField] float speed = 1.7f;
    [SerializeField] float walkAnimSpeed = 1.4f;    // מ'/שנ' שאנימציית ההליכה מציגה במהירות 1
    [SerializeField] float turnSeconds = 1.3f;
    [SerializeField] float warnDistance = 4.5f;

    Vector3 a, b;
    Animator[] anims;
    bool toB = true;
    float wait;
    int turns;
    float nextWarning;

    public void Init(Vector3 a, Vector3 b, int index)
    {
        this.a = a;
        this.b = b;
        turns = index;                              // שלא כולם יצדיעו יחד
        transform.position = Vector3.Lerp(a, b, index * 0.37f % 1f);
        transform.rotation = Quaternion.LookRotation(b - a);
        anims = GetComponentsInChildren<Animator>();
        Play("Walk", speed / walkAnimSpeed, 0f);
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        if (anims == null || Time.deltaTime <= 0f) return;
        Vector3 target = toB ? b : a, dir = b - a;
        if (wait > 0f)
        {
            wait -= Time.deltaTime;
            // קודם עומדים (או מצדיעים), ובחצי השני מסתובבים
            if (wait < turnSeconds * 0.5f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(target - transform.position), 360f / turnSeconds * Time.deltaTime);
            if (wait <= 0f)
            {
                transform.rotation = Quaternion.LookRotation(toB ? dir : -dir);
                Play("Walk", speed / walkAnimSpeed, 0.2f);
            }
        }
        else
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            if ((transform.position - target).sqrMagnitude < 0.0001f)
            {
                toB = !toB;
                bool salute = ++turns % 2 == 0;
                wait = salute ? turnSeconds + 1.2f : turnSeconds;
                Play(salute ? "Salute" : "Idle", 1f, 0.2f);
            }
        }
        Warn();
    }

    void Play(string state, float animSpeed, float fade)
    {
        foreach (var anim in anims)
        {
            anim.speed = animSpeed;
            if (fade > 0f) anim.CrossFadeInFixedTime(state, fade, 0, 0f);
            else anim.Play(state, 0, 0f);
        }
    }

    // השחקן קרוב ולפנים: אזהרה לפני המגע
    void Warn()
    {
        var nm = NightManager.Instance;
        if (nm == null || nm.Busy || Time.time < nextWarning) return;
        Vector3 to = nm.Player.position - transform.position;
        to.y = 0f;
        if (to.magnitude > warnDistance || Vector3.Dot(to.normalized, transform.forward) < 0.4f) return;
        nextWarning = Time.time + 7f;
        if (nm.Mode is EnlistMode mode) mode.SoldierSays("Soldier: Clear the way!");
    }

    void OnTriggerEnter(Collider other) => Touch(other);
    void OnTriggerStay(Collider other) => Touch(other); // נגעו בשנייה של החסינות אחרי מוות

    static void Touch(Collider other)
    {
        var nm = NightManager.Instance;
        if (nm == null || !other.CompareTag("Player") || !nm.Kill(DeathCause.Hit)) return;
        if (nm.Mode is EnlistMode mode) mode.SoldierSays("Soldier: Watch where you're going!");
    }
}
