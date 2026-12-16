using UnityEngine;
using UnityEngine.InputSystem;

// בקר גוף ראשון פשוט: WASD, עכבר, Space לקפיצה, Shift לריצה. Esc משחרר את העכבר.
// חושף את אותם מאפיינים כמו FirstPersonController של Starter Assets, כדי ש-NightManager יוכל לשנות תנועה לכל לילה.
[RequireComponent(typeof(CharacterController))]
public class SimpleFirstPersonController : MonoBehaviour
{
    [SerializeField] Transform cameraRoot;
    [SerializeField] float moveSpeed = 4f;
    [SerializeField] float sprintSpeed = 6f;
    [SerializeField] float speedChangeRate = 10f; // נמוך = תאוצה איטית, תחושת תנופה
    [SerializeField] float rotationSpeed = 1f;    // נמוך = סיבוב איטי
    [SerializeField] float jumpHeight = 1.2f;     // 0 = אין קפיצה
    [SerializeField] float gravity = -15f;
    [SerializeField] float lookSensitivity = 0.1f;

    public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
    public float SprintSpeed { get => sprintSpeed; set => sprintSpeed = value; }
    public float SpeedChangeRate { get => speedChangeRate; set => speedChangeRate = value; }
    public float RotationSpeed { get => rotationSpeed; set => rotationSpeed = value; }
    public float JumpHeight { get => jumpHeight; set => jumpHeight = value; }
    public Transform CameraTarget => cameraRoot; // המקביל ל-CinemachineCameraTarget

    CharacterController cc;
    Vector3 horizontal;
    float verticalVelocity;
    float pitch;

    void Awake() => cc = GetComponent<CharacterController>();

    void OnEnable()
    {
        horizontal = Vector3.zero;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null) return;

        if (mouse != null)
        {
            Vector2 look = mouse.delta.ReadValue() * lookSensitivity * rotationSpeed;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -89f, 89f);
            cameraRoot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        float speed = kb.leftShiftKey.isPressed ? sprintSpeed : moveSpeed;
        Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;
        horizontal = Vector3.Lerp(horizontal, target, Time.deltaTime * speedChangeRate);

        if (cc.isGrounded)
        {
            if (verticalVelocity < 0f) verticalVelocity = -2f;
            if (jumpHeight > 0f && kb.spaceKey.wasPressedThisFrame)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        verticalVelocity += gravity * Time.deltaTime;
        cc.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (kb.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
