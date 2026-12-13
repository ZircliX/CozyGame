using System.Collections;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Surface du liquide dans la marmite : visible quand la chauffe est finie, jusqu'à ce qu'une tasse soit remplie.</summary>
    public class MachineLiquidTests
    {
        private Machine pot;
        private MachineLiquid machineLiquid;
        private Renderer surface;
        private Material defaultMaterial;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();

            // Copie des données réelles, avec une chauffe courte.
            MachineData data = Object.Instantiate(TestWorld.Machine("Pot"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0.3f);

            machineLiquid = TestWorld.Create<MachineLiquid>("Test Pot", component =>
            {
                pot = component.gameObject.AddComponent<Machine>();
                TestWorld.SetField(pot, "data", data);

                GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.transform.SetParent(component.transform, false);
                surface = disc.GetComponent<Renderer>();
                defaultMaterial = surface.sharedMaterial;
                TestWorld.SetField(component, "liquid", surface);
            });
        }

        [TearDown]
        public void TearDown() => TestWorld.End();

        [Test]
        public void Liquid_HiddenWhenEmpty()
        {
            Assert.IsFalse(surface.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Liquid_ShownWhenReady_InTheDrinkColour_GoneOnceACupIsFilled()
        {
            IngredientData wine = TestWorld.Ingredient("Wine");
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(wine).Carryable);
            pot.Interact(player);
            Assert.AreEqual(Machine.MachineState.Working, pot.State);
            Assert.IsFalse(surface.gameObject.activeSelf, "Pendant la chauffe, le couvercle est fermé.");

            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            Assert.IsTrue(surface.gameObject.activeSelf, "Chauffe finie, couvercle ouvert : on voit le vin.");
            Assert.AreSame(wine.LiquidMaterial != null ? wine.LiquidMaterial : defaultMaterial, surface.sharedMaterial);

            Container cup = TestWorld.CreateCup();
            player.Hands.PickUp(cup.GetComponent<Carryable>());
            pot.Interact(player);

            Assert.IsFalse(cup.IsEmpty, "Tasse remplie.");
            Assert.IsFalse(surface.gameObject.activeSelf, "Marmite vidée dans la tasse : plus de liquide.");
        }
    }
}
