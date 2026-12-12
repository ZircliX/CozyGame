using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using NUnit.Framework;

namespace CozyGame.Tests.EditMode
{
    /// <summary>Barème du GDD : base +10 / -10, topping demandé présent +5, oublié -5, en trop -5, réussie si score > 0.</summary>
    public class DrinkEvaluatorTests
    {
        private RecipeData mulledWine;
        private RecipeData eggnog;
        private IngredientData wine, cider, milk, eggs, sugar, spices;
        private ToppingData cream, cinnamon, orange;

        [SetUp]
        public void SetUp()
        {
            mulledWine = TestData.Recipe("Mulled Wine");
            eggnog = TestData.Recipe("Eggnog");
            wine = TestData.Ingredient("Wine");
            cider = TestData.Ingredient("Cider");
            milk = TestData.Ingredient("Milk");
            eggs = TestData.Ingredient("Eggs");
            sugar = TestData.Ingredient("Sugar");
            spices = TestData.Ingredient("Spices");
            cream = TestData.Topping("Cream");
            cinnamon = TestData.Topping("Cinnamon Stick");
            orange = TestData.Topping("Orange Slices");
        }

        private static DrinkResult Evaluate(RecipeData recipe, ToppingData[] requested, IngredientData[] ingredients, ToppingData[] toppings) =>
            DrinkEvaluator.Evaluate(new OrderedDrink(recipe, requested), ingredients, toppings);

        [Test]
        public void RightBase_TwoRequestedToppingsPresent_Scores20()
        {
            DrinkResult result = Evaluate(mulledWine, new[] { cream, cinnamon }, new[] { wine }, new[] { cream, cinnamon });

            Assert.AreEqual(20, result.Score);
            Assert.IsTrue(result.BaseCorrect);
            Assert.IsTrue(result.IsSuccess);
        }

        [Test]
        public void RightBase_OneToppingMissing_Scores5()
        {
            DrinkResult result = Evaluate(mulledWine, new[] { cream }, new[] { wine }, new ToppingData[0]);

            Assert.AreEqual(5, result.Score);
            CollectionAssert.AreEqual(new[] { cream }, result.MissingToppings);
            Assert.IsTrue(result.IsSuccess);
        }

        [Test]
        public void RightBase_MissingAndExtraTopping_Scores0_IsFailure()
        {
            DrinkResult result = Evaluate(mulledWine, new[] { cream }, new[] { wine }, new[] { orange });

            Assert.AreEqual(0, result.Score);
            Assert.IsFalse(result.IsSuccess);
            CollectionAssert.AreEqual(new[] { cream }, result.MissingToppings);
            CollectionAssert.AreEqual(new[] { orange }, result.ExtraToppings);
        }

        [Test]
        public void WrongBase_RequestedToppingPresent_ScoresMinus5()
        {
            DrinkResult result = Evaluate(mulledWine, new[] { cream }, new[] { cider }, new[] { cream });

            Assert.AreEqual(-5, result.Score);
            Assert.IsFalse(result.BaseCorrect);
            CollectionAssert.AreEqual(new[] { cream }, result.CorrectToppings);
        }

        [Test]
        public void Eggnog_AdditionsInAnyOrder_BaseIsRight()
        {
            DrinkResult result = Evaluate(eggnog, new ToppingData[0], new[] { milk, spices, eggs, sugar }, new ToppingData[0]);

            Assert.IsTrue(result.BaseCorrect);
            Assert.AreEqual(10, result.Score);
        }

        [Test]
        public void Eggnog_MissingAddition_BaseIsWrong()
        {
            DrinkResult result = Evaluate(eggnog, new ToppingData[0], new[] { milk, eggs, sugar }, new ToppingData[0]);

            Assert.IsFalse(result.BaseCorrect);
            Assert.AreEqual(-10, result.Score);
        }

        [Test]
        public void ExtraIngredient_BaseIsWrong()
        {
            DrinkResult result = Evaluate(mulledWine, new ToppingData[0], new[] { wine, sugar }, new ToppingData[0]);

            Assert.IsFalse(result.BaseCorrect);
        }

        [Test]
        public void DuplicateTopping_SecondCopyCountsAsExtra()
        {
            DrinkResult result = Evaluate(mulledWine, new[] { cream }, new[] { wine }, new[] { cream, cream });

            Assert.AreEqual(10, result.Score);
            CollectionAssert.AreEqual(new[] { cream }, result.ExtraToppings);
        }
    }
}
