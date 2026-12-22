using UnityEngine;

// כל מה שהאולם של לילה 4 בנוי ממנו. Stage11Night4Builder ממלא
[CreateAssetMenu(menuName = "Awakening/Wedding Kit")]
public class WeddingKit : ScriptableObject
{
    [Header("Hall")]
    public Material floor, danceA, danceB, carpet, ceiling;
    public GameObject wall;             // קטע של 2 מ' לאורך X, הפנים אל +Z, עם Collider
    public GameObject door;             // דלתות הכניסה, מאחורי השחקן
    public GameObject column, speaker, plant, chandelier;
    public GameObject table;            // עם ילדים בשם "Seat": מקומות ישיבה, +Z = אל השולחן
    public GameObject bar;              // הראשית על הקיר, הפנים אל +Z. ילדים: "Barman", "ShadowSpot"
    public GameObject stool;

    [Header("Goal and items")]
    public GameObject chuppah;          // עם GoalTrigger והכלה. הפנים אל -Z (אל השחקן)
    public GameObject ring, cake, suit; // Collectible

    [Header("People")]
    public GameObject[] guests;
    public GameObject barman;
    public GameObject waiter;           // Hazard + ServingTray
    public RuntimeAnimatorController idle, clap, dance, sit;
    public float seatDrop;              // מטרים: כמה להוריד מי שיושב, אם הוא מרחף מעל הכיסא
}
