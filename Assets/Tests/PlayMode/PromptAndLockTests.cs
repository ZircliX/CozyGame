using System.Collections;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Textes d'action affichés au centre de l'écran, et gel du joueur pendant un overlay.</summary>
    public class PromptAndLockTests
    {
        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown() => TestWorld.End();

        private static string PromptOf(object interactable, PlayerInteraction player) =>
            ((IInteractionPrompt)interactable).GetPrompt(player);

        private static Machine CreateMachine(string asset)
        {
            // Copie des données réelles, sans temps de chauffe.
            MachineData data = Object.Instantiate(TestWorld.Machine(asset));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0f);
            return TestWorld.Create<Machine>($"Test {asset}", machine => TestWorld.SetField(machine, "data", data));
        }

        [UnityTest]
        public IEnumerator Prompt_Customer_TalkThenServe()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Customer customer = TestWorld.Create<Customer>("Test Customer", c => c.gameObject.AddComponent<CapsuleCollider>());
            RecipeData mulledWine = TestWorld.Recipe("Mulled Wine");
            customer.Begin(new CustomerOrder(new[] { new OrderedDrink(mulledWine, new ToppingData[0]) }), Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);

            Assert.AreEqual("Talk", PromptOf(customer, player));

            customer.TakeOrder();
            player.Hands.PickUp(TestWorld.CreateCup(TestWorld.Ingredient("Wine")).GetComponent<Carryable>());

            Assert.IsTrue(customer.CanInteract(player));
            Assert.AreEqual("Serve", PromptOf(customer, player));
        }

        [UnityTest]
        public IEnumerator Prompt_Machine_PourThenFill()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Machine pot = CreateMachine("Pot");
            Ingredient bottle = TestWorld.CreateIngredient(TestWorld.Ingredient("Wine"));
            player.Hands.PickUp(bottle.Carryable);

            Assert.IsTrue(pot.CanInteract(player));
            Assert.AreEqual("Pour", PromptOf(pot, player));

            pot.Interact(player);
            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());

            Assert.IsTrue(pot.CanInteract(player));
            Assert.AreEqual("Fill the cup", PromptOf(pot, player));

            Machine milkWarmer = CreateMachine("Milk Warmer");
            Assert.AreEqual("Heat", PromptOf(milkWarmer, player));
        }

        [Test]
        public void Prompt_SourcesSlotsAndCups()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            ItemSource source = TestWorld.Create<ItemSource>("Test Source");
            Container cup = TestWorld.CreateCup(TestWorld.Ingredient("Wine"));

            Assert.AreEqual("Take", PromptOf(source, player));
            Assert.AreEqual("Take", PromptOf(cup.GetComponent<Carryable>(), player));
            Assert.AreEqual("Add", PromptOf(cup, player));

            ItemSlot slot = TestWorld.Create<ItemSlot>("Test Slot");
            Assert.AreEqual("Take", PromptOf(slot, player), "Mains vides : on reprend ce qui est posé.");
            player.Hands.PickUp(cup.GetComponent<Carryable>());
            Assert.AreEqual("Put down", PromptOf(slot, player));
        }

        [Test]
        public void Interaction_Disabled_IgnoresInteract()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.enabled = false;

            Assert.IsFalse(player.TryInteract(), "Joueur figé : le clic ne fait rien.");
        }

        [Test]
        public void Lock_DisablesControlsAndFreesCursor()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            PlayerControlLock controlLock = player.gameObject.AddComponent<PlayerControlLock>();
            var owner = new object();

            controlLock.Lock(owner);

            Assert.IsTrue(controlLock.IsLocked);
            Assert.IsFalse(player.enabled, "L'interaction est coupée pendant l'overlay.");
            if (!Application.isBatchMode)
                Assert.AreEqual(CursorLockMode.None, Cursor.lockState);

            controlLock.Unlock(owner);

            Assert.IsFalse(controlLock.IsLocked);
            Assert.IsTrue(player.enabled);
        }

        [Test]
        public void Lock_TwoOwners_ReleasesOnlyWhenBothDone()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            PlayerControlLock controlLock = player.gameObject.AddComponent<PlayerControlLock>();
            var recipeBook = new object();
            var dayComplete = new object();

            controlLock.Lock(recipeBook);
            controlLock.Lock(dayComplete);
            controlLock.Unlock(recipeBook);

            Assert.IsTrue(controlLock.IsLocked, "Le récap est encore ouvert.");
            Assert.IsFalse(player.enabled);

            controlLock.Unlock(dayComplete);

            Assert.IsFalse(controlLock.IsLocked);
            Assert.IsTrue(player.enabled);
        }
    }
}
