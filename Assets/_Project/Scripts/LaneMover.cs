using UnityEngine;
using UnityEngine.InputSystem;

// לילה שרץ על נתיבים. בשביל כלי הבדיקה (Stage11Lanes): אותו שחקן אוטומטי לאופניים ולמכונית
public interface ILaneRun
{
    LaneData Data { get; }
    LaneMover Mover { get; }
    float RowZ(int row);        // איפה השורה עכשיו, במטרים מההתחלה (תנועה זזה, מכשולים לא)
}

// נסיעה קדימה במהירות קבועה עם A/D (או חצים) ו-Space. יושב על ה-Mode ומזיז את ה-CharacterController של השחקן.
// Lanes = קופץ מנתיב לנתיב (אופניים). Free = היגוי רציף עם סחיפה (מכונית).
public class LaneMover : MonoBehaviour
{
    public enum Steering { Lanes, Free }

    public Steering steering = Steering.Lanes;
    public LaneMotion motion = new LaneMotion();
    public float acceleration = 9f, brake = 16f;
    public float drift;                                 // מ'/שנ', רק ב-Free

    public bool InputOn { get; set; }
    public float TargetSpeed { get; set; }              // ה-Mode קובע לפי ההתקדמות
    public float Speed { get; private set; }
    public float Z { get; private set; }                // מטרים מההתחלה
    public float LastZ { get; private set; }            // בפריים הקודם, לבדיקת פגיעות
    public Vector3 Origin { get; private set; }
    public bool Auto => auto;

    public event System.Action<int> Steered;            // הצד
    public event System.Action Bumped;                  // ניסה לצאת מהמסלול

    CharacterController cc;
    float slowFactor = 1f, slowLeft;
    bool auto;
    float autoX, autoZ, autoSpeed;

    // origin = מרכז המסלול בקו ההתחלה. הנסיעה תמיד לכיוון +Z
    public void Init(CharacterController player, Vector3 origin)
    {
        cc = player;
        Origin = origin;
        ResetTo(motion.lanes / 2);
    }

    // אחרי הצבה מחדש בנקודת ההתחלה
    public void ResetTo(int lane)
    {
        motion.Reset(lane);
        Speed = slowLeft = 0f;
        Z = LastZ = 0f;
        auto = false;
    }

    public void SlowFor(float factor, float seconds)
    {
        slowFactor = factor;
        slowLeft = seconds;
        Speed *= factor;
    }

    // בלי קלט: נוסע ל-x, ונעצר ב-z
    public void AutoDrive(float x, float z, float speed)
    {
        auto = true;
        autoX = x; autoZ = z; autoSpeed = speed;
    }

    // נקרא מה-Mode, כדי שהסדר יהיה תמיד: תנועה, פגיעות, רודפים, ואז המצלמה ב-LateUpdate
    public void Tick(float dt)
    {
        if (cc == null || !cc.enabled || dt <= 0f) return;

        slowLeft -= dt;
        float target = InputOn ? TargetSpeed * (slowLeft > 0f ? slowFactor : 1f) : 0f;
        if (auto) target = Mathf.Min(autoSpeed, Mathf.Sqrt(2f * brake * 0.6f * Mathf.Max(0f, autoZ - Z)));
        Speed = Mathf.MoveTowards(Speed, target, (target > Speed ? acceleration : brake) * dt);

        if (auto) motion.StepTo(dt, autoX, 5f);
        else if (steering == Steering.Free) motion.StepFree(dt, InputOn ? Held : 0f, InputOn ? drift : 0f);
        else
        {
            if (InputOn) ReadLanes();
            motion.Step(dt);
        }

        LastZ = Z;
        Z += Speed * dt;
        Vector3 want = Origin + new Vector3(motion.X, motion.Y, Z);
        cc.Move(want - cc.transform.position);
    }

    static float Held
    {
        get
        {
            var kb = Keyboard.current;
            if (kb == null) return 0f;
            float x = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            return x;
        }
    }

    void ReadLanes()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        int dir = 0;
        if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) dir--;
        if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) dir++;
        if (dir != 0)
        {
            if (motion.Steer(dir)) Steered?.Invoke(dir);
            else Bumped?.Invoke();
        }
        if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) motion.Jump();
    }
}
