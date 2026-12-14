using System.Collections;
using System.Linq;
using CozyGame.Core;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Debugging;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Progression;
using CozyGame.Gameplay.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace CozyGame.Tests.PlayMode
{
    /// <summary>La scène de jeu (décor du level design + boucle de jeu + HUD), dans les conditions réelles.</summary>
    public class GameSceneTests
    {
        private const string ScenePath = "Assets/Scenes/ZircliX_Scene.unity";

        // Le joueur collé au comptoir avant (bord à z ≈ 1.84, rayon du CharacterController ≈ 0.5).
        private const float CounterEyeZ = 1.3f;

        private DayCycle day;
        private CustomerManager customers;
        private ReputationManager reputation;
        private PlayerInteraction player;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            TestWorld.BeginMetrics();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            day = Object.FindAnyObjectByType<DayCycle>();
            customers = Object.FindAnyObjectByType<CustomerManager>();
            reputation = Object.FindAnyObjectByType<ReputationManager>();
            player = Object.FindAnyObjectByType<PlayerInteraction>();
        }

        /// <summary>
        /// Décharge la scène de jeu : sinon sa boucle et son HUD restent ouverts pour les tests suivants,
        /// qui retrouveraient ses objets au lieu des leurs.
        /// </summary>
        [UnityTearDown]
        public IEnumerator UnloadScene()
        {
            Scene loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty Test Scene"));
            yield return SceneManager.UnloadSceneAsync(loaded);
            TestWorld.EndMetrics();
        }

        [Test]
        public void Scene_IsWired()
        {
            Assert.AreEqual(1, Object.FindObjectsByType<DayCycle>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<CustomerManager>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<ReputationManager>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<OpenSign>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<TutorialDay>().Length, "Le premier jour est le tutoriel.");
            Assert.AreEqual(1, Object.FindObjectsByType<StoreShutter>().Length, "Le store se baisse en fin de journée.");
            Assert.GreaterOrEqual(Object.FindObjectsByType<SteamVfx>(FindObjectsInactive.Include).Length, 2, "Fumée sur les machines.");
            Assert.IsTrue(reputation.IsUnlocked(TestWorld.Recipe("Mulled Wine")));

            UnlockGate[] gates = Object.FindObjectsByType<UnlockGate>(FindObjectsInactive.Include);
            Assert.AreEqual(16, gates.Length, "7 bacs de toppings + le Chauffe Lait + 8 ingrédients.");
            foreach (UnlockGate gate in gates)
            {
                var unlock = (UnlockableData)TestWorld.GetField(gate, "unlock");
                Assert.AreEqual(reputation.IsAvailable(unlock), gate.gameObject.activeSelf, $"{gate.name} : visible seulement une fois débloqué.");
            }
            Assert.IsTrue(gates.Any(gate => gate.gameObject.activeSelf), "Le vin du Mulled Wine est sur l'étagère dès le départ.");
            Assert.IsTrue(gates.Any(gate => !gate.gameObject.activeSelf), "Le reste attend son déblocage.");

            Machine milkWarmer = Object.FindObjectsByType<Machine>(FindObjectsInactive.Include).Single(m => m.Data.name == "Milk Warmer");
            Assert.IsFalse(milkWarmer.gameObject.activeInHierarchy);

            Assert.IsNotNull(player.GetComponent<PlayerControlLock>(), "Le joueur peut être figé par les overlays.");
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>().Length, "Les boutons du HUD ont besoin d'un EventSystem.");
            DrinkOrderView orders = Object.FindAnyObjectByType<DrinkOrderView>();
            Assert.IsNotNull(orders, "HUD absent.");
            Assert.IsNotNull(orders.GetComponentInParent<Canvas>(), "Le HUD est sous un Canvas.");
            Assert.IsNotNull(TestWorld.GetField(orders, "catalog"), "Catalogue d'UI non branché.");
            Assert.IsNotNull(Object.FindAnyObjectByType<DayCompleteView>());
            Assert.IsNotNull(Object.FindAnyObjectByType<RecipeBookView>());
            Assert.IsEmpty(Object.FindObjectsByType<CookingDebugHUD>(), "Le HUD de debug est désactivé.");
        }

        [Test]
        public void Scene_CustomerArrivesFromTheFront()
        {
            var window = (Transform)TestWorld.GetField(customers, "windowPoint");
            var path = (Transform[])TestWorld.GetField(customers, "arrivalPath");
            Assert.IsNotEmpty(path, "Le client contourne le décor par des points de passage.");
            Transform approach = path[^1];

            Assert.Less(Mathf.Abs(approach.position.x - window.position.x), 0.5f, "Il finit son approche dans l'axe de la fenêtre, pas de côté.");
            Assert.Greater(approach.position.z, window.position.z + 5f, "Il arrive de loin, en face du stand.");
        }

        [Test]
        public void Scene_CustomersAppearAndDisappearOutOfSight()
        {
            // Le joueur ne se cache pas la vue lui-même ; le relief visible du terrain cache, sa boîte invisible non.
            player.GetComponent<CharacterController>().enabled = false;
            foreach (MeshFilter terrain in GameObject.Find("LevelDesign").GetComponentsInChildren<MeshFilter>()
                         .Where(filter => filter.name.StartsWith("Terrain")))
            {
                var occluder = new GameObject("Test Terrain Occluder");
                occluder.transform.SetPositionAndRotation(terrain.transform.position, terrain.transform.rotation);
                occluder.transform.localScale = terrain.transform.lossyScale;
                occluder.AddComponent<MeshCollider>().sharedMesh = terrain.sharedMesh;
            }
            Physics.SyncTransforms();

            var window = (Transform)TestWorld.GetField(customers, "windowPoint");
            var spawn = (Transform)TestWorld.GetField(customers, "spawnPoint");
            var exit = (Transform)TestWorld.GetField(customers, "exitPoint");

            Assert.Greater(SightLinesFromTheStand(window.position), 0, "Contrôle : la fenêtre se voit depuis le stand.");
            Assert.AreEqual(0, SightLinesFromTheStand(spawn.position), $"Le client apparaît à la vue du joueur ({spawn.position}).");
            Assert.AreEqual(0, SightLinesFromTheStand(exit.position), $"Le client disparaît à la vue du joueur ({exit.position}).");
        }

        /// <summary>
        /// Lignes de vue dégagées entre les yeux du joueur (partout dans le stand) et un client debout au point donné,
        /// des pieds au sommet de la tête.
        /// </summary>
        private int SightLinesFromTheStand(Vector3 point)
        {
            const int occluders = ~(1 << 2); // Sans « Ignore Raycast » : boîtes invisibles du terrain.
            Vector3 start = ((Transform)TestWorld.GetField(player, "viewPoint")).position;
            int visible = 0;
            for (float dx = -2f; dx <= 2.01f; dx += 0.5f)
            for (float dz = -2f; dz <= 1.31f; dz += 0.5f)
            {
                Vector3 eye = start + new Vector3(dx, 0f, dz);
                if (Physics.CheckSphere(eye, 0.1f, occluders, QueryTriggerInteraction.Ignore))
                    continue;

                foreach (float height in new[] { 0.3f, 0.9f, 1.5f, 2.1f, 2.6f })
                {
                    if (!Physics.Linecast(eye, point + Vector3.up * height, occluders, QueryTriggerInteraction.Ignore))
                        visible++;
                }
            }

            return visible;
        }

        [UnityTest]
        public IEnumerator Scene_HeldCup_ShowsItsContentToThePlayer()
        {
            ItemSource cups = Object.FindObjectsByType<ItemSource>()
                .First(source => ((Carryable)TestWorld.GetField(source, "prefab")).GetComponent<Container>() != null);
            cups.Interact(player);
            yield return null;
            Assert.IsTrue(player.Hands.TryGetHeld(out Container cup));

            Transform eye = (Transform)TestWorld.GetField(player, "viewPoint");
            // L'ouverture de la tasse est son haut (+Y), tasse posée droite.
            Vector3 opening = cup.transform.up;
            Vector3 toEye = (eye.position - cup.transform.position).normalized;
            Assert.Less(Vector3.Angle(opening, toEye), 45f, "L'ouverture est tournée vers l'œil : on voit ce qu'il y a dedans.");

            // Le bord de la tasse est dans le champ de la caméra (écran 16:9) ; le bas peut sortir de l'écran, comme tout objet tenu.
            // Maillages seulement : la vapeur (particules) n'est pas la tasse.
            Bounds bounds = cup.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Vector3 rim = eye.InverseTransformPoint(bounds.center + opening * bounds.extents.y);
            float halfVertical = Camera.main.fieldOfView / 2f;
            float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;
            Assert.Greater(rim.z, 0f, "Tasse devant l'œil.");
            Assert.Less(Mathf.Atan2(Mathf.Abs(rim.y), rim.z) * Mathf.Rad2Deg, halfVertical, "Bord de la tasse à l'écran (hauteur).");
            Assert.Less(Mathf.Atan2(Mathf.Abs(rim.x), rim.z) * Mathf.Rad2Deg, halfHorizontal, "Bord de la tasse à l'écran (largeur).");
        }

        [Test]
        public void Scene_PotHasALiquidSurface()
        {
            Machine pot = Object.FindObjectsByType<Machine>().Single(m => m.Data.name == "Pot");
            MachineLiquid liquid = pot.GetComponentInChildren<MachineLiquid>();
            Assert.IsNotNull(liquid, "La marmite montre son contenu.");

            var surface = (Renderer)TestWorld.GetField(liquid, "liquid");
            Assert.IsNotNull(surface);
            Assert.IsFalse(surface.gameObject.activeSelf, "Marmite vide : pas de liquide.");

            surface.gameObject.SetActive(true);
            var lid = (Transform)TestWorld.GetField(pot.GetComponentInChildren<MachineLid>(), "lid");
            Bounds body = pot.GetComponentsInChildren<Renderer>().Where(r => r != surface && !r.transform.IsChildOf(lid))
                .Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Bounds inside = surface.bounds;
            Assert.IsTrue(body.Contains(inside.min) && body.Contains(inside.max), $"Le liquide {inside} est dans la marmite {body}.");
            Assert.Less(inside.max.y, body.max.y - 0.01f, "Sous le bord de la marmite.");
        }

        [Test]
        public void Scene_PotHasLid()
        {
            Machine pot = Object.FindObjectsByType<Machine>().Single(m => m.Data.name == "Pot");
            MachineLid lid = pot.GetComponentInChildren<MachineLid>();

            Assert.IsNotNull(lid, "La marmite a un couvercle animé.");
            Assert.IsNotNull(TestWorld.GetField(lid, "lid"), "Le couvercle à animer est renseigné.");
            Assert.IsTrue(lid.IsOpen, "Marmite vide : couvercle ouvert.");
        }

        [UnityTest]
        public IEnumerator Scene_SignAndCustomer_AreReachableFromTheCounter()
        {
            OpenSign sign = Object.FindAnyObjectByType<OpenSign>();
            AssertReachable(sign.GetComponentInChildren<Collider>(), sign);

            day.OpenStand();
            yield return TestWorld.WaitFor(() => customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting, 15f);

            AssertReachable(customers.Current.GetComponent<Collider>(), customers.Current);
        }

        [UnityTest]
        public IEnumerator Scene_PlaysADay()
        {
            TestWorld.SetMetric(nameof(GameMetrics.DayDuration), 3f);
            DayRecap recap = null;
            day.DayEnded += r => recap = r;
            OpenSign sign = Object.FindAnyObjectByType<OpenSign>();

            Assert.IsTrue(sign.CanInteract(player));
            sign.Interact(player);

            float elapsed = 0f;
            while (day.State != DayCycle.DayState.Recap)
            {
                Assert.Less(elapsed, 40f, "La journée aurait dû se terminer.");
                if (customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting)
                {
                    // « Talk » : le premier clic sur le client prend sa commande.
                    Assert.IsTrue(customers.Current.CanInteract(player));
                    customers.Current.Interact(player);
                    Assert.IsTrue(customers.Current.IsOrderTaken);
                    yield return TestWorld.ServeWholeOrder(customers.Current);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsNotNull(recap);
            Assert.GreaterOrEqual(recap.CustomersServed, 1);
            Assert.AreEqual(0, recap.DrinksWrong);

            day.ConfirmRecap();

            Assert.AreEqual(2, day.Day);
            Assert.AreEqual(DayCycle.DayState.Closed, day.State);
            Assert.IsTrue(sign.CanInteract(player));
        }

        /// <summary>
        /// Le rayon d'interaction, tiré depuis l'œil du joueur collé au comptoir face à la cible,
        /// touche d'abord la cible (rien ne la masque) et à portée.
        /// </summary>
        private void AssertReachable(Collider target, Component interactable)
        {
            float range = GameMetrics.Global.InteractionRange;
            var mask = (LayerMask)TestWorld.GetField(player, "interactionMask");
            float eyeHeight = ((Transform)TestWorld.GetField(player, "viewPoint")).position.y;
            // Le haut de la cible : c'est ce que le joueur vise (la tête du client dépasse de la fenêtre).
            Vector3 aim = target.bounds.center + Vector3.up * (target.bounds.extents.y * 0.5f);
            var eye = new Vector3(aim.x, eyeHeight, CounterEyeZ);

            bool hit = Physics.Raycast(eye, (aim - eye).normalized, out RaycastHit info, range, mask, QueryTriggerInteraction.Collide);

            Assert.IsTrue(hit, $"{interactable.name} hors de portée ({Vector3.Distance(eye, aim):0.00} m, portée {range} m).");
            Assert.IsTrue(info.collider.transform.IsChildOf(interactable.transform),
                $"Le rayon vers {interactable.name} touche d'abord {info.collider.name}.");
        }
    }
}
