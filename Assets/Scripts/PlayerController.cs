using UnityEngine;

namespace TetrisCraft
{
    [AddComponentMenu("TetrisCraft/Player Controller")]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0.5f)] private float moveSpeed = 7f;
        [SerializeField, Min(0.5f)] private float sprintMultiplier = 1.5f;
        [SerializeField, Min(0.5f)] private float jumpHeight = 1.75f;
        [SerializeField] private float gravity = -25f;

        [Header("Camera")]
        [SerializeField] private Camera playerCamera;
        [SerializeField, Min(0.1f)] private float lookSensitivity = 2f;
        [SerializeField, Range(40f, 120f)] private float cameraFov = 80f;

        private CharacterController controller;
        private float verticalVelocity;
        private float cameraPitch;
        private bool cursorLocked = true;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.enableOverlapRecovery = true;

            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            if (playerCamera != null)
            {
                playerCamera.fieldOfView = cameraFov;
            }
        }

        private void OnEnable()
        {
            LockCursor();
        }

        private void OnDisable()
        {
            UnlockCursor();
        }

        private void Update()
        {
            HandleCursorToggle();
            HandleMovement();
            HandleLook();
        }

        private void HandleMovement()
        {
            if (controller == null) return;

            float targetSpeed = moveSpeed;
            if (Input.GetKey(KeyCode.LeftShift))
            {
                targetSpeed *= sprintMultiplier;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            Vector3 direction = (transform.right * horizontal + transform.forward * vertical).normalized;
            Vector3 velocity = direction * targetSpeed;

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f)
                {
                    verticalVelocity = -2f;
                }

                if (Input.GetButtonDown("Jump"))
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }

            verticalVelocity += gravity * Time.deltaTime;
            velocity.y = verticalVelocity;

            controller.Move(velocity * Time.deltaTime);
        }

        private void HandleLook()
        {
            if (playerCamera == null || !cursorLocked) return;

            float mouseX = Input.GetAxis("Mouse X") * lookSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * lookSensitivity;

            cameraPitch = Mathf.Clamp(cameraPitch - mouseY, -89f, 89f);
            playerCamera.transform.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);

            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleCursorToggle()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (cursorLocked)
                {
                    UnlockCursor();
                }
                else
                {
                    LockCursor();
                }
            }
        }

        private void LockCursor()
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            cursorLocked = true;
        }

        private void UnlockCursor()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            cursorLocked = false;
        }
    }
}
