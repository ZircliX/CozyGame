using System.Collections;
using System.Linq;
using CozyGame.Core;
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
            customer.TakeOrder();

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
            customer.TakeOrder();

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
            customer.TakeOrder();
            Container cup = TestWorld.CreateCup(wine);
            player.Hands.PickUp(cup.GetComponent<Carryable>());

            Assert.IsTrue(customer.CanInteract(player));
            customer.Interact(player);

            Assert.IsFalse(player.Hands.IsHolding);
            Assert.IsTrue(cup.IsEmpty, "Une tasse servie est lâchée, donc vidée.");
            Assert.IsTrue(customer.Order.IsComplete);
        }

        [UnityTest]
        public IEnumerator Customer_BeforeTalk_RefusesCup()
        {
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);

            Assert.IsFalse(customer.IsOrderTaken);
            Assert.IsFalse(customer.CanServe(TestWorld.CreateCup(wine)), "Il faut d'abord prendre sa commande.");
            Assert.IsNull(customer.Serve(TestWorld.CreateCup(wine)));
            Assert.IsFalse(customer.Order.IsComplete);
        }

        [UnityTest]
        public IEnumerator Customer_TakeOrder_RaisesEventOnce()
        {
            Customer customer = CreateCustomer();
            int taken = 0;
            customer.OrderTaken += _ => taken++;
            customer.Begin(MulledWineOrder(), new Vector3(50f, 0f, 0f), Vector3.zero);

            customer.TakeOrder();
            Assert.IsFalse(customer.IsOrderTaken, "Pas de commande tant qu'il marche vers la fenêtre.");

            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting, 40f);
            customer.TakeOrder();
            customer.TakeOrder();

            Assert.IsTrue(customer.IsOrderTaken);
            Assert.AreEqual(1, taken);
        }

        [UnityTest]
        public IEnumerator Interact_BeforeTalk_WithCup_TalksAndKeepsCup()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), Vector3.zero, new Vector3(0f, 0f, 20f));
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);
            Container cup = TestWorld.CreateCup(wine);
            player.Hands.PickUp(cup.GetComponent<Carryable>());

            Assert.IsTrue(customer.CanInteract(player), "On peut lui parler même tasse en main.");
            customer.Interact(player);

            Assert.IsTrue(customer.IsOrderTaken);
            Assert.IsTrue(player.Hands.IsHolding, "Parler ne sert pas la tasse.");
            Assert.IsFalse(cup.IsEmpty);
            Assert.IsFalse(customer.Order.IsComplete);
        }

        [UnityTest]
        public IEnumerator Manager_RelaysOrderTaken()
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
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), 0f);
            });
            Customer taken = null;
            manager.OrderTaken += customer => taken = customer;

            manager.StartAccepting();
            yield return TestWorld.WaitFor(() => manager.Current != null && manager.Current.State == Customer.CustomerState.Waiting);
            manager.Current.TakeOrder();

            Assert.AreSame(manager.Current, taken);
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
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), 0f);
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
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), 0f);
                TestWorld.SetMetric(nameof(GameMetrics.DelayBetweenCustomers), 0f);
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
            first.TakeOrder();
            foreach (OrderedDrink _ in first.Order.Drinks)
                first.Serve(TestWorld.CreateCup(wine));
            yield return TestWorld.WaitFor(() => left == 1);
            yield return TestWorld.WaitFor(() => manager.Current != null && manager.Current != first);

            manager.StopAccepting();
            Customer second = manager.Current;
            yield return TestWorld.WaitFor(() => second.State == Customer.CustomerState.Waiting);
            second.TakeOrder();
            foreach (OrderedDrink _ in second.Order.Drinks)
                second.Serve(TestWorld.CreateCup(wine));
            yield return TestWorld.WaitFor(() => left == 2);
            yield return null;
            yield return null;

            Assert.IsTrue(manager.Current == null, "Plus de client après StopAccepting.");
            Assert.AreEqual(0, ActiveCustomerCount());
        }

        [UnityTest]
        public IEnumerator Customer_WalksItsPaths_ToTheWindowThenAway()
        {
            Customer customer = CreateCustomer();
            TestWorld.SetMetric(nameof(GameMetrics.CustomerMoveSpeed), 10f);
            Vector3[] arrival = { new(3f, 0f, 0f), new(3f, 0f, 3f), new(0f, 0f, 3f) };
            Vector3[] exit = { new(-3f, 0f, 3f), new(-3f, 0f, 0f) };
            float maxX = 0f;

            customer.Begin(MulledWineOrder(), arrival, exit);
            yield return TestWorld.WaitFor(() =>
            {
                maxX = Mathf.Max(maxX, customer.transform.position.x);
                return customer.State == Customer.CustomerState.Waiting;
            });

            Assert.Greater(maxX, 2.9f, "Il passe par les points du chemin, pas en ligne droite vers la fenêtre.");
            Assert.Less(Vector3.Distance(arrival[^1], customer.transform.position), 0.01f, "Il attend au dernier point : la fenêtre.");

            bool left = false;
            float minX = 0f;
            customer.Left += _ => left = true;
            customer.TakeOrder();
            customer.Serve(TestWorld.CreateCup(wine));
            yield return TestWorld.WaitFor(() =>
            {
                if (customer != null)
                    minX = Mathf.Min(minX, customer.transform.position.x);
                return left;
            });

            Assert.Less(minX, -2.9f, "Il repart par le chemin de sortie.");
        }

        [UnityTest]
        public IEnumerator Manager_NextCustomerComes_WhileTheServedOneWalksAway()
        {
            ReputationManager reputation = TestWorld.CreateReputation(TestWorld.CreateTable(new ReputationLevel(0, mulledWine)));
            Customer template = CreateCustomer();
            template.gameObject.SetActive(false);
            Transform point = new GameObject("Test Point").transform;
            Transform farExit = new GameObject("Far Exit").transform;
            farExit.position = new Vector3(0f, 0f, 40f);
            CustomerManager manager = TestWorld.Create<CustomerManager>("Test Customers", m =>
            {
                TestWorld.SetField(m, "customerPrefab", template);
                TestWorld.SetField(m, "spawnPoint", point);
                TestWorld.SetField(m, "windowPoint", point);
                TestWorld.SetField(m, "exitPoint", farExit);
                TestWorld.SetField(m, "reputation", reputation);
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), 0f);
                TestWorld.SetMetric(nameof(GameMetrics.DelayBetweenCustomers), 0.1f);
            });
            Customer completed = null;
            int left = 0;
            manager.OrderCompleted += customer => completed = customer;
            manager.CustomerLeft += _ => left++;

            manager.StartAccepting();
            yield return TestWorld.WaitFor(() => manager.Current != null && manager.Current.State == Customer.CustomerState.Waiting);
            Customer first = manager.Current;
            yield return TestWorld.ServeWholeOrder(first);

            Assert.AreSame(first, completed, "Commande terminée : relayée tout de suite.");
            Assert.IsTrue(manager.Current == null, "Le client servi qui s'en va n'est plus le client courant.");
            yield return TestWorld.WaitFor(() => manager.Current != null && manager.Current != first, 2f,
                "Le client suivant arrive sans attendre que le premier ait disparu.");
            Assert.AreEqual(Customer.CustomerState.Leaving, first.State);
            Assert.AreEqual(0, left, "Le premier est encore en route vers la sortie.");
        }

        // ---------- Couleur des accessoires ----------

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // Client avec trois accessoires (bonnet, écharpe, boutons) qui partagent un material, comme le prefab.
        private static (Customer customer, MeshRenderer[] parts) CreateColoredCustomer(Material shared)
        {
            MeshRenderer[] parts = null;
            Customer customer = TestWorld.Create<Customer>("Test Customer", c =>
            {
                parts = Enumerable.Range(0, 3).Select(i =>
                {
                    GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    part.transform.SetParent(c.transform, false);
                    var partRenderer = part.GetComponent<MeshRenderer>();
                    partRenderer.sharedMaterial = shared;
                    return partRenderer;
                }).ToArray();
                TestWorld.SetField(c, "snowmanParts", parts);
            });
            return (customer, parts);
        }

        private static Material CreateSharedMaterial()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor(BaseColor, new Color(0.85f, 1f, 0.65f));
            return material;
        }

        private static Color PartColor(Renderer part)
        {
            Assert.IsTrue(part.HasPropertyBlock(), $"{part.name} : couleur posée par un property block.");
            var block = new MaterialPropertyBlock();
            part.GetPropertyBlock(block);
            return block.GetColor(BaseColor);
        }

        [Test]
        public void Customer_Spawn_PartsGetOneRandomColorWithSaturation35()
        {
            Material shared = CreateSharedMaterial();
            (_, MeshRenderer[] parts) = CreateColoredCustomer(shared);

            Color color = PartColor(parts[0]);
            Color.RGBToHSV(color, out _, out float saturation, out float value);
            Assert.AreEqual(0.35f, saturation, 0.01f, $"Saturation de 35 (couleur {color}).");
            Assert.AreEqual(1f, value, 0.01f, "Couleur claire, comme le material d'origine.");
            Assert.AreEqual(color, PartColor(parts[1]), "Les trois accessoires ont la même couleur.");
            Assert.AreEqual(color, PartColor(parts[2]));
            Object.DestroyImmediate(shared);
        }

        [Test]
        public void Customer_Spawn_SharedMaterialUnchanged()
        {
            Material shared = CreateSharedMaterial();
            Color original = shared.GetColor(BaseColor);
            (_, MeshRenderer[] parts) = CreateColoredCustomer(shared);
            CreateColoredCustomer(shared);

            Assert.AreSame(shared, parts[0].sharedMaterial, "Pas d'instance de material.");
            Assert.AreEqual(original, shared.GetColor(BaseColor), "Le material partagé garde sa couleur : les clients déjà là ne changent pas.");
            Object.DestroyImmediate(shared);
        }

        [Test]
        public void Customer_Spawn_ColorsVaryBetweenCustomers()
        {
            Material shared = CreateSharedMaterial();
            Random.InitState(1234);
            int distinct = Enumerable.Range(0, 8)
                .Select(_ => PartColor(CreateColoredCustomer(shared).parts[0]))
                .Select(c => Mathf.RoundToInt(c.r * 50f) * 10000 + Mathf.RoundToInt(c.g * 50f) * 100 + Mathf.RoundToInt(c.b * 50f))
                .Distinct().Count();
            Assert.Greater(distinct, 4, "Chaque client tire sa couleur.");
            Object.DestroyImmediate(shared);
        }
    }
}
