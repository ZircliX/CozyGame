using UnityEngine;

namespace CozyGame.Gameplay.Recipes
{
    [CreateAssetMenu(fileName = "New Ingredient", menuName = "CozyGame/Ingredient")]
    public class IngredientData : ScriptableObject
    {
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public int RequiredLevel { get; private set; }
        
        
    }
}