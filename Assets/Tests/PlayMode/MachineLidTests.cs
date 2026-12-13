using System.Collections;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Couvercle de la marmite : ouvert (décalé sur le haut) quand elle est vide ou prête, fermé pendant la chauffe.</summary>
    public class MachineLidTests
    {
        private static readonly Vector3 ClosedPosition = new(0f, 0.3f, 0f);
        private static readonly Vector3 OpenOffset = new(0.1f, 0.03f, 0f);

        private Machine pot;
        private MachineLid machineLid;
        private Transform lid;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();

            // Copie des données réelles, avec une chauffe courte.
            MachineData data = Object.Instantiate(TestWorld.Machine("Pot"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0.6f);

            machineLid = TestWorld.Create<MachineLid>("Test Pot", component =>
            {
                pot = component.gameObject.AddComponent<Machine>();
                TestWorld.SetField(pot, "data", data);

                lid = new GameObject("Lid").transform;
                lid.SetParent(component.transform, false);
                lid.localPosition = ClosedPosition;

                TestWorld.SetField(component, "lid", lid);
                TestWorld.SetField(component, "openOffset", OpenOffset);
                TestWorld.SetField(component, "moveDuration", 0.1f);
            });
        }

        [TearDown]
        public void TearDown() => TestWorld.End();

        [Test]
        public void Lid_StartsOpen_WhenEmpty()
        {
            Assert.IsTrue(machineLid.IsOpen);
            Assert.That(Vector3.Distance(ClosedPosition + OpenOffset, lid.localPosition), Is.LessThan(0.001f),
                "Marmite vide : couvercle posé décalé, sans attendre d'animation.");
        }

        [UnityTest]
        public IEnumerator Lid_ClosesWhileWorking_OpensWhenReady()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable);
            pot.Interact(player);

            Assert.AreEqual(Machine.MachineState.Working, pot.State);
            Assert.IsFalse(machineLid.IsOpen);
            yield return new WaitForSeconds(0.3f);
            Assert.That(Vector3.Distance(ClosedPosition, lid.localPosition), Is.LessThan(0.001f), "Fermé pendant la chauffe.");

            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            Assert.IsTrue(machineLid.IsOpen);
            yield return new WaitForSeconds(0.3f);
            Assert.That(Vector3.Distance(ClosedPosition + OpenOffset, lid.localPosition), Is.LessThan(0.001f), "Rouvert quand c'est prêt.");
        }
    }
}
