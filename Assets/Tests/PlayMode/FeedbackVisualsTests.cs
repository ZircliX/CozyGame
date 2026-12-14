using System.Collections;
using System.Linq;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Rendering;
using CozyGame.Gameplay.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>
    /// Retours visuels : contour de l'objet visé, balancement de l'objet tenu, toppings lisibles dans la tasse.
    /// </summary>
    public class FeedbackVisualsTests
    {
        private const string CupPath = "Assets/Project/Prefabs/Tasse.prefab";

        [SetUp]
        public void SetUp() => TestWorld.Begin();

        [TearDown]
        public void TearDown()
        {
            OutlineTargets.Clear();
            TestWorld.End();
        }

        // ---------- Contour ----------

        // Une tasse visable à 1,5 m devant le joueur : un cube (rendu + collider) et des particules (jamais entourées).
        private static (PlayerInteraction player, Container cup, Renderer body, Renderer particles) CreateAimedCup()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Container cup = TestWorld.CreateCup();
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(cup.transform, false);
            body.transform.localScale = Vector3.one * 0.3f;
            var steam = new GameObject("Steam", typeof(ParticleSystem));
            steam.transform.SetParent(cup.transform, false);
            cup.transform.position = player.transform.position + Vector3.forward * 1.5f;
            Physics.SyncTransforms();
            return (player, cup, body.GetComponent<Renderer>(), steam.GetComponent<Renderer>());
        }

        private static InteractionHighlight CreateHighlight(PlayerInteraction player) =>
            TestWorld.Create<InteractionHighlight>("Test Highlight", highlight => TestWorld.SetField(highlight, "player", player));

        [UnityTest]
        public IEnumerator Outline_AimedInteractable_IsOutlined()
        {
            (PlayerInteraction player, Container cup, Renderer body, Renderer particles) = CreateAimedCup();
            InteractionHighlight highlight = CreateHighlight(player);
            yield return null;
            yield return null;

            Assert.AreEqual(cup.gameObject, highlight.Target, "La tasse visée est la cible du contour.");
            CollectionAssert.Contains(OutlineTargets.Renderers.ToList(), body, "Son modèle est entouré.");
            CollectionAssert.DoesNotContain(OutlineTargets.Renderers.ToList(), particles, "Pas ses particules.");
        }

        [UnityTest]
        public IEnumerator Outline_NothingAimed_NothingOutlined()
        {
            (PlayerInteraction player, Container cup, _, _) = CreateAimedCup();
            InteractionHighlight highlight = CreateHighlight(player);
            yield return null;
            yield return null;
            Assert.IsNotEmpty(OutlineTargets.Renderers.ToList());

            cup.transform.position += Vector3.up * 10f;
            Physics.SyncTransforms();
            yield return null;

            Assert.IsNull(highlight.Target, "Plus rien n'est visé.");
            Assert.IsEmpty(OutlineTargets.Renderers.ToList(), "Le contour disparaît.");
        }

        [UnityTest]
        public IEnumerator Outline_ControlsLocked_NothingOutlined()
        {
            (PlayerInteraction player, _, _, _) = CreateAimedCup();
            var controlLock = player.gameObject.AddComponent<PlayerControlLock>();
            InteractionHighlight highlight = CreateHighlight(player);
            yield return null;
            yield return null;
            Assert.IsNotNull(highlight.Target);

            controlLock.Lock(this);
            yield return null;

            Assert.IsNull(highlight.Target, "Joueur figé par un overlay : pas de contour.");
            Assert.IsEmpty(OutlineTargets.Renderers.ToList());
        }

        [UnityTest]
        public IEnumerator Outline_HeldItem_NotOutlined()
        {
            (PlayerInteraction player, Container cup, _, _) = CreateAimedCup();
            InteractionHighlight highlight = CreateHighlight(player);
            yield return null;

            player.Hands.PickUp(cup.GetComponent<Carryable>());
            yield return null;
            yield return null;

            Assert.AreNotEqual(cup.gameObject, highlight.Target, "L'objet tenu n'est jamais entouré.");
        }

        // ---------- Balancement en main ----------

        private static IEnumerator Turn(Transform body, float degreesPerSecond, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                body.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Sway_TurningView_HeldItemLagsBehind_ThenSettles()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Transform holdPoint = (Transform)TestWorld.GetField(player.Hands, "holdPoint");
            Vector3 rest = holdPoint.localPosition;
            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());
            yield return null;

            yield return Turn(player.transform, 120f, 0.4f);
            Vector3 offset = holdPoint.localPosition - rest;
            Assert.Less(offset.x, -0.003f, $"Regard vers la droite : l'objet traîne à gauche (décalage {offset}).");
            Assert.LessOrEqual(offset.magnitude, 0.04f + 1e-4f, "Décalage borné.");

            yield return new WaitForSeconds(1f);
            Assert.Less(Vector3.Distance(holdPoint.localPosition, rest), 0.0005f, "Immobile : l'objet revient au repos.");
            Assert.Less(Quaternion.Angle(holdPoint.localRotation, Quaternion.identity), 0.1f, "Et son inclinaison aussi.");
        }

        [UnityTest]
        public IEnumerator Sway_Disabled_HoldPointStaysAtRest()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Transform holdPoint = (Transform)TestWorld.GetField(player.Hands, "holdPoint");
            Vector3 rest = holdPoint.localPosition;
            TestWorld.SetField(TestWorld.GetField(player.Hands, "sway"), "enabled", false);
            yield return null;

            yield return Turn(player.transform, 120f, 0.3f);
            Assert.AreEqual(rest, holdPoint.localPosition);
        }

        // ---------- Toppings dans la tasse ----------

        private static (GameObject visual, Transform point) AddTopping(string toppingName)
        {
            GameObject prefab = null;
#if UNITY_EDITOR
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CupPath);
#endif
            Assert.IsNotNull(prefab, "Tasse.prefab introuvable");
            GameObject cupObject = Object.Instantiate(prefab, new Vector3(0f, 200f, 0f), Quaternion.identity);
            var cup = cupObject.GetComponent<Container>();
            Assert.IsTrue(cup.TryAdd(TestWorld.Ingredient("Wine")));
            Assert.IsTrue(cup.TryAdd(TestWorld.Topping(toppingName)), $"{toppingName} ajouté");

            var points = (Transform[])TestWorld.GetField(cupObject.GetComponent<ContainerVisual>(), "toppingPoints");
            Transform point = points[0];
            Assert.AreEqual(1, point.childCount, "Un visuel de topping sur le premier emplacement.");
            return (point.GetChild(0).gameObject, point);
        }

        private static Bounds MeshBounds(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>().Where(r => r is MeshRenderer or SkinnedMeshRenderer).ToArray();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer meshRenderer in renderers)
                bounds.Encapsulate(meshRenderer.bounds);
            return bounds;
        }

        [Test]
        public void Topping_SmallVisual_ScaledUpToMinSize()
        {
            (GameObject visual, _) = AddTopping("Chocolate Shavings");
            Vector3 size = MeshBounds(visual).size;
            Assert.GreaterOrEqual(Mathf.Max(size.x, size.y, size.z), 0.1f - 0.002f, $"Copeaux agrandis (taille {size}).");
        }

        [TestCase("Chocolate Shavings")]
        [TestCase("Sugar Stars")]
        public void Topping_SunkenVisual_RestsOnTheDrink(string toppingName)
        {
            (GameObject visual, Transform point) = AddTopping(toppingName);
            Bounds bounds = MeshBounds(visual);
            float surface = point.position.y;
            Assert.GreaterOrEqual(bounds.max.y - surface, 0.015f - 0.001f, $"{toppingName} dépasse du liquide (haut à {bounds.max.y - surface:F3} m).");
            Assert.LessOrEqual(bounds.min.y - surface, 0.001f, $"{toppingName} ne flotte pas au-dessus (bas à {bounds.min.y - surface:F3} m).");
        }

        [Test]
        public void Topping_BigVisual_KeepsItsModel()
        {
            (GameObject visual, _) = AddTopping("Marshmallow");
            Assert.AreEqual(Vector3.one, visual.transform.localScale, "Taille du modèle.");
            Assert.AreEqual(Vector3.zero, visual.transform.localPosition, "Position du modèle.");
        }

        [TestCase("Candy Cane")]
        [TestCase("Cinnamon Stick")]
        public void Topping_DippedVisual_StaysDipped(string toppingName)
        {
            (GameObject visual, _) = AddTopping(toppingName);
            Assert.AreEqual(Vector3.zero, visual.transform.localPosition, "Trempe déjà dans la boisson et en dépasse : pas remonté.");
        }
    }
}
