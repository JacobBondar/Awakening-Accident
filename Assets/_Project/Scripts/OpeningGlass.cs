using UnityEngine;

// הכוס בבר: כמה נשאר בה. הזמנים הם של הסצנה
public class OpeningGlass : OpeningMotion
{
    public Transform liquid;
    public OpeningScene.Key[] level;    // 1 = מלאה

    public override void Evaluate(float t)
    {
        float k = OpeningScene.At(level, t);
        if (liquid.gameObject.activeSelf != k > 0.02f) liquid.gameObject.SetActive(k > 0.02f);
        liquid.localScale = new Vector3(1f, Mathf.Max(k, 0.02f), 1f);
    }
}
