using UnityEngine;
using UnityEngine.Rendering;

[CreateAssetMenu(menuName = "Awakening/Night Profile")]
public class NightProfile : ScriptableObject
{
    public string yearLabel = "1977";
    public VolumeProfile volumeProfile;
    public NightMode modePrefab;            // ריק = WalkMode
    public string objective;                // שורת מטרה בתחילת הלילה. ריק = בלי

    [Header("Atmosphere")]
    public Color fogColor = new Color(0.2f, 0.15f, 0.1f);
    [Range(0f, 0.2f)] public float fogDensity = 0.05f;
    public Color lightColor = new Color(1f, 0.85f, 0.65f);
    public float lightIntensity = 0.6f;
    public Color ambient = new Color(0f, 0f, 0f, 0f); // אור סביבה אחיד. Alpha 0 = נשאר של הסצנה

    [Header("Rules")]
    public bool noDeath;                    // לילה שקט: אין מוות. נפילה מהשלב רק מחזירה להתחלה

    [Header("Player")]
    public float eyeHeight = 1.4f;      // לא בשימוש מאז שלב 4 (גוף שלישי). נשאר כדי לא לשבור נכסים קיימים
    public float moveSpeed = 4f;
    public float sprintSpeed = 6f;
    public float speedChangeRate = 10f; // נמוך = תאוצה איטית, תחושת תנופה
    public float rotationSpeed = 1f;    // נמוך = סיבוב איטי, כמו כידון
    public float jumpHeight = 1.2f;     // 0 = אין קפיצה

    [Header("Character")]
    public GameObject characterPrefab;      // מודל עם Animator ו-Avatar מסוג Humanoid
    public float characterHeight = 1.8f;    // מטרים. קובע סקייל וגובה CharacterController
    public Material shirtMaterial;          // ריק = החולצה של ה-prefab. מוחלף על Renderer ששמו מכיל Shirt
    public GameObject vehiclePrefab;        // ריק = הולך ברגל. מוגדר = הדמות יושבת עליו (Riding)

    [Header("Camera")]
    public float cameraDistance = 3.5f;
    public float shoulderOffset = 0.5f;
    public float fieldOfView = 60f;

    [Header("Shadow")]
    public float shadowDistance = 20f;      // מטרים מהשחקן: כמה רחוק הוא מעדיף להציץ. 0 = בלי צל
    [Range(0f, 1f)] public float shadowClarity = 0.5f; // 0 = כתם מטושטש, 1 = פנים חדות

    [Header("Audio")]
    public AudioClip music;                 // ריק = שקט, בלי שגיאה
    public AudioClip ambience;

    [Header("Level (replaced by the PCG generator in phase 3)")]
    public GameObject levelPrefab;

    [Header("PCG")]
    public int seed = 42;
    public GeneratorParams generator = new GeneratorParams();
    public TileKit tileKit; // ריק = משתמשים ב-levelPrefab
}
