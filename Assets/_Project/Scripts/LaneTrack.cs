using System.Collections.Generic;
using UnityEngine;

// על שורש השלב של מסלול נתיבים: הנתונים, והמכשולים לפי שורה ונתיב
public class LaneTrack : MonoBehaviour
{
    public LaneData Data { get; set; }
    public ShedGoal Shed { get; set; }
    public readonly List<LaneObstacle[]> obstacles = new List<LaneObstacle[]>(); // null = פנוי

    public void RestoreAll()
    {
        foreach (var row in obstacles)
            foreach (var o in row)
                if (o != null) o.Restore();
    }
}
