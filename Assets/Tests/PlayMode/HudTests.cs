using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ami.BroAudio;
using CozyGame.Core;
using CozyGame.Gameplay.Audio;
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
        private TutorialDay tutorial;
        private GameObject hud;

        private readonly List<SoundID> played = new();

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            played.Clear();
            GameAudio.Played += OnPlayed;
        }

        [TearDown]
        public void TearDown()
        {
            GameAudio.Played -= OnPlayed;
            TestWorld.End();
        }

        private void OnPlayed(SoundID id) => played.Add(id);

        private int Played(SoundID id) => played.Count(sound => sound.Equals(id));

        /// <summary>
        /// Boucle de jeu (table : niveau 0 = Vin chaud, 10 = Cidre chaud + Jus de pomme chaud, 30 = Chantilly),
        /// joueur figeable (en l'air, son rayon ne touche rien), puis le HUD sous un Canvas cliquable.
        /// </summary>
        private void CreateWorld(float dayDuration = 300f, float twoDrinksChance = 0f, float firstCustomerDelay = 0f, bool withTutorial = false)
        {
            player = TestWorld.CreatePlayer();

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
                TestWorld.SetMetric(nameof(GameMetrics.FirstCustomerDelay), firstCustomerDelay);
                TestWorld.SetMetric(nameof(GameMetrics.DelayBetweenCustomers), 0.2f);
                // La pause avant la fermeture est testée dans DayCycleTests.
                TestWorld.SetMetric(nameof(GameMetrics.CloseDelayAfterLastCustomer), 0f);
                TestWorld.SetMetric(nameof(GameMetrics.TwoDrinksChance), twoDrinksChance);
                TestWorld.SetMetric(nameof(GameMetrics.MinToppingsPerDrink), 0);
                TestWorld.SetMetric(nameof(GameMetrics.MaxToppingsPerDrink), 0);

                TestWorld.SetMetric(nameof(GameMetrics.DayDuration), dayDuration);

                // Jour 1 = tutoriel seulement si le test le demande : les autres tests jouent des journées normales.
                if (withTutorial)
                {
                    tutorial = d.gameObject.AddComponent<TutorialDay>();
                    TestWorld.SetField(tutorial, "player", player);
                    TestWorld.SetField(tutorial, "recipe", TestWorld.Recipe("Mulled Wine"));
                }
            });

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
            Image fill = Find<Image>("Store Reputation Panel/Horizontal_Layout/Progress_Bar/Progress_Bar_Filled");
            Assert.AreEqual("1", Text("Store Reputation Panel/Horizontal_Layout/Level/Level_Text"), "La barre se remplit d'abord jusqu'au bout.");
            Assert.Less(fill.fillAmount, 0.9f, "Remplissage progressif.");

            yield return TestWorld.WaitFor(() => Text("Store Reputation Panel/Horizontal_Layout/Level/Level_Text") == "2", 2f, "Niveau suivant.");
            yield return TestWorld.WaitFor(() => Mathf.Abs(fill.fillAmount - 0.5f) < 0.01f, 2f, "20 points : à mi-chemin entre 10 et 30.");
        }

        [UnityTest]
        public IEnumerator Prompt_HeldCup_ShowsTheHoldAction()
        {
            CreateWorld();
            yield return null;
            Assert.IsFalse(Panel("Hold_Prompt_Panel").activeSelf);

            Carryable cup = Carryable.Spawn(TestWorld.CreateCup().GetComponent<Carryable>(), Vector3.zero, Quaternion.identity);
            player.Hands.PickUp(cup);
            yield return null;

            Assert.IsTrue(Panel("Hold_Prompt_Panel").activeSelf, "Objet en main : on dit ce que fait le clic droit maintenu.");
            Assert.AreEqual("Hold to throw away the cup", Text("Hold_Prompt_Panel/Interaction_Text"));
            Assert.AreEqual("Mouse_Right_Icon_0", Find<Image>("Hold_Prompt_Panel/Interaction_Icon").sprite.name, "Icône du clic droit.");
            AssertPromptLaidOut("Hold to throw away the cup", "Hold_Prompt_Panel");
            Assert.Less(ScreenRect(Find<RectTransform>("Hold_Prompt_Panel")).yMax, ScreenRect(Find<RectTransform>("Interaction_Panel")).yMin + 1f,
                "Sous la ligne du clic gauche.");

            player.Hands.Release();
            yield return null;
            Assert.IsFalse(Panel("Hold_Prompt_Panel").activeSelf);
        }

        [UnityTest]
        public IEnumerator Prompt_ReadyPotWithoutCup_ShowsTheHint()
        {
            CreateWorld();
            MachineData data = Object.Instantiate(TestWorld.Machine("Pot"));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", 0.1f);
            Machine pot = TestWorld.Create<Machine>("Test Pot", machine =>
            {
                TestWorld.SetField(machine, "data", data);
                machine.gameObject.AddComponent<BoxCollider>();
            });
            PlaceInSight(pot, 1.5f);

            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable);
            pot.Interact(player);
            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            yield return null;
            yield return null;

            Assert.IsTrue(Panel("Interaction_Panel").activeSelf, "Machine prête mais mains vides : on dit quoi faire.");
            Assert.AreEqual("Bring an empty cup", Text("Interaction_Panel/Interaction_Text"));
        }

        [UnityTest]
        public IEnumerator Prompt_IconAndText_LaidOutOnTheFirstFrame()
        {
            CreateWorld();
            Carryable template = TestWorld.CreateCup().GetComponent<Carryable>();
            template.transform.position = Vector3.down * 100f;
            ItemSource source = TestWorld.Create<ItemSource>("Test Source", s =>
            {
                TestWorld.SetField(s, "prefab", template);
                s.gameObject.AddComponent<BoxCollider>();
            });
            OpenSign sign = TestWorld.Create<OpenSign>("Test Sign", s =>
            {
                TestWorld.SetField(s, "dayCycle", day);
                s.gameObject.AddComponent<BoxCollider>();
            }, Vector3.down * 50f);

            PlaceInSight(source);
            yield return null;
            yield return null;
            AssertPromptLaidOut("Take");

            source.transform.position = Vector3.down * 80f;
            PlaceInSight(sign);
            yield return null;
            AssertPromptLaidOut("Open the stand");
        }

        /// <summary>L'icône est à gauche du texte, le texte a la largeur de son contenu, et les deux sont dans le panneau.</summary>
        private void AssertPromptLaidOut(string expected, string panelName = "Interaction_Panel")
        {
            Assert.IsTrue(Panel(panelName).activeSelf);
            TMP_Text text = Find<TMP_Text>($"{panelName}/Interaction_Text");
            Assert.AreEqual(expected, text.text);

            Rect panel = ScreenRect(Find<RectTransform>(panelName));
            Rect icon = ScreenRect(Find<RectTransform>($"{panelName}/Interaction_Icon"));
            Rect label = ScreenRect(text.rectTransform);
            float scale = text.canvas.scaleFactor;

            Assert.AreEqual(text.preferredWidth * scale, label.width, 1f, $"« {expected} » : largeur du texte à jour dès la première frame.");
            Assert.LessOrEqual(icon.xMax, label.xMin + 0.5f, "Icône à gauche du texte, sans chevauchement.");
            Assert.GreaterOrEqual(icon.xMin, panel.xMin - 0.5f, "Icône dans le panneau.");
            Assert.LessOrEqual(label.xMax, panel.xMax + 0.5f, "Texte dans le panneau.");
            Assert.AreEqual(Screen.width / 2f, (icon.xMin + label.xMax) / 2f, 2f, "Icône + texte centrés sous le viseur.");
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [UnityTest]
        public IEnumerator HoldRing_FillsWhileHoldingRightClick()
        {
            CreateWorld();
            TestWorld.SetMetric(nameof(GameMetrics.HoldDuration), 0.5f);
            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());
            yield return null;
            Assert.IsFalse(Panel("Hold_Ring").activeSelf);

            player.PressRelease();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Panel("Hold_Ring").activeSelf, "Clic droit maintenu : un cercle se remplit autour du viseur.");
            Assert.That(Find<Image>("Hold_Ring/Hold_Ring_Fill").fillAmount, Is.InRange(0.1f, 0.9f));

            player.EndRelease();
            yield return null;
            yield return null;
            Assert.IsFalse(Panel("Hold_Ring").activeSelf, "Relâché avant la fin : le cercle disparaît.");
            Assert.IsTrue(player.Hands.IsHolding);
        }

        [UnityTest]
        public IEnumerator Objective_HiddenOutsideTutorial()
        {
            CreateWorld();
            yield return null;
            Assert.IsFalse(Panel("Onboarding Panel").activeSelf, "Les missions ne servent qu'au tutoriel.");

            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Assert.IsFalse(Panel("Onboarding Panel").activeSelf);
        }

        [UnityTest]
        public IEnumerator Objective_ShowsTutorialMission()
        {
            CreateWorld(withTutorial: true);
            yield return null;
            Assert.IsTrue(Panel("Onboarding Panel").activeSelf);
            Assert.AreEqual("Open the stand", Text("Onboarding Panel/Onboarding_Text"));

            day.OpenStand();
            yield return null;
            Assert.AreEqual("Talk to the customer", Text("Onboarding Panel/Onboarding_Text"));

            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            customer.TakeOrder();
            yield return null;
            Assert.AreEqual("Pour the wine into the pot", Text("Onboarding Panel/Onboarding_Text"));

            customer.Serve(TestWorld.CreateCup(TestWorld.Recipe("Mulled Wine").Ingredients));
            yield return null;
            Assert.IsFalse(Panel("Onboarding Panel").activeSelf, "Tutoriel fini : plus de mission.");
        }

        [UnityTest]
        public IEnumerator Objective_IdlePlayer_ShowsMoveHint()
        {
            CreateWorld(withTutorial: true);
            TestWorld.SetField(hud.GetComponent<ObjectiveView>(), "moveHintDelay", 0.2f);
            yield return null;
            Assert.AreEqual("Open the stand", Text("Onboarding Panel/Onboarding_Text"));

            yield return TestWorld.WaitFor(() => Text("Onboarding Panel/Onboarding_Text").StartsWith("Move with"), 2f,
                "Joueur immobile : le bandeau rappelle comment se déplacer.");

            player.transform.position += Vector3.forward;
            yield return null;
            yield return null;
            Assert.AreEqual("Open the stand", Text("Onboarding Panel/Onboarding_Text"), "Le joueur a bougé : retour à la mission.");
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
        public IEnumerator Banner_TwoRecipes_ShowsBothInTurn_ThenOpensTheBookOnThem()
        {
            CreateWorld();
            NewRecipeBannerView banner = FastBanner();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;
            Assert.IsFalse(Panel("New_Recipe_Unlocked_Panel").activeSelf);

            reputation.AddReputation(10);
            yield return null;
            Assert.IsTrue(Panel("New_Recipe_Unlocked_Panel").activeSelf);
            Assert.AreEqual("Mulled Cider", Text("New_Recipe_Unlocked_Panel/New_Recipe_Item/New_Recipe_Text"));
            Assert.AreEqual("New Recipe Unlocked!", Text("New_Recipe_Unlocked_Panel/New_Recipe_Cover_Text"));
            Assert.IsFalse(book.IsOpen, "Le carnet attend la fin des annonces.");

            yield return TestWorld.WaitFor(() => Text("New_Recipe_Unlocked_Panel/New_Recipe_Item/New_Recipe_Text") == "Hot Apple Juice", 3f,
                "La deuxième recette suit la première.");
            yield return TestWorld.WaitFor(() => book.IsOpen, 3f, "Les annonces finies, le carnet s'ouvre.");
            Assert.IsFalse(Panel("New_Recipe_Unlocked_Panel").activeSelf);
            CollectionAssert.AreEquivalent(new[] { TestWorld.Recipe("Hot Cider"), TestWorld.Recipe("Hot Apple Juice") }, book.Highlighted,
                "Le carnet met en avant les recettes débloquées.");
            Assert.IsTrue(controlLock.IsLocked);

            book.Close();
            CollectionAssert.IsEmpty(book.Highlighted);
        }

        private NewRecipeBannerView FastBanner()
        {
            NewRecipeBannerView banner = hud.GetComponent<NewRecipeBannerView>();
            TestWorld.SetField(banner, "coverDuration", 0.1f);
            TestWorld.SetField(banner, "revealDuration", 0.15f);
            TestWorld.SetField(banner, "flyDuration", 0.3f);
            return banner;
        }

        [UnityTest]
        public IEnumerator Banner_GiftPopsIn_TextBelowIt_ThenTheIconAppears()
        {
            CreateWorld();
            FastBanner();
            TestWorld.SetField(hud.GetComponent<NewRecipeBannerView>(), "coverDuration", 0.6f);
            yield return null;

            reputation.AddReputation(10);
            yield return null;
            NewRecipeBannerView banner = hud.GetComponent<NewRecipeBannerView>();
            Transform cover = Find<Transform>("New_Recipe_Unlocked_Panel/New_Recipe_Cover_Item");
            var icon = (GameObject)TestWorld.GetField(banner, "icon");
            Assert.IsNotNull(icon, "Icône de la recette débloquée.");
            Assert.IsTrue(cover.gameObject.activeSelf);
            Assert.Less(cover.localScale.x, 0.9f, "Le cadeau surgit.");
            Assert.IsFalse(icon.activeSelf, "L'icône attend que le cadeau s'ouvre.");

            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1f, cover.localScale.x, 0.02f);
            Rect gift = ScreenRect((RectTransform)cover);
            Rect text = ScreenRect(Find<RectTransform>("New_Recipe_Unlocked_Panel/New_Recipe_Cover_Text"));
            Assert.LessOrEqual(text.yMax, gift.yMin + 1f, "Le texte est sous le cadeau, pas dessus.");
            Assert.Greater(Find<TMP_Text>("New_Recipe_Unlocked_Panel/New_Recipe_Cover_Text").alpha, 0.9f);

            yield return TestWorld.WaitFor(() => !cover.gameObject.activeSelf, 1f, "Le cadeau s'efface.");
            Assert.IsTrue(icon.activeSelf, "Puis l'icône apparaît.");
        }

        [UnityTest]
        public IEnumerator Banner_IconFliesToTheRecipeBook()
        {
            CreateWorld();
            FastBanner();
            yield return null;
            Vector3 book = Find<RectTransform>("Recipe Book Panel").position;

            reputation.AddReputation(10);
            Transform flying = null;
            yield return TestWorld.WaitFor(() => (flying = FindDeep(hud.transform, NewRecipeBannerView.FlyingIconName)) != null
                && flying.gameObject.activeInHierarchy, 2f, "L'icône de la recette s'envole.");
            float startDistance = Vector3.Distance(flying.position, book);

            float closest = startDistance;
            while (flying != null && flying.gameObject.activeInHierarchy)
            {
                closest = Mathf.Min(closest, Vector3.Distance(flying.position, book));
                yield return null;
            }

            Assert.Less(closest, startDistance * 0.3f, "Elle finit sa course sur le carnet, en bas à droite.");
        }

        [UnityTest]
        public IEnumerator Banner_Topping_Announced_BookStaysClosed()
        {
            CreateWorld();
            FastBanner();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;
            reputation.AddReputation(10);
            yield return TestWorld.WaitFor(() => book.IsOpen, 3f);
            book.Close();

            reputation.AddReputation(20);
            yield return null;
            Assert.IsTrue(Panel("New_Recipe_Unlocked_Panel").activeSelf);
            Assert.AreEqual("New Topping Unlocked!", Text("New_Recipe_Unlocked_Panel/New_Recipe_Cover_Text"));
            UiCatalog catalog = (UiCatalog)TestWorld.GetField(hud.GetComponent<NewRecipeBannerView>(), "catalog");
            Assert.AreEqual(catalog.NameOf(TestWorld.Topping("Cream")), Text("New_Recipe_Unlocked_Panel/New_Recipe_Item/New_Recipe_Text"));

            yield return TestWorld.WaitFor(() => !Panel("New_Recipe_Unlocked_Panel").activeSelf, 3f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(book.IsOpen, "Le carnet ne contient pas de toppings : il reste fermé.");
        }

        [UnityTest]
        public IEnumerator Banner_Tutorial_IntroducesMulledWine_AndOpensTheBook()
        {
            CreateWorld(withTutorial: true);
            FastBanner();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Assert.IsFalse(Panel("New_Recipe_Unlocked_Panel").activeSelf);

            customers.Current.TakeOrder();
            yield return null;
            Assert.IsTrue(Panel("New_Recipe_Unlocked_Panel").activeSelf);
            Assert.AreEqual("Mulled Wine", Text("New_Recipe_Unlocked_Panel/New_Recipe_Item/New_Recipe_Text"));

            yield return TestWorld.WaitFor(() => book.IsOpen, 3f, "Le carnet s'ouvre sur le vin chaud.");
            CollectionAssert.AreEqual(new[] { TestWorld.Recipe("Mulled Wine") }, book.Highlighted);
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
            yield return WaitForRecapOverlay();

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
            yield return WaitForRecapOverlay();

            AssertClickable(Find<Button>("Day_Complete_Overlay/Day_Complete_Button_Panel/Day_Complete_Button"));
        }

        /// <summary>Fin de journée : fondu au noir, puis le récap apparaît (et finit son animation d'apparition).</summary>
        private IEnumerator WaitForRecapOverlay()
        {
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            yield return TestWorld.WaitFor(() => Panel("Day_Complete_Overlay").activeSelf, 4f, "Le récap apparaît après le fondu.");
            yield return new WaitForSeconds(0.4f);
        }

        [UnityTest]
        public IEnumerator DayComplete_FadesToDarkThenShowsTheRecap()
        {
            CreateWorld(dayDuration: 0.3f, firstCustomerDelay: 100f);
            DayCompleteView view = hud.GetComponent<DayCompleteView>();
            TestWorld.SetField(view, "revealDelay", 0.5f);
            TestWorld.SetField(view, "fadeDuration", 0.3f);
            yield return null;
            Assert.IsFalse(Panel("Day_End_Fade").activeSelf);

            day.OpenStand();
            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            yield return null;
            Assert.IsTrue(Panel("Day_End_Fade").activeSelf, "L'écran fonce dès la fin de la journée.");
            Assert.IsFalse(Panel("Day_Complete_Overlay").activeSelf, "Le récap attend la fin du fondu (le store descend).");
            Assert.IsTrue(controlLock.IsLocked);

            yield return TestWorld.WaitFor(() => Panel("Day_Complete_Overlay").activeSelf, 2f);
            Assert.That(Find<CanvasGroup>("Day_End_Fade").alpha, Is.InRange(0.4f, 0.8f), "Noir transparent derrière le récap.");

            Find<Button>("Day_Complete_Overlay/Day_Complete_Button_Panel/Day_Complete_Button").onClick.Invoke();
            Assert.IsFalse(Panel("Day_Complete_Overlay").activeSelf);
            yield return TestWorld.WaitFor(() => !Panel("Day_End_Fade").activeSelf, 2f, "Journée suivante : l'écran s'éclaircit.");
        }

        [UnityTest]
        public IEnumerator OrderPanel_SlidesDownOnTalk_ThenUpOnceComplete()
        {
            CreateWorld();
            Transform farExit = new GameObject("Far Exit").transform;
            farExit.position = new Vector3(0f, 0f, 40f);
            TestWorld.SetField(customers, "exitPoint", farExit);
            DrinkOrderView view = hud.GetComponent<DrinkOrderView>();
            TestWorld.SetField(view, "slideDuration", 0.2f);
            TestWorld.SetField(view, "hideDelay", 0.3f);
            var panel = (RectTransform)Find<Transform>("Drink Order Panel");
            float restY = panel.anchoredPosition.y;

            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            customer.TakeOrder();
            yield return null;
            Assert.IsTrue(panel.gameObject.activeSelf);
            Assert.Greater(panel.anchoredPosition.y, restY + 1f, "Le ticket arrive d'en haut.");
            yield return TestWorld.WaitFor(() => Mathf.Abs(panel.anchoredPosition.y - restY) < 0.5f, 1f, "Il descend à sa place.");

            yield return TestWorld.ServeWholeOrder(customer);
            yield return null;
            Assert.IsTrue(panel.gameObject.activeSelf, "Le temps de voir les coches.");
            yield return TestWorld.WaitFor(() => !panel.gameObject.activeSelf, 2f, "Commande donnée : le ticket remonte et disparaît.");
            Assert.AreEqual(Customer.CustomerState.Leaving, customer.State, "Sans attendre que le client soit parti.");
            Assert.AreEqual(restY, panel.anchoredPosition.y, 0.5f, "Remis à sa place pour la commande suivante.");
        }

        [UnityTest]
        public IEnumerator OrderPanel_ResultMarksPopIn_AndTheTicketStaysAWhile()
        {
            CreateWorld();
            Transform farExit = new GameObject("Far Exit").transform;
            farExit.position = new Vector3(0f, 0f, 40f);
            TestWorld.SetField(customers, "exitPoint", farExit);
            var panel = (RectTransform)Find<Transform>("Drink Order Panel");

            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            // Pas de client suivant à la fenêtre : il rangerait le ticket.
            TestWorld.SetMetric(nameof(GameMetrics.DelayBetweenCustomers), 100f);
            yield return TestWorld.ServeWholeOrder(customer);
            yield return null;

            Transform[] marks = panel.GetComponentsInChildren<Transform>()
                .Where(t => t.name is "Result_Right" or "Result_Wrong").ToArray();
            Assert.IsNotEmpty(marks, "Les coches s'affichent.");
            Assert.IsTrue(marks.Any(mark => mark.localScale.x < 0.9f), "Elles apparaissent avec une animation.");

            yield return new WaitForSeconds(0.8f);
            foreach (Transform mark in marks)
                Assert.AreEqual(1f, mark.localScale.x, 0.02f, "Animation finie.");

            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(panel.gameObject.activeSelf, "Le ticket reste 2,5 s une fois la commande donnée.");
            yield return TestWorld.WaitFor(() => !panel.gameObject.activeSelf, 2f, "Puis il remonte.");
        }

        [UnityTest]
        public IEnumerator RecipeBook_CloseTakesTheClick_SectionsDoNotCollapse()
        {
            CreateWorld();
            // Un frame pour que la réputation débloque le Pot (niveau 0).
            yield return null;
            hud.GetComponent<RecipeBookView>().Toggle();
            yield return null;
            yield return null;

            AssertClickable(Find<Button>("Recipe_Book_Overlay/Close_Icon"));
            Transform[] headers = Panel("Recipe_Book_Overlay").GetComponentsInChildren<Transform>()
                .Where(child => child.name.StartsWith("Recipe_Book_Accordion_Item")).ToArray();
            Assert.AreEqual(2, headers.Length, "Une section par machine (Pot, Milk Warmer).");
            foreach (Transform header in headers)
                Assert.IsFalse(header.TryGetComponent(out Button button) && button.enabled && button.interactable,
                    $"{header.name} : les sections ne se replient plus.");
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

        // ---------- Sons du HUD ----------

        [UnityTest]
        public IEnumerator Sound_Talk_BubbleOpensWithTheOrder_ThenClosesOnTheNextAction()
        {
            CreateWorld();
            day.OpenStand();
            yield return WaitForWaitingCustomer();

            customers.Current.TakeOrder();
            yield return null;
            Assert.AreEqual(1, Played(GameAudio.Sounds.DialogueOpen), "La bulle s'ouvre.");
            Assert.AreEqual(1, Played(GameAudio.Sounds.OrderDisplay), "La commande apparaît.");
            Assert.AreEqual(0, Played(GameAudio.Sounds.DialogueClose));

            PlaceInSight(TestWorld.Create<Carryable>("Test Bottle", bottle => bottle.gameObject.AddComponent<BoxCollider>()));
            Assert.IsTrue(player.TryInteract());
            Assert.IsTrue(player.Hands.IsHolding);
            player.Hands.Release();
            yield return null;
            Assert.AreEqual(1, Played(GameAudio.Sounds.DialogueClose), "La bulle se ferme une seule fois.");
        }

        [UnityTest]
        public IEnumerator Sound_ServedDrinks_ResultJingleThenReputation()
        {
            CreateWorld(twoDrinksChance: 1f);
            day.OpenStand();
            yield return WaitForWaitingCustomer();
            Customer customer = customers.Current;
            customer.TakeOrder();
            yield return null;

            customer.Serve(TestWorld.CreateCup(customer.Order.Drinks[0].Recipe.Ingredients));
            yield return null;
            Assert.AreEqual(1, Played(GameAudio.Sounds.OrderResultGood), "Boisson réussie.");
            Assert.AreEqual(1, Played(GameAudio.Sounds.ReputationGain), "La réputation monte.");

            customer.Serve(TestWorld.CreateCup(TestWorld.Ingredient("Milk")));
            yield return null;
            Assert.AreEqual(1, Played(GameAudio.Sounds.OrderResultBad), "Boisson ratée.");
        }

        [UnityTest]
        public IEnumerator Sound_ReputationLoss()
        {
            CreateWorld();
            yield return null;
            reputation.AddReputation(5);
            reputation.AddReputation(-3);
            Assert.AreEqual(1, Played(GameAudio.Sounds.ReputationGain));
            Assert.AreEqual(1, Played(GameAudio.Sounds.ReputationLoss));
        }

        [UnityTest]
        public IEnumerator Sound_Unlocks_RecipeFanfare_OtherUnlockJingle()
        {
            CreateWorld();
            FastBanner();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;

            reputation.AddReputation(10);
            yield return null;
            Assert.AreEqual(1, Played(GameAudio.Sounds.RecipePopup), "Une annonce de recette, même pour deux recettes d'un coup.");
            yield return TestWorld.WaitFor(() => book.IsOpen, 3f);
            Assert.AreEqual(2, Played(GameAudio.Sounds.RecipePopup), "La seconde recette a aussi son annonce.");
            Assert.AreEqual(1, Played(GameAudio.Sounds.NotebookOpen), "Le carnet s'ouvre sur les recettes.");
            book.Close();

            reputation.AddReputation(20);
            yield return null;
            Assert.AreEqual(1, Played(GameAudio.Sounds.Unlock), "Topping débloqué.");
        }

        [UnityTest]
        public IEnumerator Sound_RecipeBook_OpenAndClose()
        {
            CreateWorld();
            RecipeBookView book = hud.GetComponent<RecipeBookView>();
            yield return null;

            book.Close();
            Assert.AreEqual(0, Played(GameAudio.Sounds.NotebookClose), "Déjà fermé : pas de son.");
            book.Toggle();
            book.Open();
            Assert.AreEqual(1, Played(GameAudio.Sounds.NotebookOpen), "Ouvert une fois.");
            book.Toggle();
            Assert.AreEqual(1, Played(GameAudio.Sounds.NotebookClose));
        }

        [UnityTest]
        public IEnumerator Sound_UiButton_Click()
        {
            CreateWorld();
            yield return null;
            UiButtonHover button = hud.GetComponentsInChildren<UiButtonHover>(true).FirstOrDefault();
            Assert.IsNotNull(button, "Le HUD a des boutons animés.");

            button.OnPointerClick(new PointerEventData(EventSystem.current));

            Assert.AreEqual(1, Played(GameAudio.Sounds.ButtonClick));
        }
    }
}
