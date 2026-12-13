using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Pose d'un objet en main : décalage et rotation propres à chaque modèle.</summary>
    public class HeldItemTests
    {
        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown() => TestWorld.End();

        [Test]
        public void PickUp_PlacesTheItemAtItsHeldPosition()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            var offset = new Vector3(0f, -0.1f, 0.05f);
            Carryable item = TestWorld.Create<Carryable>("Test Item", carryable => TestWorld.SetField(carryable, "heldPosition", offset));

            Assert.IsTrue(player.Hands.PickUp(item));

            Assert.That(Vector3.Distance(offset, item.transform.localPosition), Is.LessThan(0.0001f),
                "Décalé par rapport au point de prise, selon le modèle.");
        }
    }
}
