using UnityEngine;

// לילה 3: כל מה שהרחוב ושטח הכינוס צריכים, מעבר ל-tileKit של הלילה (שהוא הבסיס: אדמה, חול, אוטובוס)
[CreateAssetMenu(menuName = "Awakening/Enlist Kit")]
public class EnlistKit : ScriptableObject
{
    [Header("Ground and obstacles by zone")]
    public TileKit street;          // אספלט
    public TileKit sidewalk;        // שתי העמודות בצדי הרחוב
    public TileKit gate;            // שורת הקיר שבין הרחוב לבסיס
    public TileKit streetEdge;      // הטבעת סביב: רק קרקע. את השוליים בונה EnlistYard
    public TileKit baseEdge;

    [Header("Soldiers (SoldierPatrol)")]
    public GameObject[] patrols;    // לסירוגין: אחד, זוג
    public GameObject guard;        // SoldierGuard עם Collider

    [Header("Recruits who run ahead (Recruit)")]
    public GameObject[] recruits;

    [Header("Street sides")]
    public GameObject streetFence;  // קטע של 2 מ' לאורך X
    public GameObject[] cars;       // לאורך Z, עם Collider, עד 4.2 מ'
    public GameObject[] streetProps;
    public GameObject[] houses;     // ברוחב 4 מ', החזית ל--Z
    public float houseScale = 1.8f;
    public Material roadLine, streetOutside;

    [Header("Base sides")]
    public GameObject baseFence;    // קטע של 2 מ' לאורך X
    public GameObject[] yardProps;
    public GameObject[] tents;      // גדולים, מחוץ לגדר. הפתח ל-+Z
    public GameObject truck, flag;
    public GameObject[] trees;
    public Material baseOutside;

    [Header("Gate, 1 per opening")]
    public GameObject gatePost;
    public GameObject gateBeam;     // באורך מטר לאורך X, נמתח לרוחב הפתח
    public GameObject gateSign;
}
