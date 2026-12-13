using CozyGame.Gameplay.Character;
using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Pile de tasses, bocal de toppings... Mains vides : crée un exemplaire du prefab directement en main.
    /// L'exemplaire disparaît quand il est lâché (clic droit) ou utilisé.
    /// </summary>
    public class ItemSource : MonoBehaviour, IInteractable, IInteractionPrompt
    {
        [SerializeField] private Carryable prefab;

        public bool CanInteract(PlayerInteraction interactor) => prefab != null && !interactor.Hands.IsHolding;

        public string GetPrompt(PlayerInteraction interactor) => "Take";

        public void Interact(PlayerInteraction interactor)
        {
            if (!CanInteract(interactor))
                return;

            Carryable item = Carryable.Spawn(prefab, transform.position, transform.rotation);
            interactor.Hands.PickUp(item);
        }
    }
}
