using System;
using System.Collections;
using UnityEngine;

// בדיקה של ה-exe: "-smoketest <שניות> <קובץ png>". ממשיך לבד מהלילה השמור, מצלם מסך בסוף ויוצא.
// בלי הפרמטר הזה הקובץ לא עושה כלום.
public class SmokeTest : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-smoketest");
        if (i < 0 || i + 2 >= args.Length || !float.TryParse(args[i + 1], out float seconds)) return;
        Application.runInBackground = true;
        var go = new GameObject(nameof(SmokeTest));
        DontDestroyOnLoad(go);
        go.AddComponent<SmokeTest>().StartCoroutine(Run(seconds, args[i + 2]));
    }

    static IEnumerator Run(float seconds, string png)
    {
        yield return new WaitForSecondsRealtime(3f);
        if (SaveSystem.HasSave) GameSession.LoadGame(SaveSystem.SavedNight);
        yield return new WaitForSecondsRealtime(seconds);
        var nm = NightManager.Instance;
        Debug.Log($"SMOKETEST night {(nm ? nm.CurrentNight + 1 : 0)} mode {(nm && nm.Mode ? nm.Mode.GetType().Name : "-")} level {(nm && nm.Level)} busy {(nm && nm.Busy)} fps {1f / Time.smoothDeltaTime:0} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height}");
        ScreenCapture.CaptureScreenshot(png);
        yield return new WaitForSecondsRealtime(1.5f);
        Application.Quit();
    }
}
