using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// שלב 11: ייבוא מחדש של קליפי Mixamo ועדכון PlayerLocomotion במקום (בלי למחוק, כדי לא לשבור הפניות).
// הקליפים הורדו בלי Skin, ולכן Unity לקח פוזה מתוך האנימציה בתור T-pose. כאן מעתיקים את ה-Avatar של Kid_Timmy (אותו שלד).
// כלל לקליפ חדש: להוריד עבור Timmy, בלי Skin, ולייבא דרך ImportClip.
public static class Stage11AnimBuilder
{
    const string Root = "Assets/_Project";
    const string AnimDir = Root + "/Art/Mixamo/Anim";
    const string KidPath = Root + "/Art/Mixamo/Characters/Kid_Timmy.fbx";
    public const string ControllerPath = Root + "/Animation/PlayerLocomotion.controller";

    [MenuItem("AwakeningAccident/Stage 11/Build Animations")]
    public static void Build()
    {
        ImportClip("Idle", true, true);
        ImportClip("Walking", true, true);
        ImportClip("Running", true, true);
        ImportClip("SittingIdle", true, true);
        // הקליפ המלא (0-78) כולל הכנה והתאוששות. לוקחים רק את האוויר: ניתוק בפריים 24, נחיתה ב-40 (נמדד ב-Stage11Checks.JumpClip).
        // bakeY = false: העלייה מגיעה מהפיזיקה, לא מהקליפ
        ImportClip("Jump", false, false, 24f, 40f);
        BuildController();
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 animations built");
    }

    // קליפים של שלב 11, אותו שלד (Timmy) ובלי Skin
    [MenuItem("AwakeningAccident/Stage 11/Import Phase B-C Clips")]
    public static void ImportNew()
    {
        foreach (var loop in new[] { "Crawling", "Driving", "Drinking", "Dancing", "Clapping" }) ImportClip(loop, true, true);
        foreach (var once in new[] { "Agony", "FallingDown", "Salute" }) ImportClip(once, false, true);
        Debug.Log("Stage 11 new clips imported");
    }

    public static AnimationClip ImportClip(string file, bool loop, bool bakeY, float first = -1f, float last = -1f)
    {
        string path = $"{AnimDir}/{file}.fbx";
        var avatar = AssetDatabase.LoadAllAssetsAtPath(KidPath).OfType<Avatar>().First();
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        imp.sourceAvatar = avatar;
        imp.importAnimation = true;
        var clips = imp.clipAnimations;                      // שומר על השם ועל ה-internalID, כדי שההפניות יישארו
        if (clips.Length == 0) clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = loop;
            c.lockRootRotation = true;
            c.lockRootHeightY = bakeY;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.heightFromFeet = false;
            c.keepOriginalPositionXZ = true;
            if (first >= 0f) c.firstFrame = first;
            if (last >= 0f) c.lastFrame = last;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
        return Clip(file);
    }

    public static AnimationClip Clip(string file) =>
        AssetDatabase.LoadAllAssetsAtPath($"{AnimDir}/{file}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

    static void BuildController()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Param(ctrl, "Airborne", AnimatorControllerParameterType.Bool);
        Param(ctrl, "JumpTime", AnimatorControllerParameterType.Float);

        var sm = ctrl.layers[0].stateMachine;
        var states = sm.states.Select(s => s.state).ToArray();
        var loco = states.First(s => s.name == "Locomotion");
        var jump = states.First(s => s.name == "Jump");
        loco.iKOnFeet = true;

        jump.iKOnFeet = true;
        jump.timeParameterActive = true;
        jump.timeParameter = "JumpTime";

        foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
        foreach (var t in jump.transitions) jump.RemoveTransition(t);
        foreach (var t in loco.transitions.Where(t => t.destinationState == jump).ToArray()) loco.RemoveTransition(t);
        var up = loco.AddTransition(jump);
        up.AddCondition(AnimatorConditionMode.If, 0, "Airborne");
        up.AddCondition(AnimatorConditionMode.IfNot, 0, "Riding");
        up.hasExitTime = false; up.hasFixedDuration = true; up.duration = 0.05f;
        var down = jump.AddTransition(loco);
        down.AddCondition(AnimatorConditionMode.IfNot, 0, "Airborne");
        down.hasExitTime = false; down.hasFixedDuration = true; down.duration = 0.12f;
        down.interruptionSource = TransitionInterruptionSource.Destination; // קפיצה מיד אחרי נחיתה לא מחכה לסוף המעבר

        foreach (var p in ctrl.parameters.Where(p => p.name == "Jump").ToArray()) ctrl.RemoveParameter(p);
        EditorUtility.SetDirty(ctrl);
    }

    static void Param(AnimatorController ctrl, string name, AnimatorControllerParameterType type)
    {
        if (ctrl.parameters.All(p => p.name != name)) ctrl.AddParameter(name, type);
    }
}
