using CozyGame.Gameplay.Cooking;
using NUnit.Framework;
using UnityEngine;

namespace CozyGame.Tests.EditMode
{
    /// <summary>Charge les vraies données du jeu (Resources/Cooking) pour les tests.</summary>
    public static class TestData
    {
        public static RecipeData Recipe(string assetName) => Load<RecipeData>($"Cooking/Recipes/{assetName}");
        public static IngredientData Ingredient(string assetName) => Load<IngredientData>($"Cooking/Ingredients/{assetName}");
        public static ToppingData Topping(string assetName) => Load<ToppingData>($"Cooking/Toppings/{assetName}");
        public static MachineData Machine(string assetName) => Load<MachineData>($"Cooking/Machines/{assetName}");

        public static T Load<T>(string path) where T : Object
        {
            T asset = Resources.Load<T>(path);
            Assert.IsNotNull(asset, $"Asset introuvable : Resources/{path}");
            return asset;
        }
    }
}
