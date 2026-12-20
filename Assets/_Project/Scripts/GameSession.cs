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
    static void ResetStatics() => StartNight = 0;

    public static void LoadGame(int night)
    {
        StartNight = Mathf.Max(0, night);
        ResetGlobals();
        SceneManager.LoadScene(GameScene);
    }

    public static void LoadMainMenu()
    {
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
