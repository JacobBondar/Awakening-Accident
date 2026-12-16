using UnityEngine;

[CreateAssetMenu(menuName = "Awakening/Tile Kit")]
public class TileKit : ScriptableObject
{
    public float cellSize = 3f;
    public Material groundMaterial;
    public GameObject[] blockers;   // עצים, שיחים, ספסלים. נבחר אחד אקראי לכל משבצת חסומה
    public GameObject goalPrefab;   // ההורים, או אבא בשער. חייב GoalTrigger ו-Collider מסוג Trigger
    public GameObject hazardPrefab; // חייב Hazard, ‏Collider מסוג Trigger ו-Rigidbody עם Is Kinematic
    public Material ceilingMaterial; // ריק = בלי תקרה. מוגדר = תקרה בגובה 3 מ' מעל כל הרשת (מקומות סגורים)
}
