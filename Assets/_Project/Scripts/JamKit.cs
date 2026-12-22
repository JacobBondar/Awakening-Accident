using System;
using UnityEngine;

// כל מה שהרחוב של לילה 5 בנוי ממנו. Stage11Night5Builder ממלא
[CreateAssetMenu(menuName = "Awakening/Jam Kit")]
public class JamKit : ScriptableObject
{
    [Serializable] public class Variants { public GameObject[] prefabs; }

    [Header("Street")]
    public Material road, line, pavement, curb;
    public GameObject[] buildings;      // 10 מ' לאורך X, הפנים אל +Z, הבסיס ב-z = 0
    public GameObject[] signs;          // שלטים זוהרים, על הקיר, הפנים אל +Z
    public GameObject lamp;             // פנס רחוב צמוד לקיר, הפנים אל +Z
    public GameObject[] fences;         // לפי JamFence.kind. לרוחב המדרכה לאורך X
    public GameObject manhole;          // משבצת של HoleTile מ' עם חור עגול
    public GameObject bus, truck;       // סוגרים את הרחוב מאחורי ההתחלה
    public GameObject bikeMark;         // חץ על הכביש, מצביע אל +Z

    [Header("Cars")]
    public Variants[] cars;             // לפי הסדר של JamGenerator.Types. הפנים אל +Z

    [Header("Sushi, police, bikes")]
    public GameObject sushiStand;       // הפנים אל +Z
    public PoliceCar police;
    public GameObject officer, barrier; // barrier: 2 מ' לאורך X
    public JamBike bike;
    public GameObject goal;             // GoalTrigger

    public const float HoleTile = 1.4f;
}
