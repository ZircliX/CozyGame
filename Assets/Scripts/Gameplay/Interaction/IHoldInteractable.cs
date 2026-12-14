using CozyGame.Gameplay.Character;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>Action déclenchée en maintenant le clic droit en visant l'objet (ex : vider les toppings d'une tasse).</summary>
    public interface IHoldInteractable
    {
        bool CanHoldInteract(PlayerInteraction interactor);

        void HoldInteract(PlayerInteraction interactor);

        /// <summary>Action affichée sous le viseur (« Remove the toppings »), lue quand <see cref="CanHoldInteract"/> est vrai.</summary>
        string GetHoldPrompt(PlayerInteraction interactor);
    }
}
