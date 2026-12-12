using System.Collections;
using System.Linq;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    public class CustomerTests
    {
        private RecipeData mulledWine;
        private IngredientData wine;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            mulledWine = TestWorld.Recipe("Mulled Wine");
            wine = TestWorld.Ingredient("Wine");
        }

        [TearDown]
        public void TearDown() => TestWorld.End();

        private static Customer CreateCustomer() =>
            TestWorld.Create<Customer>("Test Customer", customer => customer.gameObject.AddComponent<CapsuleCollider>());

        private CustomerOrder MulledWineOrder() =>
            new(new[] { new OrderedDrink(mulledWine, new ToppingData[0]) });

        private static int ActiveCustomerCount() => Object.FindObjectsByType<Customer>().Length;

        [UnityTest]
        public IEnumerator Customer_CanServe_RejectsEmptyOrToppingOnlyCup()
        {
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);

            Container toppingOnly = TestWorld.CreateCup();
            toppingOnly.TryAdd(TestWorld.Topping("Cream"));

            Assert.IsFalse(customer.CanServe(TestWorld.CreateCup()));
            Assert.IsFalse(customer.CanServe(toppingOnly));
            Assert.IsTrue(customer.CanServe(TestWorld.CreateCup(wine)));
        }

        [UnityTest]
        public IEnumerator Customer_ServedAllDrinks_LeavesAndRaisesEvents()
        {
            Customer customer = CreateCustomer();
            DrinkResult served = null;
            bool left = false;
            customer.DrinkServed += (_, result) => served = result;
            customer.Left += _ => left = true;
            customer.Begin(MulledWineOrder(), Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);

            DrinkResult drink = customer.Serve(TestWorld.CreateCup(wine));

            Assert.AreEqual(10, drink.Score);
            Assert.AreSame(drink, served);
            Assert.AreEqual(Customer.CustomerState.Leaving, customer.State);
            yield return TestWorld.WaitFor(() => left);
            yield return null;
            Assert.IsTrue(customer == null, "Le client doit être détruit une fois parti.");
        }

        [UnityTest]
        public IEnumerator Customer_Interact_WithHeldCup_ServesAndEmptiesHands()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), Vector3.zero, new Vector3(0f, 0f, 20f));
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);
            Container cup = TestWorld.CreateCup(wine);
            player.Hands.PickUp(cup.GetComponent<Carryable>());

            Assert.IsTrue(customer.CanInteract(player));
            customer.Interact(player);

            Assert.IsFalse(player.Hands.IsHolding);
            Assert.IsTrue(cup.IsEmpty, "Une tasse servie est lâchée, donc vidée.");
            Assert.IsTrue(customer.Order.IsComplete);
        }

        [UnityTest]
        public IEnumerator Customer_NotServableWhileArriving()
        {
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), new Vector3(50f, 0f, 0f), Vector3.zero);
            yield return null;

            Assert.AreEqual(Customer.CustomerState.Arriving, customer.State);
            Assert.IsFalse(customer.CanServe(TestWorld.CreateCup(wine)));
        }

        [UnityTest]
        public IEnumerator CustomerManager_CustomerAtWindow_FacesWindowDirection()
        {
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(new ReputationLevel(0, mulledWine)));
            Customer template = CreateCustomer();
            template.gameObject.SetActive(false);
            Transform spawn = new GameObject("Test Spawn").transform;
            spawn.position = new Vector3(-1f, 0f, 0f);
            Transform window = new GameObject("Test Window").transform;
            window.SetPositionAndRotation(Vector3.zero, Quaternion.LookRotation(Vector3.back));

            CustomerManager manager = TestWorld.Create<CustomerManager>("Test Customers", m =>
            {
                TestWorld.SetField(m, "customerPrefab", template);
                TestWorld.SetField(m, "spawnPoint", spawn);
                TestWorld.SetField(m, "windowPoint", window);
                TestWorld.SetField(m, "exitPoint", spawn);
                TestWorld.SetField(m, "reputation", reputation);
                TestWorld.SetField(m, "firstCustomerDelay", 0f);
            });
            Customer arrived = null;
            manager.CustomerArrived += customer => arrived = customer;

            manager.StartAccepting();
            yield return TestWorld.WaitFor(() => arrived != null);

            Assert.Less(Quaternion.Angle(window.rotation, arrived.transform.rotation), 1f,
                "À la fenêtre, le client fait face au stand (orientation du point fenêtre), pas à sa direction de marche.");
        }

        [UnityTest]
        public IEnumerator CustomerManager_SpawnsOneCustomerAtATime_FromUnlockedRecipes()
        {
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(new ReputationLevel(0, mulledWine)));
            Customer template = CreateCustomer();
            template.gameObject.SetActive(false);
            Transform point = new GameObject("Test Point").transform;

            CustomerManager manager = TestWorld.Create<CustomerManager>("Test Customers", m =>
            {
                TestWorld.SetField(m, "customerPrefab", template);
                TestWorld.SetField(m, "spawnPoint", point);
                TestWorld.SetField(m, "windowPoint", point);
                TestWorld.SetField(m, "exitPoint", point);
                TestWorld.SetField(m, "reputation", reputation);
                TestWorld.SetField(m, "firstCustomerDelay", 0f);
                TestWorld.SetField(m, "delayBetweenCustomers", 0f);
            });
            Customer arrived = null;
            int left = 0;
            manager.CustomerArrived += customer => arrived = customer;
            manager.CustomerLeft += _ => left++;

            manager.StartAccepting();
            yield return TestWorld.WaitFor(() => arrived != null);

            Assert.AreSame(arrived, manager.Current);
            Assert.IsTrue(arrived.Order.Drinks.All(drink => drink.Recipe == mulledWine));
            yield return null;
            yield return null;
            Assert.AreEqual(1, ActiveCustomerCount(), "Un seul client à la fois.");

            Customer first = arrived;
            foreach (OrderedDrink _ in first.Order.Drinks)
                first.Serve(TestWorld.CreateCup(wine));
            yield return TestWorld.WaitFor(() => left == 1);
            yield return TestWorld.WaitFor(() => manager.Current != null && manager.Current != first);

            manager.StopAccepting();
            Customer second = manager.Current;
            yield return TestWorld.WaitFor(() => second.State == Customer.CustomerState.Waiting);
            foreach (OrderedDrink _ in second.Order.Drinks)
                second.Serve(TestWorld.CreateCup(wine));
            yield return TestWorld.WaitFor(() => left == 2);
            yield return null;
            yield return null;

            Assert.IsTrue(manager.Current == null, "Plus de client après StopAccepting.");
            Assert.AreEqual(0, ActiveCustomerCount());
        }
    }
}
