using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// התפריט הראשי (MainMenu.unity): משחק חדש, המשך מהלילה השמור, יציאה. אין טיפול ב-Esc
public class MainMenu : MonoBehaviour
{
    [SerializeField] Button newGameButton;
    [SerializeField] Button continueButton;
    [SerializeField] Button quitButton;
    [SerializeField] TMP_Text continueLabel;

    void Awake()
    {
        if (newGameButton) newGameButton.onClick.AddListener(NewGame);
        if (continueButton) continueButton.onClick.AddListener(Continue);
        if (quitButton) quitButton.onClick.AddListener(GameSession.Quit);
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        bool hasSave = SaveSystem.HasSave;
        if (continueButton) continueButton.interactable = hasSave;
        if (!hasSave) SkipContinueInNavigation();
        if (continueLabel)
        {
            // שורה שנייה קטנה ועמומה עם השנה של הלילה השמור
            continueLabel.text = hasSave && !string.IsNullOrEmpty(SaveSystem.SavedYear)
                ? $"Continue\n<size=55%><alpha=#80>{SaveSystem.SavedYear}</size>"
                : "Continue";
        }

        // בחירה ראשונה בשביל ניווט במקלדת
        var first = newGameButton != null && newGameButton.interactable ? newGameButton
                  : continueButton != null && continueButton.interactable ? continueButton : quitButton;
        if (EventSystem.current != null && first != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    // ניווט Explicit עובר גם לכפתור אפור, לכן בלי שמירה מחברים את New Game ו-Quit ישירות
    void SkipContinueInNavigation()
    {
        if (!newGameButton || !quitButton) return;
        var n = newGameButton.navigation;
        n.selectOnUp = quitButton; n.selectOnDown = quitButton;
        newGameButton.navigation = n;
        n = quitButton.navigation;
        n.selectOnUp = newGameButton; n.selectOnDown = newGameButton;
        quitButton.navigation = n;
    }

    void NewGame()
    {
        SaveSystem.Clear();
        GameSession.LoadGame(0, true);   // עם סרט הפתיחה
    }

    void Continue()
    {
        if (!SaveSystem.HasSave) return;
        GameSession.LoadGame(SaveSystem.SavedNight);
    }
}
