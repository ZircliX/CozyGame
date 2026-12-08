using CozyGame.Gameplay.Interaction;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Plateau de toppings : n'accepte que des récipients (tasses). Un topping ou une bouteille en main
    /// ne peut pas y être posé par erreur en visant à côté d'une tasse.
    /// </summary>
    public class ContainerSlot : ItemSlot
    {
        protected override bool Accepts(Carryable item) => item.TryGetComponent(out Container _);
    }
}
