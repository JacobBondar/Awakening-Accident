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
    public virtual bool NoDeath => Night.noDeath;

    // מה רואים ברגע המוות, לפני שהמסך מחשיך (הקלט כבר כבוי, הכבידה עובדת).
    // ברירת מחדל: נופל אחורה. על אופניים: נופלים יחד עם האופניים. בור: הכבידה מפילה, והמצלמה מסתכלת מלמעלה
    public virtual IEnumerator DeathPose(DeathCause cause)
    {
        if (cause == DeathCause.Hole)
        {
            Nm.PlayerCamera.watchOnly = true;
            yield return new WaitForSeconds(0.45f);
            yield break;
        }
        var anim = Nm.Controller.Animator;
        if (Nm.Riding || anim == null || !anim.HasState(0, NightManager.DeathState))
        {
            yield return Nm.TipOver(80f, 0.6f);
            yield return new WaitForSeconds(0.25f);
            yield break;
        }
        anim.CrossFadeInFixedTime(NightManager.DeathState, 0.1f, 0, 0.15f);
        yield return new WaitForSeconds(0.85f);
    }

    public virtual void OnRespawn() { }                     // אחרי מוות, המסך שחור: לאפס רודפים
    public virtual bool CanComplete => true;                // false = היעד עוד לא עובד
    public virtual void OnGoalBlocked() { }                 // נגעו ביעד מוקדם מדי ("2 מתוך 3")
    public virtual IEnumerator BeforeEnd() { yield break; } // אחרי היעד, לפני שהוא תופס את הראש (דלת נסגרת, ניידת נוסעת)

    // תופס את הראש בכאב. רץ במקביל להבזק הלבן ולא מעכב אותו
    public virtual IEnumerator EndPose()
    {
        var anim = Nm.Controller.Animator;
        if (anim == null) yield break;
        if (Nm.Riding || !anim.HasState(0, NightManager.AgonyState))
        {
            if (anim.TryGetComponent(out HeroIK ik)) ik.GrabHead(0.35f);
            yield break;
        }
        // הקליפ מתחיל כשהידיים כבר על הראש, ואז הגוף מתכופף
        anim.CrossFadeInFixedTime(NightManager.AgonyState, 0.2f, 0, 1.35f);
    }
}
