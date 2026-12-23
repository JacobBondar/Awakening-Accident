using System;
using System.Collections;
using UnityEngine;

// בדיקה של ה-exe: "-smoketest <שניות> <קובץ png>". ממשיך לבד מהלילה השמור, מצלם מסך בסוף ויוצא.
// "-openingtest <תיקייה>": לוחץ New Game בתפריט, מצלם את סרט הפתיחה ברגעים קבועים, ויוצא מתוך לילה 1. לא משאיר שמירה אם לא הייתה.
// בלי אחד הפרמטרים האלה הקובץ לא עושה כלום.
public class SmokeTest : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var args = Environment.GetCommandLineArgs();
        int o = Array.IndexOf(args, "-openingtest");
        if (o >= 0 && o + 1 < args.Length)
        {
            Application.runInBackground = true;
            var test = new GameObject(nameof(SmokeTest));
            DontDestroyOnLoad(test);
            test.AddComponent<SmokeTest>().StartCoroutine(RunOpening(args[o + 1]));
            return;
        }
        int i = Array.IndexOf(args, "-smoketest");
        if (i < 0 || i + 2 >= args.Length || !float.TryParse(args[i + 1], out float seconds)) return;
        Application.runInBackground = true;
        var go = new GameObject(nameof(SmokeTest));
        DontDestroyOnLoad(go);
        go.AddComponent<SmokeTest>().StartCoroutine(Run(seconds, args[i + 2]));
    }

    static readonly float[] OpeningShots = { 2.5f, 6f, 9.1f, 12.9f, 20.5f, 25.2f, 28.6f, 31f, 36.6f, 40.5f, 45.9f, 46.4f, 47.2f, 47.45f, 50.3f, 57f };

    static IEnumerator RunOpening(string folder)
    {
        bool hadSave = SaveSystem.HasSave;
        yield return new WaitForSecondsRealtime(3f);
        var button = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        Debug.Log($"OPENINGTEST pressing {button.name}, save {hadSave}");
        UnityEngine.EventSystems.ExecuteEvents.Execute(button, new UnityEngine.EventSystems.BaseEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.submitHandler);
        while (NightManager.Instance == null || NightManager.Instance.Opening == null) yield return null;

        var opening = NightManager.Instance.Opening;
        int shot = 0, frames = 0, scene = 0;
        float began = Time.realtimeSinceStartup, from = began, worst = 0f;
        while (NightManager.Instance.Opening != null)
        {
            frames++;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (opening.SceneIndex != scene)
            {
                Debug.Log($"OPENINGTEST scene {scene + 1}: {frames / (Time.realtimeSinceStartup - from):0} fps, worst frame {worst * 1000f:0} ms");
                scene = opening.SceneIndex; from = Time.realtimeSinceStartup; frames = 0; worst = 0f;
            }
            if (shot < OpeningShots.Length && opening.Clock >= OpeningShots[shot])
                ScreenCapture.CaptureScreenshot($"{folder}/exe_{shot++:00}.png");
            yield return null;
        }
        Debug.Log($"OPENINGTEST opening lasted {Time.realtimeSinceStartup - began:0.0} s, {shot} shots");
        yield return new WaitForSecondsRealtime(1f);
        ScreenCapture.CaptureScreenshot($"{folder}/exe_{shot++:00}.png");
        while (NightManager.Instance.Busy) yield return null;
        yield return new WaitForSecondsRealtime(1f);
        ScreenCapture.CaptureScreenshot($"{folder}/exe_{shot:00}.png");
        Debug.Log($"OPENINGTEST night {NightManager.Instance.CurrentNight + 1} input {NightManager.Instance.IsInputOn} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height}");
        yield return new WaitForSecondsRealtime(1.5f);
        if (!hadSave) SaveSystem.Clear();
        Application.Quit();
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
