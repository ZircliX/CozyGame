using System.Collections;
using System.Linq;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace CozyGame.Tests.PlayMode
{
    /// <summary>La boucle de jeu installée dans la scène de level design, dans les conditions réelles.</summary>
    public class LevelDesignSceneTests
    {
        private const string ScenePath = "Assets/Scenes/Gameplay_CookingTest_Level_Design.unity";

        // Le joueur collé au comptoir avant (bord à z ≈ 1.84, rayon du CharacterController ≈ 0.5).
        private const float CounterEyeZ = 1.3f;

        private DayCycle day;
        private CustomerManager customers;
        private ReputationManager reputation;
        private PlayerInteraction player;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            day = Object.FindAnyObjectByType<DayCycle>();
            customers = Object.FindAnyObjectByType<CustomerManager>();
            reputation = Object.FindAnyObjectByType<ReputationManager>();
            player = Object.FindAnyObjectByType<PlayerInteraction>();
        }

        [Test]
        public void Scene_IsWired()
        {
            Assert.AreEqual(1, Object.FindObjectsByType<DayCycle>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<CustomerManager>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<ReputationManager>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<OpenSign>().Length);
            Assert.IsTrue(reputation.IsUnlocked(TestWorld.Recipe("Mulled Wine")));

            UnlockGate[] gates = Object.FindObjectsByType<UnlockGate>(FindObjectsInactive.Include);
            Assert.AreEqual(8, gates.Length, "7 bacs de toppings + le Chauffe Lait.");
            Assert.IsTrue(gates.All(gate => !gate.gameObject.activeSelf), "Rien de tout ça n'est débloqué au départ.");

            Machine milkWarmer = Object.FindObjectsByType<Machine>(FindObjectsInactive.Include).Single(m => m.Data.name == "Milk Warmer");
            Assert.IsFalse(milkWarmer.gameObject.activeInHierarchy);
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
            TestWorld.SetField(day, "dayDuration", 3f);
            DayRecap recap = null;
            day.DayEnded += r => recap = r;
            OpenSign sign = Object.FindAnyObjectByType<OpenSign>();

            Assert.IsTrue(sign.CanInteract(player));
            sign.Interact(player);

            float elapsed = 0f;
            while (day.State != DayCycle.DayState.Recap)
            {
                Assert.Less(elapsed, 30f, "La journée aurait dû se terminer.");
                if (customers.Current != null && customers.Current.State == Customer.CustomerState.Waiting)
                    yield return TestWorld.ServeWholeOrder(customers.Current);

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
            var range = (float)TestWorld.GetField(player, "range");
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
