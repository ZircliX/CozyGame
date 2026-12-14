using CozyGame.Gameplay.Progression;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    [CreateAssetMenu(fileName = "New Recipe", menuName = "CozyGame/Recipe")]
    public class RecipeData : UnlockableData
    {
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public string Description { get; private set; }
        [field: SerializeField] public IngredientData[] Ingredients { get; private set; }

        public override string DisplayName => NameOrAssetName(Name);

        public override bool Provides(UnlockableData item) =>
            item is IngredientData ingredient && Ingredients != null && System.Array.IndexOf(Ingredients, ingredient) >= 0;
    }
}