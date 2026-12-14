using System.Collections;
using System.Linq;
using CozyGame.Core;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Debugging;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Raccourcis de debug : réputation, journée, clients.</summary>
    public class DebugShortcutsTests
    {
        private DayCycle day;
        private CustomerManager customers;
        private ReputationManager reputation;
        private DebugShortcuts shortcuts;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            Customer template = TestWorld.Create<Customer>("Customer Template", c => c.gameObject.AddComponent<CapsuleCollider>());
            template.gameObject.SetActive(false);
            Transform point = new GameObject("Test Point").transform;
            ReputationTable table = TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, TestWorld.Topping("Cream")),
                new ReputationLevel(30, TestWorld.Recipe("Hot Cider")));

            day = TestWorld.Create<DayCycle>("Test Loop", d =>
            {
                reputation = d.gameObject.AddComponent<ReputationManager>();
                TestWorld.SetField(reputation, "table", table);

                customers = d.gameObject.AddComponent<CustomerManager>();
                TestWorld.SetField(customers, "customerPrefab", template);
                TestWorld.SetField(customers, "spawnPoint", point);
                TestWorld.SetField(customers, "windowPoint", point);
                TestWorld.SetField(customers, "exitPoint", point);
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), 100f);
            });
            shortcuts = TestWorld.Create<DebugShortcuts>("Test Debug Shortcuts");
        }

        [TearDown]
        public void TearDown()
        {
            TestWorld.End();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Reputation_GiveAndReachTheNextLevels()
        {
            yield return null;
            shortcuts.GiveReputation(5);
            Assert.AreEqual(5, reputation.Reputation);

            shortcuts.ReachNextLevel();
            Assert.AreEqual(10, reputation.Reputation);
            Assert.AreEqual(1, reputation.Level);
            Assert.IsTrue(reputation.IsUnlocked(TestWorld.Topping("Cream")));

            shortcuts.UnlockEverything();
            Assert.AreEqual(2, reputation.Level, "Dernier niveau atteint.");
            Assert.IsTrue(reputation.IsUnlocked(TestWorld.Recipe("Hot Cider")));
        }

        [UnityTest]
        public IEnumerator Day_OpenCallAndServeACustomer_ThenClose()
        {
            yield return null;
            shortcuts.AdvanceDay();
            Assert.AreEqual(DayCycle.DayState.Open, day.State, "F4 ouvre le stand.");

            shortcuts.CallCustomer();
            Assert.IsNotNull(customers.Current, "F5 fait venir un client sans attendre.");
            yield return TestWorld.WaitFor(() => customers.Current.State == Customer.CustomerState.Waiting);

            Customer customer = customers.Current;
            shortcuts.ServeCurrentCustomer();
            Assert.IsTrue(customer.Order.IsComplete, "F6 sert toute la commande.");
            Assert.AreEqual(customer.Order.Drinks.Count, day.Stats.DrinksRight, "Sans erreur.");

            shortcuts.AdvanceDay();
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap, 2f, "F4 ferme la journée.");
            shortcuts.AdvanceDay();
            Assert.AreEqual(2, day.Day, "F4 sur le récap : jour suivant.");
        }

        [Test]
        public void Time_TogglesFastForward()
        {
            shortcuts.ToggleFastTime();
            Assert.AreEqual(DebugShortcuts.FastTimeScale, Time.timeScale);
            shortcuts.ToggleFastTime();
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Installed_AtLaunch()
        {
            Assert.IsTrue(Object.FindObjectsByType<DebugShortcuts>().Any(s => s != shortcuts),
                "Une instance est créée toute seule au lancement (éditeur).");
        }
    }
}
