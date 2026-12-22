using System.Collections;
using UnityEngine;

// נקודת ההרחבה של לילה: איך בונים את השלב, מי זז, מי מחזיק את המצלמה, ומה קורה בפתיחה, במוות ובסוף.
// NightManager תמיד מחזיק Mode אחד, ולכן אין בו תנאים לפי לילה. לילה מיוחד = מחלקה שיורשת מכאן ו-prefab ב-NightProfile.modePrefab.
// כלל: רק זמן מוקטן (deltaTime, WaitForSeconds), וקוראים מקשים רק כש-MoveOn. כך Pause עובד לבד.
public abstract class NightMode : MonoBehaviour
{
    protected NightManager Nm { get; private set; }
    protected NightProfile Night { get; private set; }
    protected LevelInfo Level { get; private set; }

    public virtual void Bind(NightManager nm, NightProfile night)
    {
        Nm = nm;
        Night = night;
    }

    // ---------- שלב ----------

    // ברירת מחדל: tileKit עם LevelGenerator, אחרת levelPrefab. null = נכשל (כבר נרשמה שגיאה)
    public virtual LevelInfo BuildLevel(Transform parent)
    {
        if (Night.tileKit != null)
        {
            for (int k = 0; k < 10; k++)
            {
                int seed = Nm.Seed + k;
                var data = LevelGenerator.Generate(seed, Night.generator, out int attempts);
                if (data == null) { Debug.LogError($"{Night.name}: no valid level for seed {seed}, trying the next one"); continue; }
                Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, path {data.path.Count - 1}");
                return LevelBuilder.Build(data, Night.tileKit, seed, parent);
            }
            return null;
        }
        if (Night.levelPrefab == null) { Debug.LogError($"{Night.name}: no tileKit and no levelPrefab"); return null; }
        if (Instantiate(Night.levelPrefab, parent).TryGetComponent(out LevelInfo level)) return level;
        Debug.LogError($"{Night.name}: levelPrefab has no LevelInfo");
        return null;
    }

    // אחרי שהשחקן הוצב: כאן מוסיפים בקר, רודפים, ממשק
    public virtual void OnLevelReady(LevelInfo level) => Level = level;

    // ---------- קלט ומצלמה. ברירת מחדל: ThirdPersonController ו-ThirdPersonCamera ----------

    public virtual bool MoveOn { get => Nm.Controller.InputEnabled; set => Nm.Controller.InputEnabled = value; }
    public virtual bool LookOn { get => Nm.PlayerCamera.inputEnabled; set => Nm.PlayerCamera.inputEnabled = value; }
    public virtual float Speed => Nm.Controller.CurrentSpeed;
    public virtual bool OwnsCamera => false; // true: ThirdPersonCamera כבויה, וה-Mode מזיז את המצלמה

    // ---------- מהלך הלילה ----------

    public virtual IEnumerator Opening() { yield break; }   // אחרי שהעיניים נפתחו, לפני הקלט
    public virtual void OnStarted() { }                     // הקלט נדלק
    public virtual void OnRespawn() { }                     // אחרי מוות, המסך שחור: לאפס רודפים
    public virtual bool CanComplete => true;                // false = היעד עוד לא עובד
    public virtual void OnGoalBlocked() { }                 // נגעו ביעד מוקדם מדי ("2 מתוך 3")
    public virtual IEnumerator BeforeEnd() { yield break; } // אחרי היעד, לפני שהוא תופס את הראש (דלת נסגרת, ניידת נוסעת)
}
