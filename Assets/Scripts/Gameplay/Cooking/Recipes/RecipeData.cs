using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    [CreateAssetMenu(fileName = "New Recipe", menuName = "CozyGame/Recipe")]
    public class RecipeData : ScriptableObject
    {
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public string Description { get; private set; }
        [field: SerializeField] public int RequiredLevel { get; private set; }
        [field: SerializeField] public IngredientData[] Ingredients { get; private set; }
    }
}