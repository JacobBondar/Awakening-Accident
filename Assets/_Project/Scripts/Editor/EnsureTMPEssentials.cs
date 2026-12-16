using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// (v2) מייבא את TMP Essential Resources פעם אחת, אם עוד לא יובאו (בלי זה הטקסט "1977" לא מוצג)
static class EnsureTMPEssentials
{
    [InitializeOnLoadMethod]
    static void Check()
    {
        EditorApplication.delayCall += () =>
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("TMPro.TMP_PackageResourceImporter"))
                .FirstOrDefault(t => t != null);
            var m = type?.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static);
            if (m == null) { Debug.LogWarning("Import TMP Essentials manually: Window > TextMeshPro > Import TMP Essential Resources"); return; }
            m.Invoke(null, new object[] { true, false, false });
            Debug.Log("TMP Essential Resources imported.");
        };
    }
}
