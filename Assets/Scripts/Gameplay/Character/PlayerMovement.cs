using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Character
{
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform orientation;
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float gravity = -9.81f;

        private Vector3 velocity;
        private Vector3 moveInput;
        private bool isGrounded;

        private void Update()
        {
            isGrounded = characterController.isGrounded;

            if (isGrounded && velocity.y < 0)
            {
                velocity.y = -2f; // Small negative value to keep the player grounded
            }

            Vector3 move = new Vector3(moveInput.x, 0, moveInput.y);
            move = orientation.TransformDirection(move);
            move = Vector3.ProjectOnPlane(move, Vector3.up).normalized;
            
            characterController.Move(move * (moveSpeed * Time.deltaTime));

            velocity.y += gravity * Time.deltaTime;
            characterController.Move(velocity * Time.deltaTime);
        }

        public void OnMoveInput(InputAction.CallbackContext context)
        {
            moveInput = context.ReadValue<Vector2>();
        }
    }
}