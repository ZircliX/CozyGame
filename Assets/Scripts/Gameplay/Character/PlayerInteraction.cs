using CozyGame.Gameplay.Cooking;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Character
{
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Transform direction;
        
        public void OnInteract(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                Debug.Log("Interacted");
                Interact();
            }
        }

        private void Interact()
        {
            if (Physics.Raycast(direction.position, direction.forward, out RaycastHit hit))
            {
                IInteractable interactable = hit.collider.GetComponent<IInteractable>();
                interactable?.Interact();
            }
        }
    }
}