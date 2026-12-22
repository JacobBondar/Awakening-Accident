using UnityEngine;

// חייל עומד. מסתובב ומצדיע פעם אחת כשסיור עובר לידו, ואם אין סיור אז לשחקן. לא מסוכן; ה-Collider שלו חוסם
public class SoldierGuard : MonoBehaviour
{
    [SerializeField] float noticeDistance = 4.5f;

    Animator anim;
    Quaternion home;
    bool noticed;
    float facing;       // שניות שנשאר לפנות אל מי שעובר
    Transform target;

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        home = transform.rotation;
        // כל אחד מתחיל במקום אחר ב-Idle, לפי המיקום שלו (דטרמיניסטי)
        if (anim != null) anim.Play("Idle", 0, Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.61f, 1f));
    }

    void Update()
    {
        if (anim == null || Time.deltaTime <= 0f) return;
        var near = Nearest(out float distance);
        if (!noticed && near != null && distance < noticeDistance)
        {
            noticed = true;
            target = near;
            facing = 2.6f;
            anim.CrossFadeInFixedTime("Salute", 0.2f, 0, 0f); // חוזר ל-Idle לבד
        }
        else if (noticed && distance > noticeDistance + 2f) noticed = false;

        facing -= Time.deltaTime;
        Quaternion want = home;
        if (facing > 0f && target != null)
        {
            Vector3 to = target.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(to);
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 260f * Time.deltaTime);
    }

    Transform Nearest(out float distance)
    {
        Transform best = null;
        distance = float.MaxValue;
        foreach (var p in SoldierPatrol.All)
        {
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (d < distance) { distance = d; best = p.transform; }
        }
        if (best != null && distance < noticeDistance + 2f) return best;
        var nm = NightManager.Instance;
        if (nm == null) return best;
        distance = Vector3.Distance(nm.Player.position, transform.position);
        return nm.Player;
    }
}
