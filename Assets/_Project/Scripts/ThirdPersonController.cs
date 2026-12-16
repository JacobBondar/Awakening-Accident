using UnityEngine;
using UnityEngine.InputSystem;

// בקר גוף שלישי: WASD יחסית למצלמה, Shift ריצה, Space קפיצה, Esc משחרר עכבר.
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
    static readonly int JumpId = Animator.StringToHash("Jump");

    CharacterController cc;
    float speed, verticalVelocity, turnVelocity;

    void Awake() => cc = GetComponent<CharacterController>();

    void OnEnable()
    {
        speed = 0f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        speed = 0f;
        if (animator) animator.SetFloat(SpeedId, 0f); // בזמן מעבר/פתיחה הדמות עומדת
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        float target = input == Vector2.zero ? 0f : (kb.leftShiftKey.isPressed ? sprintSpeed : moveSpeed) * input.magnitude;
        speed = Mathf.Lerp(speed, target, Time.deltaTime * speedChangeRate);

        if (input.sqrMagnitude > 0.01f)
        {
            float targetYaw = Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
            float smoothTime = 0.12f / Mathf.Max(0.05f, rotationSpeed);
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref turnVelocity, smoothTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        bool grounded = cc.isGrounded;
        if (grounded)
        {
            if (verticalVelocity < 0f) verticalVelocity = -2f;
            if (jumpHeight > 0f && kb.spaceKey.wasPressedThisFrame)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (animator) animator.SetTrigger(JumpId);
            }
        }
        verticalVelocity += gravity * Time.deltaTime;
        cc.Move((transform.forward * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (animator)
        {
            animator.SetFloat(SpeedId, speed);
            animator.SetBool(GroundedId, grounded);
        }

        if (kb.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
