using System.Collections;
using TMPro;
using UnityEngine;

public class IntroSequence : MonoBehaviour
{
    [SerializeField] RectTransform topLid, bottomLid;
    [SerializeField] TMP_Text yearText;
    [SerializeField] float textSeconds = 2f;

    public float TextSeconds => textSeconds; // מתי העיניים מתחילות להיפתח (המצלמה נסוגה במקביל)

    // תפריט ה-Pause שקוף למחצה: בלי זה השנה מופיעה מאחורי הכפתורים
    void Update()
    {
        if (yearText.enabled == PauseMenu.IsPaused) yearText.enabled = !PauseMenu.IsPaused;
    }

    public void CloseEyes() => SetLids(1f);

    // הטקסט דלוק בסצנה מההתחלה. סרט הפתיחה (שלב 12) מכבה אותו, ו-Play מדליק שוב
    public void HideYear() => yearText.gameObject.SetActive(false);

    // פתיחת לילה: השנה על שחור, ואז העיניים נפתחות
    public IEnumerator Play(string year)
    {
        SetLids(1f);
        yearText.text = year;
        yearText.gameObject.SetActive(true);
        yield return new WaitForSeconds(textSeconds);
        yearText.gameObject.SetActive(false);

        yield return OpenEyes(1f);
    }

    // רק פתיחת העיניים, בלי טקסט. slowdown = 2 מכפיל את כל הזמנים (הסוף, שלב 8)
    public IEnumerator OpenEyes(float slowdown)
    {
        SetLids(1f);
        yield return Lids(1f, 0.6f, 0.4f * slowdown);
        yield return Lids(0.6f, 1f, 0.2f * slowdown);
        yield return Lids(1f, 0f, 0.8f * slowdown);
    }

    // כמה זמן לוקחת OpenEyes
    public static float OpenSeconds(float slowdown) => 1.4f * slowdown;

    IEnumerator Lids(float from, float to, float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            SetLids(Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        SetLids(to);
    }

    // 0 = פקוחות, 1 = עצומות. עצימות קצרות בזמן נהיגה (ליל 7)
    public void SetEyes(float closed) => SetLids(Mathf.Clamp01(closed));

    void SetLids(float closed)
    {
        topLid.localScale = new Vector3(1, closed, 1);
        bottomLid.localScale = new Vector3(1, closed, 1);
    }
}
