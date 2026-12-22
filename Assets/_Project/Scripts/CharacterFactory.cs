using UnityEngine;

// מייצר דמות מ-prefab בגובה נתון (מטרים) ומחבר לה אנימציות: הגיבור, הצל, חיילים, אורחים
public static class CharacterFactory
{
    public static GameObject Spawn(GameObject prefab, Transform parent, float height, RuntimeAnimatorController ctrl, out Animator anim)
    {
        var go = Object.Instantiate(prefab, parent);
        go.name = prefab.name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        float h = RendererHeight(go);
        if (h > 0.001f) go.transform.localScale = Vector3.one * (height / h);

        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);

        if (!go.TryGetComponent(out anim)) anim = go.GetComponentInChildren<Animator>();
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return go;
    }

    public static float RendererHeight(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return 0f;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.size.y;
    }
}
