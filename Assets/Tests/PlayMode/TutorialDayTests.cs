using System.Collections;
using System.Collections.Generic;
using CozyGame.Core;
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
    /// <summary>Jour 1 = tutoriel : un client scripté (Mulled Wine), réputation gelée, missions pas à pas, fin au service.</summary>
    public class TutorialDayTests
    {
        private const string Greeting = "Oh, I'm so happy to see that the shop has reopened!";

        private RecipeData mulledWine;
        private IngredientData wine;
        private DayCycle day;
        private CustomerManager customers;
        private ReputationManager reputation;
        private TutorialDay tutorial;
        private Machine pot;
        private PlayerInteraction player;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            mulledWine = TestWorld.Recipe("Mulled Wine");
            wine = TestWorld.Ingredient("Wine");
        }

        [TearDown]
        public void TearDown() => TestWorld.End();

        /// <summary>Boucle de jeu (niveau 0 = Vin chaud + Cidre chaud, 30 = Chantilly), marmite à chauffe courte, joueur.</summary>
        private void CreateWorld(float twoDrinksChance = 1f)
        {
            Customer template = TestWorld.Create<Customer>("Customer Template", c => c.gameObject.AddComponent<CapsuleCollider>());
            template.gameObject.SetActive(false);
            Transform point = new GameObject("Test Point").transform;
            ReputationTable table = TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Machine("Pot"), mulledWine, TestWorld.Recipe("Hot Cider")),
                new ReputationLevel(30, TestWorld.Topping("Cream")));

            MachineData data = Object.Instantiate(TestWorld.Machine("Pot"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0.2f);
            pot = TestWorld.Create<Machine>("Test Pot", machine => TestWorld.SetField(machine, "data", data));
            player = TestWorld.CreatePlayer();

            day = TestWorld.Create<DayCycle>("Test Loop", d =>
            {
                reputation = d.gameObject.AddComponent<ReputationManager>();
                TestWorld.SetField(reputation, "table", table);

                customers = d.gameObject.AddComponent<CustomerManager>();
                TestWorld.SetField(customers, "customerPrefab", template);
                TestWorld.SetField(customers, "spawnPoint", point);
                TestWorld.SetField(customers, "windowPoint", point);
                TestWorld.SetField(customers, "exitPoint", point);
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), 0f);
                TestWorld.SetMetric(nameof(GameMetrics.DelayBetweenCustomers), 0f);
                // La pause avant la fermeture est testée dans DayCycleTests.
                TestWorld.SetMetric(nameof(GameMetrics.CloseDelayAfterLastCustomer), 0f);
                TestWorld.SetMetric(nameof(GameMetrics.TwoDrinksChance), twoDrinksChance);
                TestWorld.SetMetric(nameof(GameMetrics.MinToppingsPerDrink), 1);
                TestWorld.SetMetric(nameof(GameMetrics.MaxToppingsPerDrink), 1);

                tutorial = d.gameObject.AddComponent<TutorialDay>();
                TestWorld.SetField(tutorial, "machine", pot);
                TestWorld.SetField(tutorial, "player", player);
                TestWorld.SetField(tutorial, "recipe", mulledWine);
                TestWorld.SetField(tutorial, "greeting", Greeting);
            });
        }

        private IEnumerator WaitForWaitingCustomer()
        {
            yield return TestWorld.WaitFor(() => customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting);
        }

        [UnityTest]
        public IEnumerator Day1_ScriptedMulledWine_OneCustomer_DayEndsWhenServed()
        {
            CreateWorld();
            yield return null;
            Assert.IsTrue(tutorial.IsActive);

            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            Assert.AreEqual(1, customer.Order.Drinks.Count, "Une seule boisson, malgré 100 % de chances d'en avoir deux.");
            Assert.AreSame(mulledWine, customer.Order.Drinks[0].Recipe);
            Assert.AreEqual(0, customer.Order.Drinks[0].Toppings.Count, "Pas de topping au tutoriel.");
            Assert.AreEqual(Greeting, customer.Order.Greeting);

            customer.TakeOrder();
            customer.Serve(TestWorld.CreateCup(mulledWine.Ingredients));

            Assert.AreEqual(DayCycle.DayState.Recap, day.State, "Le tutoriel se termine dès que le client est servi.");
            Assert.IsFalse(tutorial.IsActive);
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(customers.Current, "Pas d'autre client le jour 1.");
        }

        [UnityTest]
        public IEnumerator Day1_ReputationStaysZero()
        {
            CreateWorld();
            yield return null;
            day.OpenStand();
            yield return WaitForWaitingCustomer();

            customers.Current.TakeOrder();
            customers.Current.Serve(TestWorld.CreateCup(mulledWine.Ingredients));

            Assert.AreEqual(0, reputation.Reputation);
            Assert.AreEqual(0, day.LastRecap.ReputationGained);
        }

        [UnityTest]
        public IEnumerator Day1_MissionsFollowTheFlow()
        {
            CreateWorld();
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.OpenStand, tutorial.CurrentMission);
            Assert.AreEqual("Open the stand", tutorial.CurrentMissionText);

            day.OpenStand();
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.TalkToCustomer, tutorial.CurrentMission);

            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            customer.TakeOrder();
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.PourWine, tutorial.CurrentMission);
            Assert.AreEqual("Pour the wine into the pot", tutorial.CurrentMissionText);

            player.Hands.PickUp(TestWorld.CreateIngredient(wine).Carryable);
            pot.Interact(player);
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.WaitForHeat, tutorial.CurrentMission);

            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.FillCup, tutorial.CurrentMission);

            Container cup = TestWorld.CreateCup();
            player.Hands.PickUp(cup.GetComponent<CozyGame.Gameplay.Interaction.Carryable>());
            pot.Interact(player);
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.ServeCustomer, tutorial.CurrentMission);

            // Tasse lâchée (donc vidée) : il faut recommencer.
            player.Hands.Release();
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.PourWine, tutorial.CurrentMission);

            customer.Serve(TestWorld.CreateCup(mulledWine.Ingredients));
            yield return null;
            Assert.AreEqual(TutorialDay.Mission.None, tutorial.CurrentMission);
            Assert.IsNull(tutorial.CurrentMissionText);
        }

        [UnityTest]
        public IEnumerator Day1_OrderTaken_IntroducesTheRecipe()
        {
            CreateWorld();
            var introduced = new List<RecipeData>();
            tutorial.RecipeIntroduced += introduced.Add;
            yield return null;
            day.OpenStand();
            yield return WaitForWaitingCustomer();

            Assert.IsEmpty(introduced, "Le vin chaud n'est présenté qu'une fois la commande prise.");
            customers.Current.TakeOrder();
            CollectionAssert.AreEqual(new[] { mulledWine }, introduced);
        }

        [UnityTest]
        public IEnumerator Metrics_TutorialDay_PicksWhichDayIsTheTutorial()
        {
            TestWorld.SetMetric(nameof(GameMetrics.TutorialDay), 2);
            CreateWorld();
            yield return null;
            day.OpenStand();
            yield return WaitForWaitingCustomer();

            Assert.IsFalse(tutorial.IsActive, "Le tutoriel est le jour 2 d'après les metrics.");
            Assert.AreEqual(2, customers.Current.Order.Drinks.Count, "Le jour 1 tire ses commandes au hasard (100 % de deux boissons).");
        }

        [UnityTest]
        public IEnumerator Day2_BackToNormal()
        {
            CreateWorld();
            yield return null;
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            customers.Current.TakeOrder();
            customers.Current.Serve(TestWorld.CreateCup(mulledWine.Ingredients));
            day.ConfirmRecap();
            yield return null;

            Assert.AreEqual(2, day.Day);
            Assert.IsFalse(tutorial.IsActive);
            Assert.AreEqual(TutorialDay.Mission.None, tutorial.CurrentMission);

            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            Assert.AreEqual(2, customer.Order.Drinks.Count, "Commandes tirées au hasard à nouveau (100 % de deux boissons).");
            Assert.IsNull(customer.Order.Greeting);

            int before = reputation.Reputation;
            yield return TestWorld.ServeWholeOrder(customer);
            Assert.Greater(reputation.Reputation, before, "La réputation compte de nouveau.");
            Assert.AreEqual(DayCycle.DayState.Open, day.State, "La journée continue après le premier client.");
            yield return TestWorld.WaitFor(() => customers.Current != null && customers.Current != customer, 2f, "Un autre client vient.");
        }
    }
}
