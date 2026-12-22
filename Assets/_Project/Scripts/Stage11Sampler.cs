#if UNITY_EDITOR
using System;
using UnityEngine;

// כלי בדיקה בלבד (לא נכנס לבילד): קורא ל-Sample בסוף כל פריים, אחרי האנימציה והמצלמה
[DefaultExecutionOrder(20000)]
public class Stage11Sampler : MonoBehaviour
{
    public Action Sample;
    void LateUpdate() => Sample?.Invoke();
}
#endif
