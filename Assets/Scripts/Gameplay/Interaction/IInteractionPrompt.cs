using CozyGame.Gameplay.Character;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Verbe affiché au centre de l'écran quand le joueur vise cet interactable (« Talk », « Pour »...).
    /// Lu seulement quand <see cref="IInteractable.CanInteract"/> est vrai. Texte en anglais, comme l'UI.
    /// </summary>
    public interface IInteractionPrompt
    {
        string GetPrompt(PlayerInteraction interactor);
    }
}
