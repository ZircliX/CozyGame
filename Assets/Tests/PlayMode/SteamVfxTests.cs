using System.Collections;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Fumée cartoon : au-dessus d'une machine qui chauffe ou est prête, et d'une tasse remplie.</summary>
    public class SteamVfxTests
    {
        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown() => TestWorld.End();

        private static ParticleSystem AddSteam(Component owner)
        {
            var steam = new GameObject("Steam");
            steam.transform.SetParent(owner.transform, false);
            var particles = steam.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            steam.AddComponent<SteamVfx>();
            return particles;
        }

        [UnityTest]
        public IEnumerator Steam_Machine_WhileHeatingAndReady()
        {
            MachineData data = Object.Instantiate(TestWorld.Machine("Pot"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0.3f);
            ParticleSystem steam = null;
            Machine pot = TestWorld.Create<Machine>("Test Pot", machine =>
            {
                TestWorld.SetField(machine, "data", data);
                steam = AddSteam(machine);
            });
            yield return null;
            Assert.IsFalse(steam.isEmitting, "Marmite vide : pas de fumée.");

            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable);
            pot.Interact(player);
            yield return null;
            Assert.IsTrue(steam.isEmitting, "Ça chauffe : ça fume.");

            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            yield return null;
            Assert.IsTrue(steam.isEmitting, "Prêt : toujours chaud.");

            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());
            pot.Interact(player);
            yield return null;
            Assert.IsFalse(steam.isEmitting, "Vidée dans la tasse : plus de fumée.");
        }

        [UnityTest]
        public IEnumerator Steam_Cup_WhenFilled()
        {
            ParticleSystem steam = null;
            Container cup = TestWorld.Create<Container>("Test Cup", c => steam = AddSteam(c));
            yield return null;
            Assert.IsFalse(steam.isEmitting, "Tasse vide : pas de fumée.");

            Assert.IsTrue(cup.TryAdd(TestWorld.Ingredient("Wine")));
            yield return null;
            Assert.IsTrue(steam.isEmitting, "Tasse remplie : elle fume.");

            cup.Clear();
            yield return null;
            Assert.IsFalse(steam.isEmitting);
        }
    }
}
