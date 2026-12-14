using CozyGame.Gameplay.Character;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Indication affichée sous le viseur quand le joueur vise cet objet sans pouvoir agir dessus maintenant
    /// (« Bring an empty cup » sur une marmite prête, mains vides). null : rien à dire.
    /// </summary>
    public interface IInteractionHint
    {
        string GetHint(PlayerInteraction interactor);
    }
}
