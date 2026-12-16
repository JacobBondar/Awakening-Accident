using UnityEditor;
using UnityEngine;

public static class GeneratorStats
{
    [MenuItem("Awakening/Run Generator Stats")]
    static void Run()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:NightProfile"))
        {
            var night = AssetDatabase.LoadAssetAtPath<NightProfile>(AssetDatabase.GUIDToAssetPath(guid));
            int ok = 0, totalAttempts = 0, maxAttempts = 0, totalLen = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                var lvl = LevelGenerator.Generate(seed, night.generator, out int att);
                if (lvl == null) continue;
                ok++;
                totalAttempts += att;
                maxAttempts = Mathf.Max(maxAttempts, att);
                totalLen += lvl.path.Count - 1;
            }
            float n = Mathf.Max(ok, 1);
            Debug.Log($"{night.name}: valid {ok}/1000 | attempts avg {totalAttempts / n:F1}, " +
                      $"max {maxAttempts} | path avg {totalLen / n:F1}");
        }
    }
}
