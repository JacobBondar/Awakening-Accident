using UnityEngine;
using UnityEngine.SceneManagement;

// מעבר בין סצנות: איזה לילה לטעון ב-Game, חזרה לתפריט ויציאה
public static class GameSession
{
    public const string GameScene = "Game";
    public const string MenuScene = "MainMenu";

    public static int StartNight { get; private set; }

    // איפוס גם כש-Domain Reload כבוי ב-Enter Play Mode
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        StartNight = 0;
        opening = false;
#if UNITY_EDITOR
        opening = UnityEditor.SessionState.GetBool(DebugOpeningKey, false); // Debug: Play Opening
        UnityEditor.SessionState.EraseBool(DebugOpeningKey);
#endif
    }

#if UNITY_EDITOR
    public const string DebugOpeningKey = "AA.PlayOpening";
#endif

    static bool opening;

    // סרט הפתיחה, פעם אחת: רק הטעינה שביקשה אותו. Continue ו-Restart Night מגיעים בלי
    public static bool TakeOpening()
    {
        bool play = opening;
        opening = false;
        return play;
    }

    public static void LoadGame(int night, bool playOpening = false)
    {
        StartNight = Mathf.Max(0, night);
        opening = playOpening;
        ResetGlobals();
        SceneManager.LoadScene(GameScene);
    }

    public static void LoadMainMenu()
    {
        opening = false;
        ResetGlobals();
        SceneManager.LoadScene(MenuScene);
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Pause עוצר זמן ואודיו: מחזירים לפני כל טעינת סצנה
    static void ResetGlobals()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
