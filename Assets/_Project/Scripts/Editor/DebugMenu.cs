using UnityEditor;
using UnityEngine;

// כלי בדיקה בעורך בלבד (התיקייה Editor לא נכנסת לבילד)
static class DebugMenu
{
    [MenuItem("AwakeningAccident/Debug: Complete Current Night _F9")] // F9
    static void CompleteNight() => NightManager.Instance.CompleteNight();

    [MenuItem("AwakeningAccident/Debug: Complete Current Night _F9", true)]
    static bool CanComplete() => EditorApplication.isPlaying && NightManager.Instance != null;

    // מציב את השחקן על הסכנה הראשונה, כדי לבדוק Respawn
    [MenuItem("AwakeningAccident/Debug: Teleport To Hazard", false, 1010)]
    static void ToHazard()
    {
        var h = Object.FindFirstObjectByType<Hazard>();
        if (h != null) Teleport(h.transform.position);
    }

    // מציב את השחקן בתוך ה-Trigger של היעד, כדי לבדוק את GoalTrigger
    [MenuItem("AwakeningAccident/Debug: Teleport Into Goal", false, 1011)]
    static void ToGoal()
    {
        var g = Object.FindFirstObjectByType<GoalTrigger>();
        if (g != null) { Teleport(g.transform.position); return; }
        // ליל 7 (בנוי ביד) אין יעד: נכנסים ל-Trigger של התאונה
        var a = Object.FindFirstObjectByType<AccidentSequence>();
        if (a != null && a.TryGetComponent(out BoxCollider box))
        {
            Vector3 p = a.transform.TransformPoint(box.center);
            p.y = a.transform.position.y;
            Teleport(p);
        }
    }

    // מציב את השחקן 2 מטר מהצל, כדי לבדוק שהוא נעלם כשמתקרבים
    [MenuItem("AwakeningAccident/Debug: Teleport Near Shadow", false, 1012)]
    static void ToShadow()
    {
        var s = Object.FindFirstObjectByType<ShadowFigure>();
        var player = GameObject.FindWithTag("Player");
        if (s == null || player == null) return;
        Vector3 dir = player.transform.position - s.transform.position; dir.y = 0f;
        Teleport(s.transform.position + dir.normalized * 2f);
    }

    // מציב את השחקן בקצה המסלול הרחוק מהסכנה, ומפנה אותו ואת המצלמה אליה, כדי לראות אותה הולכת ופונה לכיוון התנועה
    [MenuItem("AwakeningAccident/Debug: Face Approaching Hazard", false, 1013)]
    static void FaceHazard()
    {
        var h = Object.FindFirstObjectByType<Hazard>();
        var player = GameObject.FindWithTag("Player");
        if (h == null || player == null) return;
        // הקצה הרחוק מהסכנה: יש זמן לראות אותה לפני שהיא מגיעה
        Vector3 end = Vector3.Distance(h.transform.position, h.a) > Vector3.Distance(h.transform.position, h.b) ? h.a : h.b;
        var anim = h.GetComponentInChildren<Animator>();
        if (anim != null)
            Debug.Log($"Hazard {h.name}: controller {(anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "none")}, " +
                      $"avatar {(anim.avatar ? anim.avatar.name : "none")} valid {(anim.avatar && anim.avatar.isValid)} human {anim.isHuman}, " +
                      $"speed {anim.speed}, enabled {anim.enabled}");
        Vector3 look = h.transform.position - end; look.y = 0f;
        Teleport(end);
        if (look.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.LookRotation(look);
        var cam = Object.FindFirstObjectByType<ThirdPersonCamera>();
        if (cam != null) cam.SnapBehind(player.transform);
    }

    // מצב כל ה-AudioSources של MusicPlayer וה-Footsteps ב-Console (אי אפשר לשמוע בבדיקה אוטומטית)
    [MenuItem("AwakeningAccident/Debug: Log Audio State", false, 1014)]
    static void LogAudio()
    {
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.LogState("debug");
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            Debug.Log($"AudioSource {s.gameObject.name}: clip {(s.clip ? s.clip.name : "none")}, playing {s.isPlaying}, vol {s.volume:0.###}, mute {s.mute}");
    }

    // קופץ ישר לסוף (שלב 8), בלי לעבור את 7 הלילות
    [MenuItem("AwakeningAccident/Debug: Play Ending", false, 1015)]
    static void PlayEnding()
    {
        var e = Object.FindFirstObjectByType<EndingSequence>();
        if (e != null && !e.Playing) e.StartCoroutine(e.Play());
    }

    [MenuItem("AwakeningAccident/Debug: Play Ending", true)]
    [MenuItem("AwakeningAccident/Debug: Log Audio State", true)]
    [MenuItem("AwakeningAccident/Debug: Face Approaching Hazard", true)]
    [MenuItem("AwakeningAccident/Debug: Teleport To Hazard", true)]
    [MenuItem("AwakeningAccident/Debug: Teleport Near Shadow", true)]
    [MenuItem("AwakeningAccident/Debug: Teleport Into Goal", true)]
    static bool CanTeleport() => EditorApplication.isPlaying && NightManager.Instance != null;

    // סרט הפתיחה (שלב 12) ואחריו לילה 1. עובד גם מחוץ ל-Play: פותח את Game.unity ומריץ
    [MenuItem("AwakeningAccident/Debug: Play Opening", false, 1016)]
    static void PlayOpening()
    {
        if (EditorApplication.isPlaying) { GameSession.LoadGame(0, true); return; }
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity");
        SessionState.SetBool(GameSession.DebugOpeningKey, true);
        EditorApplication.isPlaying = true;
    }

    // מצב השמירה (PlayerPrefs). עובד גם מחוץ ל-Play
    [MenuItem("AwakeningAccident/Debug: Log Save", false, 1016)]
    static void LogSave()
    {
        if (SaveSystem.HasSave) Debug.Log($"[Save] Saved night {SaveSystem.SavedNight} ({SaveSystem.SavedYear})");
        else Debug.Log("[Save] No save");
    }

    [MenuItem("AwakeningAccident/Debug: Clear Save", false, 1017)]
    static void ClearSave()
    {
        SaveSystem.Clear();
        Debug.Log("[Save] Cleared");
    }

    static void Teleport(Vector3 pos)
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null || !player.TryGetComponent(out CharacterController cc)) return;
        cc.enabled = false; // CharacterController דורס שינויי מיקום כשהוא פעיל
        player.transform.position = pos;
        cc.enabled = true;
    }
}
