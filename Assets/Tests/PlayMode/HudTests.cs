using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Progression;
using CozyGame.Gameplay.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Le vrai HUD.prefab branché sur une petite boucle de jeu de test.</summary>
    public class HudTests
    {
        private const string HudPath = "Assets/Project/Prefabs/UI/Menus/HUD.prefab";

        private DayCycle day;
        private CustomerManager customers;
        private ReputationManager reputation;
        private PlayerControlLock controlLock;
        private PlayerInteraction player;
        private GameObject hud;

        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown() => TestWorld.End();

        /// <summary>
        /// Boucle de jeu (table : niveau 0 = Vin chaud, 10 = Cidre chaud + Jus de pomme chaud, 30 = Chantilly),
        /// joueur figeable (en l'air, son rayon ne touche rien), puis le HUD sous un Canvas cliquable.
        /// </summary>
        private void CreateWorld(float dayDuration = 300f, float twoDrinksChance = 0f, float firstCustomerDelay = 0f)
        {
            Customer template = TestWorld.Create<Customer>("Customer Template", c => c.gameObject.AddComponent<CapsuleCollider>());
            template.gameObject.SetActive(false);
            Transform point = new GameObject("Test Point").transform;
            ReputationTable table = TestWorld.CreateTable(
                new ReputationLevel(0, TestWorld.Machine("Pot"), TestWorld.Recipe("Mulled Wine")),
                new ReputationLevel(10, TestWorld.Recipe("Hot Cider"), TestWorld.Recipe("Hot Apple Juice")),
                new ReputationLevel(30, TestWorld.Topping("Cream")));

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
                TestWorld.SetField(customers, "orderSettings", new OrderSettings(twoDrinksChance, 0, 0));

                TestWorld.SetField(d, "dayDuration", dayDuration);
            });

            player = TestWorld.CreatePlayer();
            controlLock = player.gameObject.AddComponent<PlayerControlLock>();

            new GameObject("Test EventSystem", typeof(EventSystem));
            var canvas = new GameObject("Test Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Comme le « HUD Canvas » de la scène : le HUD est dessiné pour du 1920×1080, quelle que soit la taille de l'écran.
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
#if UNITY_EDITOR
            hud = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(HudPath), canvas.transform);
#endif
            Assert.IsNotNull(hud, "HUD.prefab introuvable");
        }

        private T Find<T>(string path) where T : Component
        {
            Transform child = hud.transform.Find(path);
            Assert.IsNotNull(child, $"{path} introuvable dans le HUD");
            return child.GetComponent<T>();
        }

        private GameObject Panel(string path) => Find<Transform>(path).gameObject;

        private string Text(string path) => Find<TMP_Text>(path).text;

        private IEnumerator WaitForWaitingCustomer()
        {
            yield return TestWorld.WaitFor(() => customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting);
            yield return null;
        }

        /// <summary>Ce que toucherait un clic au centre de <paramref name="target"/> (le premier objet d'UI sous le pointeur).</summary>
        private static GameObject UiUnderPointer(RectTransform target)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center)),
            };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            return results.Count > 0 ? results[0].gameObject : null;
        }

        private static void AssertClickable(Button button)
        {
            GameObject hit = UiUnderPointer((RectTransform)button.transform);
            Assert.IsNotNull(hit, $"Un clic sur {button.name} ne touche aucune UI.");
            Assert.AreSame(button, hit.GetComponentInParent<Button>(), $"Un clic sur {button.name} touche {hit.name}.");
            Assert.IsTrue(button.IsInteractable(), $"{button.name} n'accepte pas les clics.");
        }

        private static Transform FindDeep(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        /// <summary>Pose un objet devant l'œil du joueur, à <paramref name="distance"/> m : c'est ce qu'il vise.</summary>
        private T PlaceInSight<T>(T target, float distance = 1f) where T : Component
        {
            Transform eye = (Transform)TestWorld.GetField(player, "viewPoint");
            target.transform.position = eye.position + eye.forward * distance;
            Physics.SyncTransforms();
            return target;
        }

        private Transform[] OrderRows() =>
            Find<Transform>("Drink Order Panel").Cast<Transform>()
                .Where(row => row.gameObject.activeSelf && row.GetComponent<HorizontalLayoutGroup>() != null)
                .ToArray();

        [UnityTest]
        public IEnumerator Time_ShowsClock()
        {
            CreateWorld();
            yield return null;

            Assert.AreEqual("18:00", Text("Time Panel/Time_Text"));
        }

        [UnityTest]
        public IEnumerator Reputation_ShowsLevelAndProgress()
        {
            CreateWorld();
            yield return null;
            Assert.AreEqual("1", Text("Store Reputation Panel/Horizontal_Layout/Level/Level_Text"), "Niveau 0 affiché « 1 ».");

            reputation.AddReputation(20);
            yield return null;

            Assert.AreEqual("2", Text("Store Reputation Panel/Horizontal_Layout/Level/Level_Text"));
            Assert.AreEqual(0.5f, Find<Image>("Store Reputation Panel/Horizontal_Layout/Progress_Bar/Progress_Bar_Filled").fillAmount, 0.01f,
                "20 points : à mi-chemin entre 10 et 30.");
        }

        [UnityTest]
        public IEnumerator Objective_FollowsDayAndCustomer()
        {
            CreateWorld(firstCustomerDelay: 0.3f);
            yield return null;
            Assert.AreEqual("Open the stand", Text("Onboarding Panel/Onboarding_Text"));

            day.OpenStand();
            yield return null;
            Assert.AreEqual("Wait for a customer", Text("Onboarding Panel/Onboarding_Text"));

            yield return WaitForWaitingCustomer();
            Assert.AreEqual("Take the customer's order", Text("Onboarding Panel/Onboarding_Text"));

            customers.Current.TakeOrder();
            yield return null;
            Assert.AreEqual("Prepare the order", Text("Onboarding Panel/Onboarding_Text"));
        }

        [UnityTest]
        public IEnumerator Objective_AfterMidnight_ServeTheLastCustomer()
        {
            CreateWorld(dayDuration: 0.5f);
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            customers.Current.TakeOrder();

            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Closing);
            yield return null;

            Assert.AreEqual("Serve the last customer", Text("Onboarding Panel/Onboarding_Text"));
        }

        [UnityTest]
        public IEnumerator OrderPanel_NextCustomer_HiddenUntilTalk()
        {
            CreateWorld();
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Assert.IsFalse(Panel("Drink Order Panel").activeSelf, "Commande inconnue tant qu'on ne lui a pas parlé.");
            Assert.IsFalse(Panel("Dialogue_Box_Panel").activeSelf);

            Customer first = customers.Current;
            first.TakeOrder();
            yield return null;
            Assert.IsTrue(Panel("Drink Order Panel").activeSelf);
            Assert.AreEqual(1, OrderRows().Length);

            yield return TestWorld.ServeWholeOrder(first);
            yield return TestWorld.WaitFor(() => customers.Current != null && customers.Current != first
                && customers.Current.State == Customer.CustomerState.Waiting);
            yield return null;

            Assert.IsFalse(Panel("Drink Order Panel").activeSelf, "Client suivant : panneau caché jusqu'à son « Talk ».");
            Assert.IsFalse(Panel("Dialogue_Box_Panel").activeSelf);
        }

        [UnityTest]
        public IEnumerator OrderPanel_TwoDrinks_TwoRows()
        {
            CreateWorld(twoDrinksChance: 1f);
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            float oneRowHeight = ((RectTransform)Find<Transform>("Drink Order Panel")).rect.height;

            customers.Current.TakeOrder();
            yield return null;
            yield return null;

            Assert.AreEqual(2, OrderRows().Length);
            Assert.Greater(((RectTransform)Find<Transform>("Drink Order Panel")).rect.height, oneRowHeight,
                "Deux boissons : le panneau s'agrandit vers le bas.");
        }

        [UnityTest]
        public IEnumerator OrderPanel_ServedDrink_ShowsResult()
        {
            CreateWorld(twoDrinksChance: 1f);
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            customer.TakeOrder();
            yield return null;

            OrderedDrink firstDrink = customer.Order.Drinks[0];
            customer.Serve(TestWorld.CreateCup(firstDrink.Recipe.Ingredients));
            yield return null;

            Transform drinkItem = OrderRows()[0].GetChild(0);
            Assert.IsTrue(FindDeep(drinkItem, "Result_Right").gameObject.activeSelf, "Boisson réussie : coche.");
            Assert.IsFalse(FindDeep(drinkItem, "Result_Wrong").gameObject.activeSelf);
            Transform secondDrink = OrderRows()[1].GetChild(0);
            Assert.IsFalse(FindDeep(secondDrink, "Result_Right").gameObject.activeSelf, "Pas encore servie : aucune marque.");
            Assert.IsFalse(FindDeep(secondDrink, "Result_Wrong").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Dialogue_ShowsSentenceOnTalk()
        {
            CreateWorld();
            day.OpenStand();
            yield return WaitForWaitingCustomer();

            customers.Current.TakeOrder();
            yield return null;

            Assert.IsTrue(Panel("Dialogue_Box_Panel").activeSelf);
            StringAssert.StartsWith("Hello! I'd love a mulled wine", Text("Dialogue_Box_Panel/Dialogue_Text"));
        }

        [UnityTest]
        public IEnumerator Banner_TwoRecipes_ShowsBothInTurn()
        {
            CreateWorld();
            NewRecipeBannerView banner = hud.GetComponent<NewRecipeBannerView>();
            TestWorld.SetField(banner, "coverDuration", 0.1f);
            TestWorld.SetField(banner, "revealDuration", 0.2f);
            yield return null;
            Assert.IsFalse(Panel("New_Recipe_Unlocked_Panel").activeSelf);

            reputation.AddReputation(10);
            yield return null;
            Assert.IsTrue(Panel("New_Recipe_Unlocked_Panel").activeSelf);
            Assert.AreEqual("Mulled Cider", Text("New_Recipe_Unlocked_Panel/New_Recipe_Item/New_Recipe_Text"));

            yield return TestWorld.WaitFor(() => Text("New_Recipe_Unlocked_Panel/New_Recipe_Item/New_Recipe_Text") == "Hot Apple Juice", 2f,
                "La deuxième recette suit la première.");
            yield return TestWorld.WaitFor(() => !Panel("New_Recipe_Unlocked_Panel").activeSelf, 2f);
        }

        [UnityTest]
        public IEnumerator RecipeBook_ToggleLocksPlayer()
        {
            CreateWorld();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;
            Assert.IsFalse(Panel("Recipe_Book_Overlay").activeSelf);

            book.Toggle();
            Assert.IsTrue(Panel("Recipe_Book_Overlay").activeSelf);
            Assert.IsTrue(controlLock.IsLocked, "Carnet ouvert : joueur figé, curseur libre.");

            book.Toggle();
            Assert.IsFalse(Panel("Recipe_Book_Overlay").activeSelf);
            Assert.IsFalse(controlLock.IsLocked);
        }

        [UnityTest]
        public IEnumerator RecipeBook_ReopenedAfterUnlock_UpdatesCounts()
        {
            CreateWorld();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;

            book.Toggle();
            yield return null;
            Assert.IsTrue(BookHeaders().Contains("Pot (1/3)"), string.Join(" | ", BookHeaders()));
            Assert.IsTrue(BookHeaders().Contains("Milk Warmer (0/3)"));
            book.Toggle();

            reputation.AddReputation(10);
            book.Toggle();
            yield return null;

            Assert.IsTrue(BookHeaders().Contains("Pot (3/3)"), string.Join(" | ", BookHeaders()));
        }

        private string[] BookHeaders() =>
            Panel("Recipe_Book_Overlay").GetComponentsInChildren<TMP_Text>()
                .Where(text => text.name == "Recipe_Book_Accordion_Text")
                .Select(text => text.text)
                .ToArray();

        [UnityTest]
        public IEnumerator DayComplete_ShowsStatsAndNextDayConfirms()
        {
            CreateWorld(dayDuration: 0.5f, firstCustomerDelay: 100f);
            yield return null;
            Assert.IsFalse(Panel("Day_Complete_Overlay").activeSelf);

            day.OpenStand();
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            yield return null;

            Assert.IsTrue(Panel("Day_Complete_Overlay").activeSelf);
            Assert.AreEqual("Day 1 Complete", Text("Day_Complete_Overlay/Day_Complete_Title"));
            Assert.AreEqual("0", Text("Day_Complete_Overlay/Day_Complete_Customers/Day_Complete_Customers_Number"));
            Assert.AreEqual("0", Text("Day_Complete_Overlay/Day_Complete_Perfect_Orders/Day_Complete_Perfect_Orders_Number"));
            Assert.AreEqual("+ 0", Text("Day_Complete_Overlay/Day_Complete_Reputation/Day_Complete_Reputation_Number"));
            Assert.IsTrue(controlLock.IsLocked, "Récap : curseur libre pour cliquer sur « Next Day ».");

            Find<Button>("Day_Complete_Overlay/Day_Complete_Button_Panel/Day_Complete_Button").onClick.Invoke();

            Assert.AreEqual(2, day.Day);
            Assert.AreEqual(DayCycle.DayState.Closed, day.State);
            Assert.IsFalse(Panel("Day_Complete_Overlay").activeSelf);
            Assert.IsFalse(controlLock.IsLocked);
        }

        [UnityTest]
        public IEnumerator DayComplete_NextDayButton_TakesTheClick()
        {
            CreateWorld(dayDuration: 0.5f, firstCustomerDelay: 100f);
            day.OpenStand();
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            yield return null;

            AssertClickable(Find<Button>("Day_Complete_Overlay/Day_Complete_Button_Panel/Day_Complete_Button"));
        }

        [UnityTest]
        public IEnumerator RecipeBook_Buttons_TakeTheClick()
        {
            CreateWorld();
            // Un frame pour que la réputation débloque le Pot (niveau 0) : sa section est alors dépliable.
            yield return null;
            hud.GetComponent<RecipeBookView>().Toggle();
            yield return null;
            yield return null;

            AssertClickable(Find<Button>("Recipe_Book_Overlay/Close_Icon"));
            Button header = Panel("Recipe_Book_Overlay").GetComponentsInChildren<Button>()
                .First(button => button.name.StartsWith("Recipe_Book_Accordion_Item"));
            AssertClickable(header);
        }

        [UnityTest]
        public IEnumerator OrderPanel_Background_KeepsTheSheetProportions([Values(0f, 1f)] float twoDrinksChance)
        {
            CreateWorld(twoDrinksChance: twoDrinksChance);
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            customers.Current.TakeOrder();
            yield return null;
            yield return null;

            var panel = (RectTransform)Find<Transform>("Drink Order Panel");
            Image background = Find<Image>("Drink Order Panel/Background");
            Rect rect = background.rectTransform.rect;
            float sheetAspect = background.sprite.rect.width / background.sprite.rect.height;
            Vector2 drawn = rect.size;
            if (background.preserveAspect)
                drawn = rect.width / rect.height > sheetAspect ? new Vector2(rect.height * sheetAspect, rect.height) : new Vector2(rect.width, rect.width / sheetAspect);

            Assert.AreEqual(sheetAspect, drawn.x / drawn.y, 0.01f, $"Feuille dessinée en {drawn.x:0}×{drawn.y:0} : déformée.");
            Assert.GreaterOrEqual(drawn.x, panel.rect.width - 1f, "La feuille couvre toute la largeur du ticket.");
            Assert.GreaterOrEqual(drawn.y, panel.rect.height - 1f, "La feuille couvre toutes les lignes.");
            float panelBottom = panel.TransformPoint(panel.rect.min).y;
            float sheetBottom = background.rectTransform.TransformPoint(new Vector2(0f, rect.center.y - drawn.y / 2f)).y;
            Assert.AreEqual(panelBottom, sheetBottom, 1f, "Les trous de la feuille restent sous la dernière ligne.");
        }

        [UnityTest]
        public IEnumerator OrderPanel_ResultMark_SitsOnItsIcon()
        {
            // Une boisson sans topping : l'item occupe toute la ligne, l'icône reste centrée.
            CreateWorld();
            Transform farExit = new GameObject("Far Exit").transform;
            farExit.position = new Vector3(0f, 0f, 40f);
            TestWorld.SetField(customers, "exitPoint", farExit);
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            customer.TakeOrder();
            yield return null;
            customer.Serve(TestWorld.CreateCup(customer.Order.Drinks[0].Recipe.Ingredients));
            yield return null;
            yield return null;

            Transform item = OrderRows()[0].GetChild(0);
            var icon = (RectTransform)item.GetComponentInChildren<AspectRatioFitter>().transform;
            var mark = (RectTransform)FindDeep(item, "Result_Right");
            Assert.IsTrue(mark.gameObject.activeInHierarchy);

            Vector2 onIcon = icon.InverseTransformPoint(mark.TransformPoint(mark.rect.center));
            Assert.IsTrue(icon.rect.Contains(onIcon), $"La coche est à {onIcon} du centre de l'icône ({icon.rect.size}).");
            Assert.Greater(onIcon.x, icon.rect.center.x, "Coche en bas à droite de l'icône, comme sur la maquette.");
            Assert.Less(onIcon.y, icon.rect.center.y);
        }

        [UnityTest]
        public IEnumerator Dialogue_HidesAsSoonAsThePlayerActs()
        {
            CreateWorld();
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            customers.Current.TakeOrder();
            yield return null;
            Assert.IsTrue(Panel("Dialogue_Box_Panel").activeSelf);

            PlaceInSight(TestWorld.Create<Carryable>("Test Bottle", bottle => bottle.gameObject.AddComponent<BoxCollider>()));
            Assert.IsTrue(player.TryInteract(), "Le joueur prend la bouteille.");

            Assert.IsFalse(Panel("Dialogue_Box_Panel").activeSelf, "Première action en jeu : la bulle disparaît.");
        }

        [UnityTest]
        public IEnumerator Dialogue_TalkClick_ShowsTheSentence()
        {
            CreateWorld();
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = PlaceInSight(customers.Current, 1.5f);

            Assert.IsTrue(player.TryInteract(), "Clic « Talk » sur le client.");

            Assert.IsTrue(customer.IsOrderTaken);
            Assert.IsTrue(Panel("Dialogue_Box_Panel").activeSelf, "Le clic qui lui parle ne cache pas sa réponse.");
        }

        [UnityTest]
        public IEnumerator CupPanel_AimedCup_ShowsDrinkAndToppings()
        {
            CreateWorld();
            Container cup = TestWorld.CreateCup(TestWorld.Recipe("Mulled Wine").Ingredients);
            cup.TryAdd(TestWorld.Topping("Cream"));
            cup.gameObject.AddComponent<BoxCollider>();
            yield return null;
            Assert.IsFalse(Panel("Cup_Content_Panel").activeSelf, "Rien de visé : pas de panneau.");

            PlaceInSight(cup);
            yield return null;

            Assert.IsTrue(Panel("Cup_Content_Panel").activeSelf);
            Assert.AreEqual("Mulled Wine", Text("Cup_Content_Panel/Cup_Content_Title"));
            Assert.AreEqual("+ Whipped Cream", Text("Cup_Content_Panel/Cup_Content_Details"));

            cup.ClearToppings();
            yield return null;
            Assert.IsFalse(Panel("Cup_Content_Panel/Cup_Content_Details").activeSelf, "Sans topping, pas de deuxième ligne.");
        }

        [UnityTest]
        public IEnumerator CupPanel_EmptyOrUnknownMix_SaysWhatIsInside()
        {
            CreateWorld();
            Container cup = TestWorld.CreateCup();
            cup.gameObject.AddComponent<BoxCollider>();
            PlaceInSight(cup);
            yield return null;
            Assert.AreEqual("Empty cup", Text("Cup_Content_Panel/Cup_Content_Title"));

            cup.TryAdd(TestWorld.Ingredient("Milk"));
            cup.TryAdd(TestWorld.Ingredient("Sugar"));
            yield return null;
            Assert.AreEqual("Milk, Sugar", Text("Cup_Content_Panel/Cup_Content_Title"), "Mélange qui n'est pas une recette : ses ingrédients.");
        }
    }
}
