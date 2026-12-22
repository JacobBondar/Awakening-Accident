using System.Collections.Generic;
using UnityEngine;

// מתגייס עם קיטבג: עומד, ואז הולך או רץ לאורך נקודות עד לתוך האוטובוס ונעלם. בלי Collider: לא חוסם ולא מסוכן
public class Recruit : MonoBehaviour
{
    [SerializeField] float walkAnimSpeed = 1.4f, runAnimSpeed = 4.2f; // מ'/שנ' שהקליפים מציגים במהירות 1

    Animator anim;
    Vector3 home;
    Quaternion homeRotation;
    List<Vector3> path;
    int next;
    float speed;

    public bool Moving => path != null;
    public bool Gone { get; private set; }

    void Awake() => anim = GetComponentInChildren<Animator>();

    public void StandAt(Vector3 pos, Quaternion rot)
    {
        home = pos;
        homeRotation = rot;
        ResetTo();
    }

    public void ResetTo()
    {
        gameObject.SetActive(true);
        Gone = false;
        path = null;
        transform.SetPositionAndRotation(home, homeRotation);
        Play("Idle", 1f);
    }

    public void Go(List<Vector3> points, float metersPerSecond)
    {
        if (Gone || Moving || points == null || points.Count == 0) return;
        path = points;
        next = 0;
        speed = metersPerSecond;
        bool run = speed > 3f;
        Play(run ? "Run" : "Walk", speed / (run ? runAnimSpeed : walkAnimSpeed));
    }

    void Update()
    {
        if (path == null || Time.deltaTime <= 0f) return;
        float step = speed * Time.deltaTime;
        while (step > 0f)
        {
            Vector3 to = path[next] - transform.position;
            float d = to.magnitude;
            if (d > step) { transform.position += to / d * step; break; }
            transform.position = path[next];
            step -= d;
            if (++next < path.Count) continue;
            path = null;
            Gone = true;
            gameObject.SetActive(false); // בפנים
            return;
        }
        Vector3 dir = path[next] - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0004f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
    }

    void Play(string state, float animSpeed)
    {
        if (anim == null) return;
        anim.speed = animSpeed;
        // שלב אחר לכל אחד, שלא יזוזו יחד
        anim.Play(state, 0, Mathf.Repeat(home.x * 0.41f + home.z * 0.23f, 1f));
    }
}
