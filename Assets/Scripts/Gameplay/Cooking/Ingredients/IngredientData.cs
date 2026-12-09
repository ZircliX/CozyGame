using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    [CreateAssetMenu(fileName = "New Ingredient", menuName = "CozyGame/Ingredient")]
    public class IngredientData : ScriptableObject
    {
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public int RequiredLevel { get; private set; }

        [field: Tooltip("Matériau du liquide dans la tasse (lait blanc, vin rouge...). Vide = ne change pas la couleur (sucre, épices...).")]
        [field: SerializeField] public Material LiquidMaterial { get; private set; }
    }
}
