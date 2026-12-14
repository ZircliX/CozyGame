using System.Collections;
using CozyGame.Core;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Les composants lisent leurs réglages dans les <see cref="GameMetrics"/>.</summary>
    public class GameMetricsTests
    {
        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown() => TestWorld.End();

        [UnityTest]
        public IEnumerator Cup_Capacity_FollowsTheMetrics()
        {
            TestWorld.SetMetric(nameof(GameMetrics.CupMaxIngredients), 1);
            TestWorld.SetMetric(nameof(GameMetrics.CupMaxToppings), 1);
            Container cup = TestWorld.CreateCup();
            yield return null;

            Assert.IsTrue(cup.TryAdd(TestWorld.Ingredient("Wine")));
            Assert.IsFalse(cup.TryAdd(TestWorld.Ingredient("Wine")), "Un seul ingrédient d'après les metrics.");
            Assert.IsTrue(cup.TryAdd(TestWorld.Topping("Cream")));
            Assert.IsFalse(cup.TryAdd(TestWorld.Topping("Candy Cane")), "Un seul topping d'après les metrics.");
        }

        [UnityTest]
        public IEnumerator Interaction_Range_FollowsTheMetrics()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Container cup = TestWorld.CreateCup();
            cup.gameObject.AddComponent<BoxCollider>().isTrigger = true;
            cup.transform.position = player.transform.position + Vector3.forward * 3f;
            Physics.SyncTransforms();
            yield return null;

            TestWorld.SetMetric(nameof(GameMetrics.InteractionRange), 2f);
            Assert.IsFalse(player.TryGetAimed(out Container _), "Tasse à 3 m, portée de 2 m.");

            TestWorld.SetMetric(nameof(GameMetrics.InteractionRange), 4f);
            Assert.IsTrue(player.TryGetAimed(out Container aimed), "Tasse à 3 m, portée de 4 m.");
            Assert.AreEqual(cup, aimed);
        }
    }
}
