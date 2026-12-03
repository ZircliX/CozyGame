using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Camera
{
    public class PlayerCam : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform orientation;

        [Header("Sensitivity")]
        [SerializeField] private float mouseSensitivity = 0.1f;   // degrés par pixel
        [SerializeField] private float gamepadSensitivity = 180f; // degrés par seconde
        [SerializeField] private bool invertY;

        [Header("Vertical Limits")]
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Cursor")]
        [SerializeField] private bool lockCursor = true;

        private Vector2 inputVector;
        private bool inputIsPointer;
        private Vector2 currentRotation; // x = pitch (vertical), y = yaw (horizontal)

        private void Awake()
        {
            Vector3 euler = cameraTransform.localEulerAngles;
            currentRotation = new Vector2(Mathf.DeltaAngle(0f, euler.x), euler.y);
        }

        private void OnEnable()
        {
            if (!lockCursor) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            if (!lockCursor) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            // La souris fournit un delta déjà cumulé sur la frame : pas de Time.deltaTime.
            // Le stick fournit une direction, qu'on convertit en vitesse angulaire.
            Vector2 delta = inputIsPointer
                ? inputVector * mouseSensitivity
                : inputVector * (gamepadSensitivity * Time.deltaTime);

            currentRotation.y += delta.x;
            currentRotation.x += invertY ? delta.y : -delta.y;
            currentRotation.x = Mathf.Clamp(currentRotation.x, minPitch, maxPitch);

            orientation.eulerAngles = currentRotation;
            cameraTransform.localRotation = Quaternion.Euler(currentRotation.x, currentRotation.y, 0f);
        }

        public void OnCameraMove(InputAction.CallbackContext context)
        {
            inputVector = context.ReadValue<Vector2>();
            inputIsPointer = context.control.device is Pointer;
        }
    }
}
