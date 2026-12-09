using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Ingrédient ajouté à la main dans une tasse déjà remplie (poudre de chocolat, œuf, sucre, épices).
    /// Il fait partie de la boisson (la base), pas des toppings, et ne va jamais dans une machine.
    /// </summary>
    [CreateAssetMenu(fileName = "New Cup Addition", menuName = "CozyGame/Cup Addition")]
    public class CupAdditionData : IngredientData
    {
        [field: Tooltip("Détail affiché à la surface de la boisson une fois ajouté (points d'épices, mousse...). Optionnel : le sucre reste invisible.")]
        [field: SerializeField] public GameObject SurfaceVisual { get; private set; }
    }
}
