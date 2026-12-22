using UnityEngine;

// ממה בונים מסלול נתיבים (LaneLevelBuilder). כל ה-prefabs עם הבסיס על y = 0 והחזית ל-‎-Z, אל השחקן
[CreateAssetMenu(menuName = "Awakening/Lane Kit")]
public class LaneKit : ScriptableObject
{
    [Header("Road")]
    public Material roadMaterial;
    public Material lineMaterial, sidewalkMaterial, vergeMaterial;
    public float sidewalkWidth = 3f;

    [Header("Obstacles (LaneObstacle)")]
    public LaneObstacle[] low;          // קופצים מעליהם
    public LaneObstacle[] blocked;      // רק עוקפים

    [Header("Roadside")]
    public GameObject[] cover;          // בלוקים גבוהים עם BoxCollider: הצל מציץ מאחוריהם
    public float coverGap = 26f;
    public GameObject fence;            // קטע לאורך Z
    public float fenceLength = 3f;
    public GameObject lamp;
    public float lampGap = 24f;
    public GameObject[] trees;
    public GameObject[] houses;         // החזית אל הכביש
    public float houseGap = 13f, houseScale = 2.2f;

    [Header("Goal")]
    public GameObject goal;             // ShedGoal
    public float goalDistance = 10f;    // מקו הסיום (GoalTrigger) עד הדלת
}
