using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// שורת מטרה, רשימת פריטים וכתוביות. מתחת לעפעפיים, לסוף ול-Pause. LoadNight מנקה.
public class HudUI : MonoBehaviour
{
    public static HudUI Instance { get; private set; }

    [SerializeField] TMP_Text objective, items, subtitle;

    const float FadeSeconds = 0.6f;
    float objectiveLeft, subtitleLeft;

    void Awake() { Instance = this; Clear(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Objective(string text, float seconds = 6f)
    {
        objective.text = text;
        objectiveLeft = seconds;
    }

    // seconds של כתובית חדשה מחליף את הקודמת
    public void Subtitle(string text, float seconds = 3f)
    {
        subtitle.text = text;
        subtitleLeft = seconds;
    }

    public void Items(IEnumerable<(string label, bool done)> list)
    {
        var sb = new StringBuilder();
        int all = 0, got = 0;
        foreach (var (label, done) in list)
        {
            all++;
            if (done) got++;
            string name = char.ToUpper(label[0]) + label.Substring(1);
            sb.AppendLine(done ? $"<color=#9FD88A><b>[x]</b> <s>{name}</s></color>" : $"<color=#FFD98A><b>[  ]</b></color> {name}");
        }
        if (all > 0) sb.Insert(0, $"<b>Collected {got} / {all}</b>\n");
        items.text = sb.ToString();
    }

    public void Clear()
    {
        objective.text = subtitle.text = items.text = "";
        objectiveLeft = subtitleLeft = 0f;
        objective.alpha = subtitle.alpha = 0f;
    }

    void Update()
    {
        Fade(objective, ref objectiveLeft);
        Fade(subtitle, ref subtitleLeft);
    }

    static void Fade(TMP_Text t, ref float left)
    {
        left -= Time.deltaTime;
        t.alpha = Mathf.MoveTowards(t.alpha, left > 0f ? 1f : 0f, Time.deltaTime / FadeSeconds);
    }
}
