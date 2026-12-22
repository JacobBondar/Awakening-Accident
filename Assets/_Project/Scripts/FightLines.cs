using System;
using UnityEngine;

// שורה אחת מהמריבה. clip ריק = רק טקסט. עם clip השורה נשארת עד שהוא נגמר
[Serializable]
public class FightLine
{
    public string speaker, text;
    public float seconds = 3f;
    public AudioClip clip;

    public FightLine(string speaker, string text, float seconds)
    {
        this.speaker = speaker;
        this.text = text;
        this.seconds = seconds;
    }

    public string Shown => string.IsNullOrEmpty(speaker) ? text : speaker + ": " + text;
}

// כל המריבה של 2023, לפי מה שמצאו. יושב על Mode_House.prefab, ושם גם גוררים את קבצי הקול
[Serializable]
public class FightLines
{
    const string Her = "Her", Him = "Him", Son = "Son";

    public FightLine[] opening =
    {
        new FightLine(Her, "Keep your voice down. He's asleep.", 3f),
        new FightLine(Him, "I'm not shouting.", 2.2f),
    };

    public FightLine[] glove =
    {
        new FightLine(Her, "He waited on that field until they turned off the lights.", 3.6f),
        new FightLine(Him, "I had a meeting. I told you both.", 2.6f),
        new FightLine(Her, "You told him you'd be there. He saved you a seat.", 3.3f),
        new FightLine(Her, "That was his last game. He quit the team.", 3.4f),
    };

    public FightLine[] photo =
    {
        new FightLine(Her, "Do you know when this was taken?", 2.4f),
        new FightLine(Him, "Last summer. At the lake.", 2.2f),
        new FightLine(Her, "Four years ago. It's the last one with you in it.", 3.4f),
        new FightLine(Him, "I work so you can have all of this.", 2.6f),
        new FightLine(Her, "We never asked for all of this. We asked for you.", 3.4f),
    };

    public FightLine[] bottle =
    {
        new FightLine(Her, "I found another one. You said there were none left.", 3.4f),
        new FightLine(Him, "It's one drink. It helps me sleep.", 2.6f),
        new FightLine(Her, "You drove him home after one drink.", 2.8f),
        new FightLine(Him, "Nothing happened.", 2f),
        new FightLine(Her, "Not yet.", 2f),
    };

    // אחרי הזיכרון השלישי, באיזה סדר שלא מצאו אותם
    public FightLine[] last =
    {
        new FightLine(Her, "I can't do this anymore. I want a divorce.", 3.8f),
        new FightLine(Him, "Not tonight. Please.", 2.8f),
        new FightLine(Her, "It's never tonight.", 2.8f),
        new FightLine(Her, "Sleep on the couch.", 3f),
    };

    // כשהבית שקט זמן מה, אחת בכל פעם
    public FightLine[] quiet =
    {
        new FightLine(Her, "Your dinner is still in the oven.", 2.8f),
        new FightLine(Him, "I was going to call.", 2.4f),
        new FightLine(Her, "I don't even know when you come home.", 3f),
        new FightLine(Him, "I'm here now.", 2.2f),
        new FightLine(Her, "Are you?", 2f),
    };

    public FightLine[] sonDoor = { new FightLine("", "His light is still on. He heard everything.", 3.6f) };

    public FightLine[] sonRoom = { new FightLine(Son, "I wasn't asleep.", 2.6f), new FightLine(Him, "I know.", 2f) };

    public FightLine[] For(string memory) => memory == "glove" ? glove : memory == "photo" ? photo : bottle;
}
