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
        ImportClip("Jump", false, true);
        BuildController();
        AssetDatabase.SaveAssets();
        Debug.Log("Stage 11 animations built");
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
        var states = ctrl.layers[0].stateMachine.states.Select(s => s.state).ToArray();
        states.First(s => s.name == "Locomotion").iKOnFeet = true;
        EditorUtility.SetDirty(ctrl);
    }
}
