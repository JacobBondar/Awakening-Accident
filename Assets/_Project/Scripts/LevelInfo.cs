using System.Collections.Generic;
using UnityEngine;

public class LevelInfo : MonoBehaviour
{
    public Transform spawnPoint;
    public List<Vector3> route = new(); // מרכזי המשבצות של המסלול הקצר מההתחלה ליעד, בעולם. בשלב ידני: ריק
}
