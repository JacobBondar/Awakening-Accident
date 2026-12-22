using UnityEngine;

[CreateAssetMenu(menuName = "Awakening/Tile Kit")]
public class TileKit : ScriptableObject
{
    // איך חוסמים משבצת. בכל סגנון ה-Collider מתאים למה שרואים:
    // Solid = המודל ממלא את המשבצת (חדר, שיחים): תיבה בגובה הנראה.
    // ModelMesh = בניין לא מלבני: MeshCollider של המודל עצמו.
    // TreeNiche = עץ עם Collider של גזע בתוך ה-prefab, ושיחים בצדדים. צד אחד פתוח, אז אפשר לגעת בגזע אבל לא לעבור.
    // EdgeBarrier = מחסומים נראים רק לאורך הגבול בין רצפה לחסום.
    public enum BlockStyle { Solid, ModelMesh, TreeNiche, EdgeBarrier }

    public float cellSize = 3f;
    public Material groundMaterial;
    public GameObject[] blockers;   // עצים, שיחים, ספסלים. נבחר אחד אקראי לכל משבצת חסומה
    public BlockStyle blockStyle = BlockStyle.Solid;
    public GameObject[] edgePrefabs; // TreeNiche, EdgeBarrier: קטע באורך משבצת לאורך X, עם BoxCollider משלו
    public GameObject goalPrefab;   // ההורים, או אבא בשער. חייב GoalTrigger ו-Collider מסוג Trigger
    public GameObject hazardPrefab; // חייב Hazard, ‏Collider מסוג Trigger ו-Rigidbody עם Is Kinematic
    public Material pitMaterial;     // דפנות וקרקעית של בור. ריק = groundMaterial
    public Material ceilingMaterial; // ריק = בלי תקרה. מוגדר = תקרה בגובה 3 מ' מעל כל הרשת (מקומות סגורים)

    [Header("Open areas (OpenLevelBuilder)")]
    public GameObject[] borderPrefabs;  // הטבעת מסביב. ריק = blockers
    public GameObject wallPrefab;       // קטע קיר באורך משבצת לאורך X, עם Collider. לשורות קיר (wallRows)
    public GameObject[] decor;          // עשב, פרחים: בלי Collider, מפוזר על הרצפה
    [Range(0f, 6f)] public float decorPerCell = 1f;
}
