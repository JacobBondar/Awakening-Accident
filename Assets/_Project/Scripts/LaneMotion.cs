using System;
using UnityEngine;

// התנועה לרוחב והקפיצה, בלי Unity: אותו חישוב במשחק ובבדיקות. X = 0 באמצע המסלול
[Serializable]
public class LaneMotion
{
    public int lanes = 3;
    public float laneWidth = 2.3f;
    public float laneChange = 0.28f;    // שניות לנתיב אחד. חייב להתאים ל-LaneParams
    public float jumpHeight = 1f;
    public float airTime = 0.62f;
    public float steerSpeed = 5f;       // היגוי חופשי (מכונית)

    const float JumpBuffer = 0.15f;     // לחיצה מעט לפני הנחיתה נחשבת

    public int Lane { get; private set; }
    public float X { get; private set; }
    public float VelX { get; private set; }
    public float Y { get; private set; }
    public float VelY { get; private set; }
    public bool Airborne { get; private set; }

    float fromX, fromV, time, duration;
    float air, jumpPressed = 99f;

    public float LaneX(int lane) => (lane - (lanes - 1) * 0.5f) * laneWidth;
    public float HalfWidth => (lanes - 1) * 0.5f * laneWidth;

    public void Reset(int lane)
    {
        Lane = lane;
        X = fromX = LaneX(lane);
        VelX = fromV = VelY = Y = 0f;
        time = duration = air = 0f;
        jumpPressed = 99f;
        Airborne = false;
    }

    // false = כבר בקצה
    public bool Steer(int dir)
    {
        int to = Mathf.Clamp(Lane + dir, 0, lanes - 1);
        if (to == Lane) return false;
        Lane = to;
        fromX = X;
        fromV = VelX;
        time = 0f;
        duration = laneChange * Mathf.Clamp(Mathf.Abs(LaneX(to) - X) / laneWidth, 0.6f, lanes);
        return true;
    }

    public void Jump() => jumpPressed = 0f;

    // עקומת Hermite מהמקום והמהירות הנוכחיים אל אמצע הנתיב: גם לחיצה באמצע מעבר נשארת חלקה
    public void Step(float dt)
    {
        if (time < duration)
        {
            time = Mathf.Min(time + dt, duration);
            float s = time / duration, to = LaneX(Lane), s2 = s * s, s3 = s2 * s;
            X = (2f * s3 - 3f * s2 + 1f) * fromX + (s3 - 2f * s2 + s) * duration * fromV + (3f * s2 - 2f * s3) * to;
            VelX = ((6f * s2 - 6f * s) * (fromX - to)) / duration + (3f * s2 - 4f * s + 1f) * fromV;
        }
        else { X = LaneX(Lane); VelX = 0f; }
        StepJump(dt);
    }

    // היגוי חופשי: input בין -1 ל-1, ‏drift = סחיפה במ'/שנ'
    public void StepFree(float dt, float input, float drift)
    {
        VelX = Mathf.MoveTowards(VelX, input * steerSpeed + drift, steerSpeed * 6f * dt);
        X = Mathf.Clamp(X + VelX * dt, -HalfWidth, HalfWidth);
        Lane = Mathf.Clamp(Mathf.RoundToInt(X / laneWidth + (lanes - 1) * 0.5f), 0, lanes - 1);
        StepJump(dt);
    }

    // נסיעה אוטומטית אל x
    public void StepTo(float dt, float x, float speed)
    {
        VelX = Mathf.Clamp((x - X) * 6f, -speed, speed);
        X += VelX * dt;
        StepJump(dt);
    }

    void StepJump(float dt)
    {
        jumpPressed += dt;
        if (!Airborne)
        {
            if (jumpPressed > JumpBuffer || jumpHeight <= 0f) return;
            Airborne = true;
            air = 0f;
            jumpPressed = 99f;
        }
        air += dt;
        float s = air / airTime;
        if (s >= 1f) { Airborne = false; Y = VelY = 0f; return; }
        Y = 4f * jumpHeight * s * (1f - s);
        VelY = 4f * jumpHeight * (1f - 2f * s) / airTime;
    }
}

// כמה מטרים הרודפים מאחור. כל פגיעה במכשול מקרבת אותם, ורכיבה נקייה מרחיקה. בלי מזל: אותם מספרים תמיד
[Serializable]
public class ChaseGap
{
    public float start = 6f, max = 9f;
    public float hitLoss = 3.5f;
    public float recover = 0.45f;       // מ'/שנ'
    public float recoverDelay = 2.5f;   // שניות אחרי פגיעה עד שמתחילים להתרחק
    public float caught = 1.2f;

    float sinceHit = 99f;

    public float Value { get; private set; }
    public bool Caught => Value <= caught;
    // 0 = רחוקים, 1 = כמעט תופסים
    public float Threat => 1f - Mathf.InverseLerp(caught, max * 0.8f, Value);

    public void Reset() { Value = start; sinceHit = 99f; }

    public void Hit() { Value = Mathf.Max(0f, Value - hitLoss); sinceHit = 0f; }

    public void Step(float dt)
    {
        sinceHit += dt;
        if (!Caught && sinceHit >= recoverDelay) Value = Mathf.MoveTowards(Value, max, recover * dt);
    }
}
