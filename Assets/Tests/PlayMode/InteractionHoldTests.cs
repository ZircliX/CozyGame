using System.Collections;
using CozyGame.Core;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Clic droit maintenu pour lâcher, indications sur une machine inutilisable, tasse posée qui ne pousse pas le joueur.</summary>
    public class InteractionHoldTests
    {
        private PlayerInteraction player;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            player = TestWorld.CreatePlayer();
            TestWorld.SetMetric(nameof(GameMetrics.HoldDuration), 0.3f);
        }

        [TearDown]
        public void TearDown() => TestWorld.End();

        private Carryable GiveCup()
        {
            Carryable cup = TestWorld.CreateCup().GetComponent<Carryable>();
            Assert.IsTrue(player.Hands.PickUp(cup));
            return cup;
        }

        [UnityTest]
        public IEnumerator HoldPrompt_SaysWhatTheHoldWillDo()
        {
            Assert.IsNull(player.GetHoldPrompt(), "Mains vides, rien de visé : pas d'action.");

            Carryable bottle = TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable;
            player.Hands.PickUp(bottle);
            Assert.AreEqual("Put back the wine", player.GetHoldPrompt(), "Une bouteille retourne à sa place.");
            player.Hands.Release();
            yield return new WaitForSeconds(0.5f);

            Carryable cup = Carryable.Spawn(TestWorld.CreateCup().GetComponent<Carryable>(), Vector3.zero, Quaternion.identity);
            player.Hands.PickUp(cup);
            Assert.AreEqual("Throw away the cup", player.GetHoldPrompt(), "Une tasse prise à la pile disparaît.");
            player.Hands.Release();
            yield return null;

            Container aimed = TestWorld.CreateCup();
            aimed.gameObject.AddComponent<BoxCollider>().isTrigger = true;
            aimed.transform.position = player.transform.position + Vector3.forward * 1.5f;
            Physics.SyncTransforms();
            Assert.IsNull(player.GetHoldPrompt(), "Tasse visée sans topping : rien à retirer.");
            aimed.TryAdd(TestWorld.Topping("Cream"));
            Assert.AreEqual("Remove the toppings", player.GetHoldPrompt());
        }

        [UnityTest]
        public IEnumerator Release_ShortClick_KeepsTheItem()
        {
            GiveCup();
            player.PressRelease();
            yield return new WaitForSeconds(0.1f);
            player.EndRelease();
            yield return new WaitForSeconds(0.4f);

            Assert.IsTrue(player.Hands.IsHolding, "Un simple clic droit ne lâche plus l'objet.");
            Assert.AreEqual(0f, player.HoldProgress);
        }

        [UnityTest]
        public IEnumerator Release_Held_FillsTheProgressThenDrops()
        {
            GiveCup();
            int actions = 0;
            player.ActionStarted += _ => actions++;

            player.PressRelease();
            yield return new WaitForSeconds(0.15f);
            Assert.IsTrue(player.Hands.IsHolding);
            Assert.That(player.HoldProgress, Is.InRange(0.1f, 0.95f), "La jauge se remplit pendant le maintien.");

            yield return TestWorld.WaitFor(() => !player.Hands.IsHolding, 1f, "Maintenu assez longtemps : l'objet est lâché.");
            Assert.AreEqual(1, actions, "Lâcher compte comme une action du joueur (la bulle de dialogue se ferme).");
            yield return null;
            Assert.AreEqual(0f, player.HoldProgress, "Jauge remise à zéro une fois l'action faite.");
            player.EndRelease();
        }

        [UnityTest]
        public IEnumerator Release_HeldWhileNothingInHand_DoesNothing()
        {
            player.PressRelease();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0f, player.HoldProgress, "Mains vides et rien de visé : pas de jauge.");
            player.EndRelease();
        }

        [UnityTest]
        public IEnumerator Hint_Machine_SaysWhatIsMissing()
        {
            MachineData data = Object.Instantiate(TestWorld.Machine("Pot"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0.2f);
            Machine pot = TestWorld.Create<Machine>("Test Pot", machine => TestWorld.SetField(machine, "data", data));

            Assert.IsFalse(pot.CanInteract(player));
            Assert.AreEqual("Bring a bottle", ((IInteractionHint)pot).GetHint(player));

            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable);
            pot.Interact(player);
            Assert.AreEqual("Heating...", ((IInteractionHint)pot).GetHint(player));

            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            Assert.IsFalse(pot.CanInteract(player), "Chauffe finie, mains vides : rien à remplir.");
            Assert.AreEqual("Bring an empty cup", ((IInteractionHint)pot).GetHint(player));
        }

        [UnityTest]
        public IEnumerator PlacedCup_DoesNotPushThePlayer()
        {
            var body = new GameObject("Test Body").AddComponent<CharacterController>();
            body.radius = 0.5f;
            body.height = 2f;
            body.center = Vector3.up;

            ItemSlot slot = TestWorld.Create<ItemSlot>("Test Counter", position: new Vector3(0f, 1f, 0.3f));
            Container cup = TestWorld.Create<Container>("Test Cup", c => c.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 0.4f);
            Assert.IsTrue(player.Hands.PickUp(cup.GetComponent<Carryable>()));
            Assert.IsTrue(player.Hands.PlaceIn(slot), "Tasse posée tout contre le joueur.");
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();

            Vector3 before = body.transform.position;
            body.Move(Vector3.right * 0.001f);
            Assert.Less((body.transform.position - before).magnitude, 0.01f, "Une tasse posée ne repousse pas le joueur.");
        }
    }
}
