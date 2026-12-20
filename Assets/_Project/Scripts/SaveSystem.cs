using UnityEngine;

// שמירה פשוטה ב-PlayerPrefs: הלילה האחרון שהתחיל (אינדקס + שנה לתצוגה בתפריט)
public static class SaveSystem
{
    const string NightKey = "AA_LastNight";
    const string YearKey = "AA_LastYear";

    public static bool HasSave => PlayerPrefs.HasKey(NightKey);
    public static int SavedNight => PlayerPrefs.GetInt(NightKey, 0);
    public static string SavedYear => PlayerPrefs.GetString(YearKey, "");

    public static void Save(int nightIndex, string yearLabel)
    {
        PlayerPrefs.SetInt(NightKey, nightIndex);
        PlayerPrefs.SetString(YearKey, yearLabel ?? "");
        PlayerPrefs.Save();
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(NightKey);
        PlayerPrefs.DeleteKey(YearKey);
        PlayerPrefs.Save();
    }
}
