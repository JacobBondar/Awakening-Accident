using System.Collections.Generic;
using UnityEngine;

// הצל של ליל 6: כשהשחקן ליד הסלון או בתוכו, הוא עומד שם בחושך ומחכה. מתקרבים אליו: הוא נמוג, ומופיע בפינה אחרת.
// בשאר הבית הוא ShadowFigure רגיל שמציץ מעבר למשקופים.
public class HouseShadow : MonoBehaviour
{
    public float fadeNear = 2f, returnFar = 2.6f;   // מטרים מהשחקן
    public float away = 1.6f;                       // שניות שהוא לא נמצא
    public float enterRange = 5f, leaveRange = 6.5f; // מהפתח של הסלון

    static readonly Vector3 Door = new Vector3(5f, 0f, 3.2f);

    ShadowFigure shadow;
    ShadowSkin skin;
    Transform player;
    List<Vector3> spots;
    int spot;
    float alpha, gone;
    bool holding, leaving, final;

    public bool Holding => holding;

    public void Init(ShadowFigure shadow, Transform player, List<Vector3> spots)
    {
        this.shadow = shadow;
        this.player = player;
        this.spots = spots;
        spot = spots.Count - 1; // הראשונה שתיבחר היא 0, ליד החלונות
        shadow.TryGetComponent(out skin);
    }

    // הסוף: עומד ליד הספה, קרוב מתמיד, ולא נמוג
    public void StandBy(Vector3 at)
    {
        final = holding = true;
        leaving = false;
        alpha = 0f;
        Hold(at);
    }

    void Update()
    {
        if (shadow == null || Time.deltaTime <= 0f || final) return;
        float toDoor = Flat(player.position - Door).magnitude;
        var room = HouseLayout.RoomAt(player.position);
        bool living = room != null && room.id == RoomId.Living;
        bool want = living || room != null && room.floor == 0 && toDoor < (holding ? leaveRange : enterRange);

        if (want && !holding)
        {
            holding = true;
            leaving = true;     // נכנס דרך אותו מסלול: קודם "איננו", ואז מופיע בפינה
            gone = away;
            alpha = 0f;
            Hold(spots[spot]);
        }
        else if (!want && holding)
        {
            holding = leaving = false;
            shadow.Release();
        }
        if (!holding) return;

        if (!leaving)
        {
            if (Flat(player.position - shadow.transform.position).magnitude < fadeNear) { leaving = true; gone = 0f; }
            else Hold(shadow.transform.position); // ממשיך לפנות אל השחקן
            return;
        }
        gone += Time.deltaTime;
        if (alpha > 0f || gone < away) return;
        // הפינה הבאה שרחוקה מספיק
        for (int k = 1; k <= spots.Count; k++)
        {
            int i = (spot + k) % spots.Count;
            if (Flat(player.position - spots[i]).magnitude < returnFar) continue;
            spot = i;
            leaving = false;
            Hold(spots[i]);
            return;
        }
    }

    // אחרי ShadowFigure.Update, שמעלה את ה-Alpha בכל פריים שבו הוא Held
    void LateUpdate()
    {
        if (!holding || skin == null) return;
        alpha = Mathf.MoveTowards(alpha, leaving ? 0f : 1f, Time.deltaTime * (leaving ? 2.5f : 1.2f));
        skin.Alpha = alpha;
    }

    void Hold(Vector3 at)
    {
        Vector3 to = Flat(player.position - at);
        shadow.HoldAt(at, to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : shadow.transform.rotation);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
