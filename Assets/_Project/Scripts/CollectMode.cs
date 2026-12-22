using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// לילה שבו היעד עובד רק אחרי שאוספים הכול. מה שנאסף נשמר אחרי מוות; Restart ו-Continue מתחילים מחדש
public abstract class CollectMode : OpenMode
{
    [SerializeField] AudioSource itemSource;    // ריק = שקט

    readonly List<(string id, string label)> items = new();
    readonly HashSet<string> got = new();

    public override bool CanComplete => got.Count >= items.Count;
    public int Collected => got.Count;
    public bool Has(string id) => got.Contains(id);

    // ברירת מחדל: כל ה-Collectible שבשלב, לפי הסדר
    public override void OnLevelReady(LevelInfo level)
    {
        base.OnLevelReady(level);
        items.Clear();
        foreach (var c in level.GetComponentsInChildren<Collectible>()) items.Add((c.id, c.label));
    }

    public override void OnStarted() => ShowItems();

    public void Collect(Collectible c)
    {
        if (!got.Add(c.id)) return;
        if (itemSource != null && c.pickup != null) itemSource.PlayOneShot(c.pickup);
        ShowItems();
        OnCollected(c);
    }

    protected virtual void OnCollected(Collectible c) { }

    protected void ShowItems()
    {
        if (HudUI.Instance != null) HudUI.Instance.Items(items.Select(i => (i.label, got.Contains(i.id))));
    }

    protected string Missing => string.Join(", ", items.Where(i => !got.Contains(i.id)).Select(i => i.label));

    public override void OnGoalBlocked()
    {
        if (HudUI.Instance != null) HudUI.Instance.Subtitle("Still missing: " + Missing, 3f);
    }
}
