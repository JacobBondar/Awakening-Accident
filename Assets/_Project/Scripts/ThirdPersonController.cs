using UnityEngine;
using UnityEngine.InputSystem;

// בקר גוף שלישי: WASD יחסית למצלמה, Shift ריצה, Space קפיצה. (Esc פותח את PauseMenu)
// הדמות נעה תמיד קדימה ומסתובבת לכיוון הקלט, כך ש-RotationSpeed נמוך מרגיש כמו כידון.
[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    [SerializeField] Transform cameraTransform;
    [SerializeField] Transform cameraTarget;
    [SerializeField] Animator animator;
    [SerializeField] float moveSpeed = 4f;
    [SerializeField] float sprintSpeed = 6f;
    [SerializeField] float speedChangeRate = 10f;
    [SerializeField] float rotationSpeed = 1f;
    [SerializeField] float jumpHeight = 1.2f;
    [SerializeField] float gravity = -15f;

    public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
    public float SprintSpeed { get => sprintSpeed; set => sprintSpeed = value; }
    public float SpeedChangeRate { get => speedChangeRate; set => speedChangeRate = value; }
    public float RotationSpeed { get => rotationSpeed; set => rotationSpeed = value; }
    public float JumpHeight { get => jumpHeight; set => jumpHeight = value; }
    public Transform CameraTarget => cameraTarget;
    public Animator Animator { get => animator; set => animator = value; }
    public float CurrentSpeed => speed;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int GroundedId = Animator.StringToHash("Grounded");
    static readonly int AirborneId = Animator.StringToHash("Airborne");
    static readonly int JumpTimeId = Animator.StringToHash("JumpTime");

    const float CoyoteTime = 0.1f;      // אפשר לקפוץ עד 0.1 שנ' אחרי ירידה מקצה
    const float JumpBuffer = 0.12f;     // לחיצה מעט לפני הנחיתה נחשבת
    const float EdgeFallDelay = 0.12f;  // ירידה ממדרגה קטנה לא מפעילה את אנימציית הנפילה

    CharacterController cc;
    float speed, verticalVelocity, turnVelocity;
    float ungroundedFor, jumpPressedFor = 99f, takeoffVelocity = 1f;

    // באוויר (קפיצה או נפילה). מניע את מצב Jump ב-Animator, ולכן אין Trigger שיכול להיתקע
    public bool Airborne { get; private set; }

    void Awake() => cc = GetComponent<CharacterController>();

    // false = לא קוראים מקשים, אבל הכבידה ממשיכה והדמות נעצרת ונוחתת. NightMode ו-Pause משנים רק את זה
    public bool InputEnabled { get; set; }

    // אחרי הצבה במקום חדש: עומד, בלי מהירות ובלי קפיצה שמורה
    public void ResetMotion()
    {
        speed = verticalVelocity = turnVelocity = ungroundedFor = 0f;
        jumpPressedFor = 99f;
        Airborne = false;
    }

    void OnDisable()
    {
        speed = 0f;
        if (animator) animator.SetFloat(SpeedId, 0f);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !cc.enabled || Time.deltaTime <= 0f) return; // Pause: לא נוגעים בכלום

        Vector2 input = Vector2.zero;
        if (InputEnabled && kb.wKey.isPressed) input.y += 1;
        if (InputEnabled && kb.sKey.isPressed) input.y -= 1;
        if (InputEnabled && kb.dKey.isPressed) input.x += 1;
        if (InputEnabled && kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        float target = input == Vector2.zero ? 0f : (kb.leftShiftKey.isPressed ? sprintSpeed : moveSpeed) * input.magnitude;
        speed = Mathf.Lerp(speed, target, Time.deltaTime * (InputEnabled ? speedChangeRate : Mathf.Max(speedChangeRate, 10f)));

        if (input.sqrMagnitude > 0.01f)
        {
            float targetYaw = Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
            float smoothTime = 0.12f / Mathf.Max(0.05f, rotationSpeed);
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref turnVelocity, smoothTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        jumpPressedFor = InputEnabled && kb.spaceKey.wasPressedThisFrame ? 0f : jumpPressedFor + Time.deltaTime;
        if (cc.isGrounded)
        {
            ungroundedFor = 0f;
            if (verticalVelocity < 0f) verticalVelocity = -(2f + speed); // נצמד למדרגות ולשיפועים גם בריצה
        }
        else
        {
            // ירידה מקצה גבוה: מתחילים ליפול לאט, בלי הדחיפה למטה של ההצמדה
            if (ungroundedFor == 0f && verticalVelocity < -2f && !Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.5f, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore))
                verticalVelocity = -2f;
            ungroundedFor += Time.deltaTime;
        }

        if (jumpHeight > 0f && !Airborne && jumpPressedFor <= JumpBuffer && ungroundedFor <= CoyoteTime)
        {
            verticalVelocity = takeoffVelocity = JumpVelocity(jumpHeight);
            Airborne = true;
            jumpPressedFor = 99f;
        }
        else if (!Airborne && ungroundedFor > EdgeFallDelay)
        {
            Airborne = true; // נפילה מקצה: האנימציה מתחילה מאמצע הקפיצה
            takeoffVelocity = JumpVelocity(Mathf.Max(0.6f, jumpHeight));
        }

        verticalVelocity += gravity * Time.deltaTime;
        var hit = cc.Move((transform.forward * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        if ((hit & CollisionFlags.Above) != 0) verticalVelocity = Mathf.Min(verticalVelocity, 0f);
        if (cc.isGrounded && verticalVelocity <= 0f) Airborne = false;

        if (animator)
        {
            animator.SetFloat(SpeedId, speed);
            animator.SetBool(GroundedId, cc.isGrounded);
            animator.SetBool(AirborneId, Airborne);
            // הזמן בקליפ נקבע לפי הפיזיקה: 0 = ניתוק, 0.5 = השיא, 1 = נחיתה באותו גובה
            if (Airborne)
                animator.SetFloat(JumpTimeId, Mathf.Clamp((takeoffVelocity - verticalVelocity) / (2f * takeoffVelocity), 0f, 0.95f));
        }
    }

    float JumpVelocity(float height) => Mathf.Sqrt(height * -2f * gravity);
}
