using System;
using System.Linq;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using NUnit.Framework;

namespace CozyGame.Tests.EditMode
{
    public class CustomerOrderTests
    {
        private RecipeData mulledWine;
        private RecipeData hotCider;
        private RecipeData eggnog;
        private IngredientData wine, milk, eggs, sugar, spices;
        private ToppingData cream, cinnamon, orange;

        [SetUp]
        public void SetUp()
        {
            mulledWine = TestData.Recipe("Mulled Wine");
            hotCider = TestData.Recipe("Hot Cider");
            eggnog = TestData.Recipe("Eggnog");
            wine = TestData.Ingredient("Wine");
            milk = TestData.Ingredient("Milk");
            eggs = TestData.Ingredient("Eggs");
            sugar = TestData.Ingredient("Sugar");
            spices = TestData.Ingredient("Spices");
            cream = TestData.Topping("Cream");
            cinnamon = TestData.Topping("Cinnamon Stick");
            orange = TestData.Topping("Orange Slices");
        }

        private static readonly ToppingData[] NoToppings = new ToppingData[0];

        [Test]
        public void Serve_TwoDrinks_MatchesBestDrinkRegardlessOfOrder()
        {
            var order = new CustomerOrder(new[]
            {
                new OrderedDrink(mulledWine, NoToppings),
                new OrderedDrink(eggnog, NoToppings),
            });

            DrinkResult first = order.Serve(new[] { milk, eggs, sugar, spices }, NoToppings);
            Assert.AreSame(eggnog, first.Ordered.Recipe);
            Assert.AreEqual(10, first.Score);
            Assert.IsFalse(order.IsComplete);

            DrinkResult second = order.Serve(new[] { wine }, NoToppings);
            Assert.AreSame(mulledWine, second.Ordered.Recipe);
            Assert.IsTrue(order.IsComplete);
        }

        [Test]
        public void Serve_WhenComplete_ReturnsNull()
        {
            var order = new CustomerOrder(new[] { new OrderedDrink(mulledWine, NoToppings) });
            order.Serve(new[] { wine }, NoToppings);

            Assert.IsNull(order.Serve(new[] { wine }, NoToppings));
        }

        [Test]
        public void Generate_UsesOnlyGivenRecipesAndToppings_WithinLimits()
        {
            RecipeData[] recipes = { mulledWine, hotCider };
            ToppingData[] toppings = { cream, cinnamon, orange };
            var settings = new OrderSettings(0.3f, 0, 2);
            bool sawOne = false, sawTwo = false;

            for (int seed = 0; seed < 200; seed++)
            {
                CustomerOrder order = CustomerOrder.Generate(recipes, toppings, settings, new Random(seed));

                Assert.That(order.Drinks.Count, Is.InRange(1, 2));
                sawOne |= order.Drinks.Count == 1;
                sawTwo |= order.Drinks.Count == 2;
                foreach (OrderedDrink drink in order.Drinks)
                {
                    CollectionAssert.Contains(recipes, drink.Recipe);
                    Assert.That(drink.Toppings.Count, Is.LessThanOrEqualTo(2));
                    CollectionAssert.AllItemsAreUnique(drink.Toppings);
                    CollectionAssert.IsSubsetOf(drink.Toppings, toppings);
                }
            }

            Assert.IsTrue(sawOne && sawTwo, "Il faut des commandes à 1 et à 2 boissons.");
        }

        [Test]
        public void Generate_NoToppingsUnlocked_DrinksHaveNoToppings()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                CustomerOrder order = CustomerOrder.Generate(new[] { mulledWine }, NoToppings, new OrderSettings(0.5f, 0, 2), new Random(seed));

                Assert.IsTrue(order.Drinks.All(drink => drink.Toppings.Count == 0));
            }
        }

        [Test]
        public void Generate_MaxToppingsAboveAvailable_ClampsToAvailable()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                CustomerOrder order = CustomerOrder.Generate(new[] { mulledWine }, new[] { cream }, new OrderSettings(0f, 2, 2), new Random(seed));

                foreach (OrderedDrink drink in order.Drinks)
                    CollectionAssert.AreEqual(new[] { cream }, drink.Toppings);
            }
        }

        [Test]
        public void Generate_NoRecipes_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                CustomerOrder.Generate(new RecipeData[0], new[] { cream }, new OrderSettings(), new Random(0)));
        }
    }
}
