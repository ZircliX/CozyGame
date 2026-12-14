using System.Linq;
using CozyGame.Gameplay.Cooking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CozyGame.Tests.EditMode
{
    /// <summary>
    /// Les liquides des boissons (tasse, marmite) et les détails posés dessus ont de vrais matériaux texturés,
    /// plus les matériaux « Gridbox Prototype » à damier.
    /// </summary>
    public class LiquidMaterialsAssetTests
    {
        private const string PrototypeFolder = "Gridbox Prototype Materials";

        // Chaque boisson se reconnaît à la couleur du dernier ingrédient coloré : lait de poule (œuf), chocolat blanc...
        private static readonly string[] ColoredIngredients =
        {
            "Milk", "Milk Chocolate Powder", "White Chocolate Powder", "Eggs", "Apple Juice", "Cider", "Wine",
        };

        private static readonly string[] DrinkPrefabs =
        {
            "Assets/Project/Prefabs/Tasse.prefab",
            "Assets/Project/Prefabs/Machines/Pot.prefab",
            "Assets/Project/Prefabs/Ingredients/Spices Surface.prefab",
            "Assets/Project/Prefabs/Ingredients/White Chocolate Powder Surface.prefab",
        };

        private static bool IsPrototype(Material material) =>
            material != null && AssetDatabase.GetAssetPath(material).Contains(PrototypeFolder);

        [Test]
        public void Ingredients_EveryDrinkColorIsATexturedLiquid([ValueSource(nameof(ColoredIngredients))] string ingredientName)
        {
            var ingredient = Resources.Load<IngredientData>("Cooking/Ingredients/" + ingredientName);
            Assert.IsNotNull(ingredient, ingredientName + " introuvable.");

            Material material = ingredient.LiquidMaterial;
            Assert.IsNotNull(material, ingredientName + " : pas de matériau de liquide.");
            Assert.IsFalse(IsPrototype(material), ingredientName + " : matériau prototype.");
            Assert.IsNotNull(material.GetTexture("_BaseMap"), ingredientName + " : pas de texture.");
            Assert.IsNotNull(material.GetTexture("_BumpMap"), ingredientName + " : pas de normal map.");
        }

        [Test]
        public void Cup_SurfaceDetailsSitOnTheLiquid()
        {
            var cup = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/Tasse.prefab"));
            try
            {
                Transform liquid = FindChild(cup, "Boisson");
                liquid.gameObject.SetActive(true);
                float liquidTop = liquid.GetComponent<Renderer>().bounds.max.y;

                Assert.AreEqual(liquidTop, FindChild(cup, "Surface").position.y, 0.003f,
                    "Les détails des ajouts (épices, copeaux de chocolat blanc) sont posés sur le liquide, pas dessous.");
            }
            finally
            {
                Object.DestroyImmediate(cup);
            }
        }

        private static Transform FindChild(GameObject root, string childName) =>
            root.GetComponentsInChildren<Transform>(true).First(child => child.name == childName);

        [Test]
        public void Prefabs_NoPrototypeMaterialOnDrinks([ValueSource(nameof(DrinkPrefabs))] string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path + " introuvable.");

            string[] prototypes = prefab.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.sharedMaterials.Any(IsPrototype))
                .Select(renderer => renderer.name)
                .ToArray();
            CollectionAssert.IsEmpty(prototypes, "Matériaux prototype encore utilisés.");
        }
    }
}
