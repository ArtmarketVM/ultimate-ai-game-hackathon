using System;
using UnityEngine;

namespace RocketRescue.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] float walkSpeed = 4.7f;
        [SerializeField] float sprintSpeed = 8f;
        [SerializeField] float jumpHeight = 1.4f;
        [SerializeField] float gravity = -24f;
        [SerializeField] float mouseSensitivity = 2f;
        [SerializeField] float maximumStamina = 5f;
        [SerializeField] float staminaRecoveryPerSecond = 1.7f;
        [SerializeField] float staminaRecoveryDelay = 0.8f;

        CharacterController controller;
        Transform view;
        float pitch;
        float verticalVelocity;
        bool cursorLocked = true;
        bool wasWaitingForStart;
        float fastestFall;
        float stamina;
        float lastSprintTime = -10f;

        public float StaminaNormalized => maximumStamina <= 0f ? 1f : stamina / maximumStamina;
        public bool IsSprinting { get; private set; }
        public bool IsCursorLocked => cursorLocked;

        public event Action<float> Landed;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            view = GetComponentInChildren<Camera>().transform;
            stamina = maximumStamina;
            SetCursor(true);
        }

        void Update()
        {
            if (!RocketRescue.World.PrototypeState.ExpeditionStarted)
            {
                SetCursor(false);
                wasWaitingForStart = true;
                return;
            }
            if (wasWaitingForStart) { wasWaitingForStart = false; SetCursor(true); }
            if (Input.GetKeyDown(KeyCode.Escape)) SetCursor(!cursorLocked);
            if (!cursorLocked) return;

            float yaw = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * mouseSensitivity, -85f, 85f);
            transform.Rotate(0f, yaw, 0f);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            Vector2 input = new(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);
            bool wantsToSprint = Input.GetKey(KeyCode.LeftShift) && input.sqrMagnitude > 0.01f;
            IsSprinting = wantsToSprint && stamina > 0.02f;
            if (IsSprinting)
            {
                stamina = Mathf.Max(0f, stamina - Time.deltaTime);
                lastSprintTime = Time.time;
            }
            else if (Time.time - lastSprintTime >= staminaRecoveryDelay)
            {
                stamina = Mathf.Min(maximumStamina, stamina + staminaRecoveryPerSecond * Time.deltaTime);
            }
            float speed = IsSprinting ? sprintSpeed : walkSpeed;
            Vector3 velocity = transform.TransformDirection(new Vector3(input.x, 0f, input.y)) * speed;

            bool wasGrounded = controller.isGrounded;
            if (wasGrounded)
            {
                if (fastestFall < -13f) Landed?.Invoke(-fastestFall);
                fastestFall = 0f;
                verticalVelocity = -2f;
                if (Input.GetButtonDown("Jump")) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalVelocity += gravity * Time.deltaTime;
            fastestFall = Mathf.Min(fastestFall, verticalVelocity);
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }

        void SetCursor(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
