using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Esc עוצר את המשחק: זמן (timeScale 0), אודיו (AudioListener.pause), קלט השחקן. לא בזמן הסוף (EndingSequence).
// ב-Resume מחזירים בדיוק את מה שהיה לפני (כולל בזמן הפתיחה: הקלט כבוי, ו-NightManager מדליק אותו כשהפתיחה נגמרת)
public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;          // PauseCanvas, כבוי בהתחלה
    [SerializeField] Button resumeButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button menuButton;
    [SerializeField] EndingSequence ending;

    public static bool IsPaused { get; private set; }

    bool savedMove, savedLook, savedVisible;
    CursorLockMode savedLock;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => IsPaused = false;

    void Awake()
    {
        if (resumeButton) resumeButton.onClick.AddListener(Resume);
        if (restartButton) restartButton.onClick.AddListener(RestartNight);
        if (menuButton) menuButton.onClick.AddListener(MainMenu);
        if (panel) panel.SetActive(false);
        IsPaused = false;
    }

    void Update()
    {
        if (IsPaused) HoldInputOff();

        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (IsPaused) Resume();
        else if (CanPause) Pause();
    }

    bool CanPause => NightManager.Instance != null && !(ending != null && ending.Playing);

    public void Pause()
    {
        if (IsPaused) return;
        var nm = NightManager.Instance;
        savedMove = nm.IsInputOn;
        savedLook = nm.IsLookOn;
        savedLock = Cursor.lockState;
        savedVisible = Cursor.visible;
        nm.SetPlayerInput(false, false);

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (panel) panel.SetActive(true);
        if (EventSystem.current != null && resumeButton)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
    }

    public void Resume()
    {
        if (!IsPaused) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (panel) panel.SetActive(false);
        RestoreGlobals();

        if (NightManager.Instance != null) NightManager.Instance.SetPlayerInput(savedMove, savedLook);
        if (savedMove)
        {
            // OnEnable של הבקר כבר נועל, אבל מוודאים
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            // למשל בזמן הפתיחה: מחזירים את מצב הסמן שהיה. כשהפתיחה נגמרת, OnEnable של הבקר נועל אותו
            Cursor.lockState = savedLock;
            Cursor.visible = savedVisible;
        }
    }

    void RestartNight()
    {
        if (NightManager.Instance == null) return;
        int night = NightManager.Instance.CurrentNight;
        IsPaused = false;
        if (!Application.CanStreamedLevelBeLoaded(GameSession.GameScene))
        { Debug.LogError($"Pause: scene '{GameSession.GameScene}' is not in Build Settings"); return; }
        GameSession.LoadGame(night);
    }

    void MainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(GameSession.MenuScene))
        { Debug.Log($"Pause: '{GameSession.MenuScene}' is not in Build Settings yet (Stage 3)"); return; }
        IsPaused = false;
        GameSession.LoadMainMenu();
    }

    // אם משהו הדליק את הקלט בזמן ה-Pause (למשל F9), זוכרים שהוא אמור להיות דלוק ומכבים שוב
    void HoldInputOff()
    {
        var nm = NightManager.Instance;
        if (nm == null) return;
        if (nm.IsInputOn || nm.IsLookOn)
        {
            savedMove |= nm.IsInputOn;
            savedLook |= nm.IsLookOn;
            nm.SetPlayerInput(false, false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    static void RestoreGlobals()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void OnDisable() { if (IsPaused) RestoreGlobals(); }
    void OnDestroy() { if (IsPaused) RestoreGlobals(); }
}
