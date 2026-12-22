using System.Collections.Generic;
using UnityEngine;

// לילה 3, 1991: בוקר הגיוס. רצים ברחוב, דרך שער הבסיס ושטח הכינוס, אל האוטובוס.
// השלב הוא OpenGenerator עם AllDangersBlocked: תמיד יש דרך שלא חוצה אף סיור.
public class EnlistMode : OpenMode
{
    [SerializeField] EnlistKit kit;
    [SerializeField] AudioSource source;
    [SerializeField] Vector3 morningSun = new Vector3(30f, -55f, 0f);

    [Header("Audio (empty = silent)")]
    [SerializeField] AudioClip soldierShout;
    [SerializeField] AudioClip busEngine;
    [SerializeField] AudioClip busHorn;

    const float RunnerSpeed = 7f, RunnerNotice = 9f; // מהיר מהריצה של השחקן: הוא לא נתקע מאחוריו

    // כמה מהדרך עברנו, ומה שומעים. בכל שלב עולה עוד אחד לאוטובוס
    static readonly (float at, string line, bool horn)[] Calls =
    {
        (0.28f, "Sergeant: The bus is leaving soon! Move it!", false),
        (0.58f, "Sergeant: Last call for the bus!", true),
        (0.84f, "Driver: Run! I'm closing the door!", true),
    };

    ArmyBus bus;
    readonly List<(Recruit who, float arc, List<Vector3> path)> runners = new List<(Recruit, float, List<Vector3>)>();
    int call;
    float callUntil;    // קריאת הסמל לא נדרסת ע"י חייל שעומד בדרך
    Quaternion sunBefore;
    bool sunMoved;

    protected override LevelInfo Build(OpenData data, int seed, Transform parent)
    {
        int gate = EnlistLayout.GateRow(data);
        var info = OpenLevelBuilder.Build(data, Night.tileKit, seed, parent, c => EnlistYard.KitAt(data, kit, Night.tileKit, gate, c));
        info.spawnPoint.localPosition += Vector3.forward * 0.8f; // מקום למצלמה מאחוריו
        EnlistYard.Dress(data, kit, Night.tileKit, gate, seed, info);
        return info;
    }

    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        sunBefore = Nm.Sun.transform.rotation;
        sunMoved = true;
        Nm.Sun.transform.rotation = Quaternion.Euler(morningSun);

        bus = level.GetComponentInChildren<ArmyBus>();
        if (bus != null) bus.Init(busEngine, busHorn);
        SpawnRunners(level);
    }

    // נקרא מיד ב-RemoveMode (SetActive false), לפני שהלילה הבא נטען
    void OnDisable()
    {
        if (sunMoved && Nm != null && Nm.Sun != null) Nm.Sun.transform.rotation = sunBefore;
        sunMoved = false;
    }

    // מתגייסים שעומדים בדרך ומתחילים לרוץ כשהשחקן מגיע. הם מראים דרך שלא חוצה אף סיור
    void SpawnRunners(LevelInfo level)
    {
        if (kit.recruits == null || kit.recruits.Length == 0) return;
        var cells = EnlistLayout.SafeRoute(Data);
        var grid = new WalkGrid { walk = EnlistLayout.SafeWalk(Data), origin = level.grids[0].origin, cell = level.grids[0].cell };
        float[] starts = { 0.14f, 0.4f, 0.66f };
        for (int i = 0; i < starts.Length; i++)
        {
            int k = Mathf.RoundToInt((cells.Count - 1) * starts[i]);
            var path = GridPath.Smooth(grid, cells.GetRange(k, cells.Count - k), 0.45f);
            if (path.Count == 0) continue;
            if (bus != null)
            {
                path.RemoveAt(path.Count - 1);
                path.AddRange(bus.DoorPath());
            }
            var who = Instantiate(kit.recruits[i % kit.recruits.Length], level.transform).GetComponent<Recruit>();
            Vector3 pos = grid.World(cells[k]), dir = path[0] - pos;
            dir.y = 0f;
            who.StandAt(pos, dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity);
            runners.Add((who, level.ArcAt(pos), path));
        }
    }

    void Update()
    {
        if (Level == null || Nm.Busy || !MoveOn) return;
        float arc = Level.ArcAt(Nm.Player.position);
        foreach (var (who, at, path) in runners)
            if (arc > at - RunnerNotice) who.Go(path, RunnerSpeed);

        if (call >= Calls.Length || arc < Calls[call].at * Level.RouteLength) return;
        var c = Calls[call++];
        callUntil = Time.time + 3.5f;
        if (HudUI.Instance != null)
        {
            HudUI.Instance.Subtitle(c.line, 3.5f);
            HudUI.Instance.Objective(Night.objective, 4f);
        }
        if (bus == null) return;
        bus.BoardNext();
        if (c.horn) bus.Honk();
    }

    public override void OnRespawn()
    {
        call = 0;
        if (bus != null) bus.ResetTo();
        foreach (var r in runners) r.who.ResetTo();
        if (HudUI.Instance != null) HudUI.Instance.Objective(Night.objective, 4f);
    }

    public void SoldierSays(string line)
    {
        if (HudUI.Instance != null && (Nm.Busy || Time.time > callUntil)) HudUI.Instance.Subtitle(line, 2.2f);
        if (source != null && soldierShout != null) source.PlayOneShot(soldierShout);
    }
}
