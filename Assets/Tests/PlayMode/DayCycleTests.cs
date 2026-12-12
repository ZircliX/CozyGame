using System.Collections;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    public class DayCycleTests
    {
        private IngredientData wine;
        private ToppingData cream;
        private DayCycle day;
        private CustomerManager customers;
        private ReputationManager reputation;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            wine = TestWorld.Ingredient("Wine");
            cream = TestWorld.Topping("Cream");
        }

        [TearDown]
        public void TearDown() => TestWorld.End();

        /// <summary>
        /// Boucle complète sur un seul GameObject (DayCycle et CustomerManager retrouvent leurs voisins seuls).
        /// Table : niveau 0 = Vin chaud, niveau 1 (10 points) = Chantilly.
        /// </summary>
        private void CreateLoop(float dayDuration, float firstCustomerDelay = 0f)
        {
            Customer template = TestWorld.Create<Customer>("Customer Template", c => c.gameObject.AddComponent<CapsuleCollider>());
            template.gameObject.SetActive(false);
            Transform point = new GameObject("Test Point").transform;
            ReputationTable table = TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, cream));

            day = TestWorld.Create<DayCycle>("Test Loop", d =>
            {
                reputation = d.gameObject.AddComponent<ReputationManager>();
                TestWorld.SetField(reputation, "table", table);

                customers = d.gameObject.AddComponent<CustomerManager>();
                TestWorld.SetField(customers, "customerPrefab", template);
                TestWorld.SetField(customers, "spawnPoint", point);
                TestWorld.SetField(customers, "windowPoint", point);
                TestWorld.SetField(customers, "exitPoint", point);
                TestWorld.SetField(customers, "firstCustomerDelay", firstCustomerDelay);
                TestWorld.SetField(customers, "delayBetweenCustomers", 0.2f);

                TestWorld.SetField(d, "dayDuration", dayDuration);
            });
        }

        [UnityTest]
        public IEnumerator Closed_NoCustomerUntilSignClicked()
        {
            CreateLoop(2f);
            OpenSign sign = TestWorld.Create<OpenSign>("Test Sign", s => TestWorld.SetField(s, "dayCycle", day));
            PlayerInteraction player = TestWorld.CreatePlayer();

            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(DayCycle.DayState.Closed, day.State);
            Assert.AreEqual("18:00", day.Clock);
            Assert.IsTrue(customers.Current == null);
            Assert.IsTrue(sign.CanInteract(player));

            sign.Interact(player);

            Assert.AreEqual(DayCycle.DayState.Open, day.State);
            Assert.IsFalse(sign.CanInteract(player));
        }

        [UnityTest]
        public IEnumerator FullDay_OpenServeMidnightRecapConfirm()
        {
            CreateLoop(2f);
            DayRecap recap = null;
            day.DayEnded += r => recap = r;

            // Préparer avant d'ouvrir compte aussi dans la journée.
            CookingEvents.RaiseIngredientUsed(wine);
            day.OpenStand();

            float elapsed = 0f;
            while (day.State != DayCycle.DayState.Recap)
            {
                Assert.Less(elapsed, 10f, "La journée aurait dû se terminer.");
                if (customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting)
                    yield return TestWorld.ServeWholeOrder(customers.Current);

                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsNotNull(recap);
            Assert.AreSame(recap, day.LastRecap);
            Assert.AreEqual(1, recap.Day);
            Assert.GreaterOrEqual(recap.CustomersServed, 1);
            Assert.GreaterOrEqual(recap.DrinksRight, recap.CustomersServed);
            Assert.AreEqual(0, recap.DrinksWrong);
            Assert.GreaterOrEqual(recap.IngredientsUsed[wine], 1);
            CollectionAssert.Contains(recap.NewUnlocks, cream);
            Assert.AreEqual(recap.TotalScore, recap.ReputationGained);
            Assert.AreEqual(reputation.Reputation, recap.Reputation);
            Assert.AreEqual(1, recap.Level);

            day.ConfirmRecap();

            Assert.AreEqual(2, day.Day);
            Assert.AreEqual(DayCycle.DayState.Closed, day.State);
            Assert.AreEqual("18:00", day.Clock);
            Assert.AreEqual(0, day.Stats.CustomersServed);
            CollectionAssert.IsEmpty(day.Stats.IngredientsUsed);
        }

        [UnityTest]
        public IEnumerator Midnight_CustomerPresent_WaitsUntilServed()
        {
            CreateLoop(1f);
            day.OpenStand();
            yield return TestWorld.WaitFor(() => customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting);
            Customer present = customers.Current;

            yield return new WaitForSeconds(1.5f);

            Assert.AreEqual(DayCycle.DayState.Closing, day.State);
            Assert.AreEqual("00:00", day.Clock);
            Assert.AreSame(present, customers.Current);
            Assert.AreEqual(1, Object.FindObjectsByType<Customer>().Length, "Aucun nouveau client après minuit.");

            yield return TestWorld.ServeWholeOrder(present);
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            Assert.AreEqual(1, day.LastRecap.CustomersServed);
        }

        [UnityTest]
        public IEnumerator Recap_IngredientsUsedDuringRecap_NotCounted()
        {
            CreateLoop(0.5f, firstCustomerDelay: 10f);
            day.OpenStand();
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);

            CookingEvents.RaiseIngredientUsed(wine);

            Assert.IsFalse(day.LastRecap.IngredientsUsed.ContainsKey(wine));
            CollectionAssert.IsEmpty(day.Stats.IngredientsUsed);
            Assert.AreEqual(0, day.LastRecap.CustomersServed);
        }
    }
}
