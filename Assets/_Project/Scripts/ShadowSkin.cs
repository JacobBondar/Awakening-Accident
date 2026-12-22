using System.Collections.Generic;
using UnityEngine;

// המראה של הצל: מחליף את כל החומרים של דמות לעותקים כהים של ShadowSelf, לפי Clarity (0 מטושטש, 1 פנים חדות).
// Alpha = הופעה והיעלמות. ב-0 הדמות לא מצוירת בכלל.
public class ShadowSkin : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), BaseMapId = Shader.PropertyToID("_BaseMap"),
        CutoffId = Shader.PropertyToID("_Cutoff"), ClarityId = Shader.PropertyToID("_Clarity"),
        ColorMaskId = Shader.PropertyToID("_ColorMask"), ZWriteId = Shader.PropertyToID("_ZWrite"),
        ShellId = Shader.PropertyToID("_Shell"), StencilCompId = Shader.PropertyToID("_StencilComp"), StencilPassId = Shader.PropertyToID("_StencilPass");

    static readonly float[] Shells = { 0.012f, 0.026f, 0.042f, 0.06f }; // מטרים, בטשטוש מלא

    readonly List<Material> mats = new List<Material>();
    Renderer[] renderers;
    float alpha = 1f;

    public void Dress(Material shadow, float clarity)
    {
        renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            var src = r.sharedMaterial;
            var color = new Material(shadow) { renderQueue = 3001 };
            float puff = 1f; // שיער עשוי כרטיסים: ניפוח מלא הופך אותו לכדור
            if (src != null && src.HasProperty(BaseMapId))
            {
                color.SetTexture(BaseMapId, src.GetTexture(BaseMapId));
                bool clip = src.HasProperty(CutoffId) && src.IsKeywordEnabled("_ALPHATEST_ON");
                color.SetFloat(CutoffId, clip ? src.GetFloat(CutoffId) : 0f);
                if (clip) puff = 0.25f;
            }
            color.SetFloat(ClarityId, clarity);
            var depth = new Material(color) { renderQueue = 3000 }; // עומק בלבד, לפני הצבע
            depth.SetFloat(ColorMaskId, 0f);
            depth.SetFloat(ZWriteId, 1f);
            depth.SetFloat(StencilPassId, (float)UnityEngine.Rendering.StencilOp.Replace);
            var all = new List<Material> { depth, color };          // המודלים של Mixamo: Submesh אחד לכל Renderer
            for (int i = 0; i < Shells.Length && clarity < 0.95f; i++)
            {
                var shell = new Material(color) { renderQueue = 3002 };
                shell.SetFloat(ShellId, Shells[i] * (1f - clarity) * puff);
                shell.SetFloat(StencilCompId, (float)UnityEngine.Rendering.CompareFunction.NotEqual);
                all.Add(shell);
            }
            r.sharedMaterials = all.ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            mats.AddRange(all);
        }
        Alpha = alpha;
    }

    public float Alpha
    {
        get => alpha;
        set
        {
            alpha = Mathf.Clamp01(value);
            foreach (var m in mats) m.SetColor(BaseColorId, new Color(0f, 0f, 0f, alpha));
            if (renderers != null) foreach (var r in renderers) if (r) r.enabled = alpha > 0.003f;
        }
    }

    void OnDestroy()
    {
        foreach (var m in mats) if (m) Destroy(m); // נוצרו בזמן ריצה
    }
}
