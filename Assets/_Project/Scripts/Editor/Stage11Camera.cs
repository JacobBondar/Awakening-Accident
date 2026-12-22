using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// מדידת קפיצות המצלמה, דרך AutopilotBridge ("call Stage11Camera.X arg"). עורך בלבד.
public static class Stage11Camera
{
    static void Log(string s) => Debug.Log("[CAM] " + s);
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static readonly FieldInfo Yaw = typeof(ThirdPersonCamera).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);
    static NightManager Nm => NightManager.Instance;

    class Meter
    {
        float last = -1f, max, maxOut, min = 99f, sum, dt; int frames, over3, over5, inside, behind, close;
        Vector3 at;
        public void Break() => last = -1f;
        public void Tick()
        {
            Vector3 cam = Nm.PlayerCamera.transform.position, head = Nm.Controller.CameraTarget.position;
            int mask = ((LayerMask)typeof(ThirdPersonCamera).GetField("collisionMask", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Nm.PlayerCamera)).value;
            float d = Vector3.Distance(cam, head);
            frames++; min = Mathf.Min(min, d); sum += d; dt += Time.deltaTime; if (d < 1.2f) close++;
            if (last >= 0f)
            {
                float c = last - d;
                if (c > max) { max = c; at = Nm.Player.position; }
                maxOut = Mathf.Max(maxOut, -c);
                if (c > 0.3f) over3++; if (c > 0.5f) over5++;
            }
            last = d;
            if (Physics.CheckSphere(cam, 0.06f, mask, QueryTriggerInteraction.Ignore)) inside++;
            if (Physics.Linecast(head, cam, mask, QueryTriggerInteraction.Ignore)) behind++;
        }
        public string Report => $"{frames} frames of {dt / Mathf.Max(1, frames) * 1000f:0.0} ms: pull-in max {max:0.00} m at {at}, over 0.3 m {over3}, over 0.5 m {over5}, move out max {maxOut:0.00}, inside a wall {inside}, wall between {behind}, distance avg {sum / Mathf.Max(1, frames):0.00} min {min:0.00}, closer than 1.2 m {close * 100 / Mathf.Max(1, frames)}%";
    }

    // Watch <שניות משחק>: לאורך משחק רגיל. נגמר גם כשהלילה מתחלף
    static void Watch(string arg)
    {
        float end = Time.time + F(arg); int night = -1; var m = new Meter();
        var go = new GameObject("Stage11Camera"); Object.DontDestroyOnLoad(go);
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm != null && night < 0 && !Nm.Busy) night = Nm.CurrentNight;
            if (Nm == null || Time.time > end || night >= 0 && Nm.CurrentNight != night) { Log($"WATCH night {night + 1}: {m.Report}"); Object.Destroy(go); return; }
            if (Nm.Busy || !Nm.IsInputOn || Time.deltaTime <= 0f || !Nm.PlayerCamera.enabled) { m.Break(); return; }
            m.Tick();
        };
    }

    // Spin <כמה נקודות>: מציב אותו צמוד לקירות (נקודות קבועות לפי seed) ומסובב את המצלמה סיבוב שלם לכל צד, 200 מעלות בשנייה
    static void Spin(string arg)
    {
        int n = int.Parse(arg), i = -1; var m = new Meter(); float t = 99f; var rnd = new System.Random(5); var spots = new List<Vector3>();
        int mask = 1 << LayerMask.NameToLayer("LevelWalls");
        var all = Nm.Level.grids.SelectMany(g => from x in Enumerable.Range(0, g.walk.GetLength(0)) from y in Enumerable.Range(0, g.walk.GetLength(1)) where g.walk[x, y] select g.World(new Vector2Int(x, y))).ToList();
        var near = all.Where(p => Physics.CheckSphere(p + Vector3.up * 1.2f, 1.1f, mask) && !Physics.CheckSphere(p + Vector3.up * 1.2f, 0.45f, mask)).ToList();
        if (near.Count == 0) { Log("no walls near the paths"); return; }
        for (int k = 0; k < n; k++) spots.Add(near[rnd.Next(near.Count)]);
        var go = new GameObject("Stage11Camera");
        go.AddComponent<Stage11Sampler>().Sample = () =>
        {
            if (Nm.Busy || Time.deltaTime <= 0f) { m.Break(); return; }
            t += Time.deltaTime;
            if (t > 4.6f)
            {
                if (++i >= n) { Log($"SPIN night {Nm.CurrentNight + 1}, {near.Count} places: {m.Report}"); Object.Destroy(go); return; }
                Stage11Flow.Place(spots[i], Vector3.forward); m.Break(); t = 0f; return;
            }
            if (t < 0.5f) return;
            float s = t < 2.5f ? 1f : -1f, local = t < 2.5f ? t - 0.5f : t - 2.5f;
            float rate = 200f * Mathf.Clamp01(local / 0.15f) * Mathf.Clamp01((2f - local) / 0.15f);
            Yaw.SetValue(Nm.PlayerCamera, (float)Yaw.GetValue(Nm.PlayerCamera) + s * rate * Time.deltaTime);
            m.Tick();
        };
    }
}
