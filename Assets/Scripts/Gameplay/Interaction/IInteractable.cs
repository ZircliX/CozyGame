using CozyGame.Gameplay.Character;

namespace CozyGame.Gameplay.Interaction
{
    public interface IInteractable
    {
        /// <summary>
        /// Indique si l'interaction est possible maintenant (mains pleines, tasse pleine, machine occupée...).
        /// Sert aussi pour l'UI : surbrillance, prompt "E - Prendre".
        /// </summary>
        bool CanInteract(PlayerInteraction interactor);

        void Interact(PlayerInteraction interactor);
    }
}
