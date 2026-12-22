using UnityEngine;

[System.Serializable]
public class GeneratorParams
{
    public int width = 9;
    public int height = 7;
    public int hazards = 1;
    [Range(0f, 0.5f)] public float openRate = 0.15f; // שטחים פתוחים ומבוי סתום
    public int holes = 0;                            // בורות ליד המסלול, אף פעם לא עליו
    public int minPathLength = 11;
    public int maxAttempts = 500;
}
