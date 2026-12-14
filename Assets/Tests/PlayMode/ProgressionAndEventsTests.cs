using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyGame.Tests.PlayMode
{
    public class ProgressionAndEventsTests
    {
        private readonly List<IngredientData> used = new();
        private Action<IngredientData> onUsed;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            used.Clear();
            onUsed = used.Add;
            CookingEvents.IngredientUsed += onUsed;
        }

        [TearDown]
        public void TearDown()
        {
            CookingEvents.IngredientUsed -= onUsed;
            TestWorld.End();
        }

        private static Machine CreateMilkWarmer()
        {
            // Copie des données réelles, sans temps de chauffe.
            MachineData data = Object.Instantiate(TestWorld.Machine("Milk Warmer"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0f);
            return TestWorld.Create<Machine>("Test Milk Warmer", machine => TestWorld.SetField(machine, "data", data));
        }

        [Test]
        public void Machine_BuiltInIngredient_RaisesIngredientUsed()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Machine machine = CreateMilkWarmer();

            machine.Interact(player);

            CollectionAssert.AreEqual(new[] { TestWorld.Ingredient("Milk") }, used);
        }

        [Test]
        public void Machine_FillCup_DoesNotRaiseAgain()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Machine machine = CreateMilkWarmer();
            machine.Interact(player);
            Assert.AreEqual(Machine.MachineState.Ready, machine.State);
            Container cup = TestWorld.CreateCup();
            player.Hands.PickUp(cup.GetComponent<Carryable>());

            machine.Interact(player);

            Assert.AreEqual(1, cup.Ingredients.Count, "La tasse doit avoir été remplie.");
            Assert.AreEqual(1, used.Count);
        }

        [Test]
        public void Container_ToppingAddedByHand_RaisesIngredientUsed()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Container cup = TestWorld.CreateCup();
            ToppingData cream = TestWorld.Topping("Cream");
            player.Hands.PickUp(TestWorld.CreateIngredient(cream).Carryable);

            cup.Interact(player);

            CollectionAssert.AreEqual(new[] { cream }, cup.Toppings);
            CollectionAssert.AreEqual(new IngredientData[] { cream }, used);
        }

        [Test]
        public void UnlockGate_HidesUntilUnlocked()
        {
            ToppingData cream = TestWorld.Topping("Cream");
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, cream)));
            var unlockedEvents = new List<UnlockableData>();
            reputation.Unlocked += unlockedEvents.Add;

            UnlockGate gate = TestWorld.Create<UnlockGate>("Test Gate", g =>
            {
                TestWorld.SetField(g, "unlock", cream);
                TestWorld.SetField(g, "reputation", reputation);
            });
            Assert.IsFalse(gate.gameObject.activeSelf, "Verrouillé : l'objet doit être caché.");

            reputation.AddReputation(10);

            Assert.IsTrue(gate.gameObject.activeSelf);
            CollectionAssert.AreEqual(new UnlockableData[] { cream }, unlockedEvents);
        }

        [Test]
        public void IsAvailable_Ingredient_OnceARecipeUsingItIsUnlocked()
        {
            IngredientData wine = TestWorld.Ingredient("Wine");
            IngredientData cider = TestWorld.Ingredient("Cider");
            ToppingData cream = TestWorld.Topping("Cream");
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, TestWorld.Recipe("Hot Cider"), cream)));

            Assert.IsTrue(reputation.IsAvailable(wine), "Le vin sert au vin chaud, débloqué au départ.");
            Assert.IsFalse(reputation.IsAvailable(cider));
            Assert.IsFalse(reputation.IsAvailable(cream), "Un topping n'est disponible que débloqué lui-même.");

            reputation.AddReputation(10);

            Assert.IsTrue(reputation.IsAvailable(cider));
            Assert.IsTrue(reputation.IsAvailable(cream));
        }

        [Test]
        public void UnlockGate_Ingredient_ShownWhenARecipeUsingItUnlocks()
        {
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, TestWorld.Recipe("Hot Cider"))));

            UnlockGate cider = TestWorld.Create<UnlockGate>("Test Cider Bottle", g =>
            {
                TestWorld.SetField(g, "unlock", TestWorld.Ingredient("Cider"));
                TestWorld.SetField(g, "reputation", reputation);
            });
            UnlockGate wine = TestWorld.Create<UnlockGate>("Test Wine Bottle", g =>
            {
                TestWorld.SetField(g, "unlock", TestWorld.Ingredient("Wine"));
                TestWorld.SetField(g, "reputation", reputation);
            });
            Assert.IsFalse(cider.gameObject.activeSelf, "Pas encore de recette au cidre : bouteille cachée.");
            Assert.IsTrue(wine.gameObject.activeSelf);

            reputation.AddReputation(10);

            Assert.IsTrue(cider.gameObject.activeSelf);
        }

        [Test]
        public void AddReputation_ReachingThreshold_UnlocksImmediately()
        {
            ToppingData cream = TestWorld.Topping("Cream");
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, cream),
                new ReputationLevel(30, TestWorld.Recipe("Hot Cider"))));
            var unlockedEvents = new List<UnlockableData>();
            var levels = new List<int>();
            reputation.Unlocked += unlockedEvents.Add;
            reputation.LevelChanged += levels.Add;

            reputation.AddReputation(9);
            Assert.IsFalse(reputation.IsUnlocked(cream));
            CollectionAssert.IsEmpty(levels);

            reputation.AddReputation(1);

            Assert.IsTrue(reputation.IsUnlocked(cream), "Le seuil atteint débloque tout de suite, sans attendre la fin de journée.");
            CollectionAssert.AreEqual(new UnlockableData[] { cream }, unlockedEvents);
            CollectionAssert.AreEqual(new[] { 1 }, levels);
            Assert.AreEqual(1, reputation.Level);
            Assert.AreEqual(0f, reputation.LevelProgress, 0.001f);

            reputation.AddReputation(10);
            Assert.AreEqual(0.5f, reputation.LevelProgress, 0.001f, "10 points sur les 20 qui séparent 10 de 30.");
        }

        [Test]
        public void ReputationManager_GetUnlocked_FiltersByType()
        {
            RecipeData mulledWine = TestWorld.Recipe("Mulled Wine");
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Machine("Pot"), mulledWine),
                new ReputationLevel(10, TestWorld.Topping("Cream"))));

            CollectionAssert.AreEqual(new[] { mulledWine }, reputation.GetUnlocked<RecipeData>());
            CollectionAssert.IsEmpty(reputation.GetUnlocked<ToppingData>());
        }
    }
}
