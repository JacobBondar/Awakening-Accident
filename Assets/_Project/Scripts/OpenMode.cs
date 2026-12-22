using UnityEngine;

// לילה בשטח פתוח: OpenGenerator + OpenLevelBuilder עם ה-tileKit של הלילה
public class OpenMode : NightMode
{
    [SerializeField] protected OpenParams open = new OpenParams();
    [SerializeField] protected OpenRule rule = OpenRule.None;

    public OpenParams Params => open;
    public OpenRule Rule => rule;
    protected OpenData Data { get; private set; }

    public override LevelInfo BuildLevel(Transform parent)
    {
        for (int k = 0; k < 10; k++)
        {
            int seed = Nm.Seed + k;
            Data = OpenGenerator.Generate(seed, open, rule, out int attempts);
            if (Data == null) { Debug.LogError($"{Night.name}: no valid level for seed {seed}, trying the next one"); continue; }
            Debug.Log($"{Night.name}: seed {seed}, {attempts} attempts, path {Data.route.Count - 1}, {Data.pois.Count} points, {Data.holes.Count} holes");
            return Build(Data, seed, parent);
        }
        return null;
    }

    protected virtual LevelInfo Build(OpenData data, int seed, Transform parent) => OpenLevelBuilder.Build(data, Night.tileKit, seed, parent);
}
