using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ami.BroAudio;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Tasse jetée : elle vole dans la direction du regard, se brise sur le premier obstacle solide, ses débris s'effacent.</summary>
    public class ThrowableTests
    {
        private const int IgnoreRaycastLayer = 2;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly List<SoundID> played = new();
        private PlayerInteraction player;
        private Transform eye;
        private int breaks;
        private Vector3 breakPosition;

        [SetUp]
        public void SetUp()
        {
            TestWorld.Begin();
            player = TestWorld.CreatePlayer();
            eye = player.transform.Find("View");
            breaks = 0;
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

        private int DiscardSounds => played.Count(sound => sound.Equals(GameAudio.Sounds.DrinkDiscard));

        // ---------- Mise en place ----------

        private static Container CreateCupModel(Debris debris = null) => TestWorld.Create<Container>("Test Cup", cup =>
        {
            cup.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 0.25f;
            TestWorld.SetField(cup.gameObject.AddComponent<Throwable>(), "debrisPrefab", debris);
        });

        /// <summary>Une tasse tirée de la pile (elle ne retourne nulle part), déjà en main.</summary>
        private Throwable HoldCup(Debris debris = null, params IngredientData[] content)
        {
            Container model = CreateCupModel(debris);
            Carryable cup = Carryable.Spawn(model.GetComponent<Carryable>(), Vector3.zero, Quaternion.identity);
            Object.DestroyImmediate(model.gameObject);
            foreach (IngredientData item in content)
                Assert.IsTrue(cup.GetComponent<Container>().TryAdd(item));

            Assert.IsTrue(player.Hands.PickUp(cup));
            Throwable throwable = cup.GetComponent<Throwable>();
            throwable.Broke += broken =>
            {
                breaks++;
                breakPosition = broken.transform.position;
            };
            return throwable;
        }

        /// <summary>Une boîte dont la position est donnée par rapport au joueur.</summary>
        private void CreateBox(Vector3 offset, Vector3 size, bool trigger = false)
        {
            BoxCollider box = new GameObject("Test Box").AddComponent<BoxCollider>();
            box.transform.position = player.transform.position + offset;
            box.size = size;
            box.isTrigger = trigger;
            Physics.SyncTransforms();
        }

        // Un mur devant le joueur, sa face avant à cette distance de l'œil.
        private void CreateWall(float distance, bool trigger = false) =>
            CreateBox(new Vector3(0f, 0f, distance + 0.1f), new Vector3(10f, 10f, 0.2f), trigger);

        private float Forward(Vector3 position) => position.z - player.transform.position.z;

        // ---------- Vol ----------

        [UnityTest]
        public IEnumerator Throw_FliesTowardsTheView()
        {
            eye.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Throwable cup = HoldCup();

            player.Hands.Release();
            yield return new WaitForSeconds(0.4f);

            Vector3 travelled = cup.transform.position - eye.position;
            Assert.Greater(travelled.x, 2f, "Le joueur regarde vers +X : la tasse part par là.");
            Assert.Less(Mathf.Abs(travelled.z), 0.25f, "Elle rejoint l'axe du regard au lieu de rester décalée à droite.");
        }

        [UnityTest]
        public IEnumerator Throw_FollowsAnArcAndSpins()
        {
            Throwable cup = HoldCup();
            float start = cup.transform.position.y;
            float highest = start;
            Quaternion startRotation = cup.transform.rotation;
            float turned = 0f;

            player.Hands.Release();
            for (float time = 0f; time < 0.8f; time += Time.deltaTime)
            {
                highest = Mathf.Max(highest, cup.transform.position.y);
                turned = Mathf.Max(turned, Quaternion.Angle(startRotation, cup.transform.rotation));
                yield return null;
            }

            Assert.Greater(highest, start + 0.02f, "Elle monte d'abord un peu.");
            Assert.Less(cup.transform.position.y, start - 0.3f, "Puis la gravité la fait retomber.");
            Assert.Greater(turned, 45f, "Elle tourne sur elle-même.");
        }

        [Test]
        public void Throw_EmptiesTheHandsAtOnce()
        {
            Throwable cup = HoldCup();
            int emptied = 0;
            player.Hands.HeldChanged += held => emptied += held == null ? 1 : 0;

            player.Hands.Release();

            Assert.IsFalse(player.Hands.IsHolding, "Les mains sont libres aussitôt.");
            Assert.AreEqual(1, emptied);
            Assert.IsTrue(cup.IsFlying, "La tasse vole.");
            Assert.IsNull(cup.transform.parent, "Elle ne suit plus la caméra.");
        }

        [UnityTest]
        public IEnumerator Throw_KeepsTheContentInFlight()
        {
            Throwable cup = HoldCup(null, TestWorld.Ingredient("Wine"), TestWorld.Topping("Cream"));

            player.Hands.Release();
            yield return new WaitForSeconds(0.2f);

            Assert.IsTrue(cup != null, "La tasse vole encore.");
            Container content = cup.GetComponent<Container>();
            Assert.AreEqual(1, content.Ingredients.Count, "La boisson part avec la tasse.");
            Assert.AreEqual(1, content.Toppings.Count, "Les toppings aussi.");
        }

        // ---------- Bris ----------

        [UnityTest]
        public IEnumerator Throw_BreaksOnASolidObstacle_WithTheSound([Values(false, true)] bool filled)
        {
            CreateWall(3f);
            Throwable cup = filled ? HoldCup(null, TestWorld.Ingredient("Wine")) : HoldCup();

            player.Hands.Release();
            Assert.AreEqual(0, DiscardSounds, "Pas de son au lâcher.");

            yield return TestWorld.WaitFor(() => breaks > 0, 2f, "La tasse se brise sur le mur.");
            Assert.AreEqual(1, DiscardSounds, "Le son joue à l'impact, tasse vide ou pleine.");
            Assert.That(Forward(breakPosition), Is.InRange(2.5f, 3f), "Contre le mur, pas au travers.");

            yield return null;
            Assert.IsTrue(cup == null, "La tasse entière a disparu.");
            Assert.AreEqual(1, breaks, "Elle ne se brise qu'une fois.");
        }

        [UnityTest]
        public IEnumerator Throw_AgainstAWall_BreaksOnThePlayersSide()
        {
            // La main (à 0,5 m de l'œil) dépasse de l'autre côté du mur.
            CreateWall(0.25f);
            HoldCup();

            player.Hands.Release();
            yield return null;

            Assert.AreEqual(1, breaks, "Collé au mur : elle se brise tout de suite.");
            Assert.Less(Forward(breakPosition), 0.25f, "Du côté du joueur.");
        }

        [UnityTest]
        public IEnumerator Throw_GoesThroughTriggers()
        {
            CreateWall(1.5f, trigger: true);
            CreateWall(3f);
            HoldCup();

            player.Hands.Release();
            yield return TestWorld.WaitFor(() => breaks > 0, 2f);

            Assert.Greater(Forward(breakPosition), 2.5f, "Les objets posés (triggers) ne l'arrêtent pas.");
        }

        [UnityTest]
        public IEnumerator Throw_NeverBreaksOnThePlayer()
        {
            player.gameObject.AddComponent<CharacterController>().radius = 0.55f;
            CreateWall(4f);
            HoldCup();
            float wall = player.transform.position.z + 4f;

            player.Hands.Release();
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(0, breaks, "Pas de bris en quittant la main, à l'intérieur de la capsule du joueur.");

            // Le joueur court dans sa propre tasse.
            player.transform.position += Vector3.forward * 1.8f;
            Physics.SyncTransforms();
            yield return TestWorld.WaitFor(() => breaks > 0, 2f);
            Assert.Greater(breakPosition.z, wall - 0.5f, "Elle continue jusqu'au mur.");
        }

        [UnityTest]
        public IEnumerator Throw_Lost_DisappearsWithoutBreaking()
        {
            Throwable cup = HoldCup();
            TestWorld.SetField(cup, "maxFlightTime", 0.3f);

            player.Hands.Release();
            yield return null;
            Assert.IsTrue(cup != null, "Elle vole d'abord.");
            yield return TestWorld.WaitFor(() => cup == null, 1f, "Perdue dehors : elle finit par disparaître.");

            Assert.AreEqual(0, breaks);
            Assert.AreEqual(0, DiscardSounds);
        }

        [UnityTest]
        public IEnumerator Throw_DestroyedInFlight_NoError()
        {
            CreateWall(3f);
            Throwable cup = HoldCup();
            player.Hands.Release();
            yield return null;

            Assert.IsTrue(cup != null && cup.IsFlying);
            Object.DestroyImmediate(cup.gameObject);
            // Une exception ferait échouer le test.
            yield return new WaitForSeconds(0.6f);

            Assert.AreEqual(0, breaks);
        }

        // ---------- Ce qui n'est pas jeté ----------

        [UnityTest]
        public IEnumerator Release_CupWithAHome_GoesBack()
        {
            Container cup = CreateCupModel();
            Vector3 home = cup.transform.position;
            Carryable carryable = cup.GetComponent<Carryable>();
            player.Hands.PickUp(carryable);

            player.Hands.Release();
            Assert.IsFalse(cup.GetComponent<Throwable>().IsFlying, "Une tasse de la scène n'est pas lancée.");

            yield return TestWorld.WaitFor(() => !carryable.IsReturning, 1f);
            Assert.Less(Vector3.Distance(home, cup.transform.position), 0.001f, "Elle retourne à sa place.");
        }

        [UnityTest]
        public IEnumerator Serve_DoesNotThrow()
        {
            Customer customer = TestWorld.Create<Customer>("Test Customer", c => c.gameObject.AddComponent<CapsuleCollider>());
            customer.Begin(new CustomerOrder(new[] { new OrderedDrink(TestWorld.Recipe("Mulled Wine"), Array.Empty<ToppingData>()) }),
                Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);
            customer.TakeOrder();
            Throwable cup = HoldCup(null, TestWorld.Ingredient("Wine"));

            customer.Serve(cup.GetComponent<Container>());
            yield return null;

            Assert.IsTrue(cup == null, "Servie : elle disparaît sur place.");
            Assert.AreEqual(0, breaks);
            Assert.AreEqual(0, DiscardSounds);
        }

        // ---------- Débris ----------

        // Trois cubes physiques, comme le prefab des morceaux de tasse. Sans gravité : le modèle reste en place, seule sa copie tombe.
        private static Debris CreateDebrisModel(Material fade) => TestWorld.Create<Debris>("Test Debris", debris =>
        {
            TestWorld.SetField(debris, "fadeMaterial", fade);
            TestWorld.SetField(debris, "restDuration", 0.4f);
            TestWorld.SetField(debris, "fadeDuration", 0.4f);
            for (int i = 0; i < 3; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = $"Shard {i}";
                shard.layer = IgnoreRaycastLayer;
                shard.transform.SetParent(debris.transform, false);
                shard.transform.localPosition = new Vector3((i - 1) * 0.12f, 0f, 0f);
                shard.transform.localScale = Vector3.one * 0.1f;
                shard.AddComponent<Rigidbody>().useGravity = false;
            }
        }, new Vector3(0f, -500f, 0f));

        /// <summary>Brise une tasse contre un mur à 2 m et rend ses débris.</summary>
        private IEnumerator BreakACup(Material fade, Action<Debris> found)
        {
            Debris model = CreateDebrisModel(fade);
            CreateWall(2f);
            CreateBox(new Vector3(0f, -1.5f, 0f), new Vector3(10f, 0.2f, 10f));
            HoldCup(model);
            player.Hands.Release();
            yield return TestWorld.WaitFor(() => breaks > 0, 2f);

            Debris debris = Object.FindObjectsByType<Debris>().SingleOrDefault(d => d != model);
            Assert.IsNotNull(debris, "La tasse brisée laisse des débris.");
            foreach (Rigidbody shard in debris.GetComponentsInChildren<Rigidbody>())
                shard.useGravity = true;
            found(debris);
        }

        private static Material CreateFadeMaterial() => new(Shader.Find("Universal Render Pipeline/Lit"));

        private static float Alpha(Renderer shard)
        {
            var block = new MaterialPropertyBlock();
            shard.GetPropertyBlock(block);
            return block.HasColor(BaseColor) ? block.GetColor(BaseColor).a : 1f;
        }

        [UnityTest]
        public IEnumerator Break_LeavesDebrisThatFall()
        {
            Debris debris = null;
            yield return BreakACup(CreateFadeMaterial(), d => debris = d);

            Assert.Less(Vector3.Distance(breakPosition, debris.transform.position), 0.05f, "Les morceaux apparaissent là où elle se brise.");
            Rigidbody[] shards = debris.GetComponentsInChildren<Rigidbody>();
            Assert.AreEqual(3, shards.Length);
            float start = shards.Average(shard => shard.position.y);
            yield return new WaitForSeconds(0.35f);
            Assert.Less(shards.Average(shard => shard.position.y), start - 0.1f, "Ils tombent.");
            Assert.IsTrue(shards.All(shard => Forward(shard.position) < 2f), "Ils restent du côté du joueur.");
        }

        [UnityTest]
        public IEnumerator Debris_RestThenFadeThenDisappear()
        {
            Material fade = CreateFadeMaterial();
            Debris debris = null;
            yield return BreakACup(fade, d => debris = d);
            Renderer shard = debris.GetComponentInChildren<Renderer>();

            yield return new WaitForSeconds(0.2f);
            Assert.AreNotEqual(fade, shard.sharedMaterial, "Au repos : le matériau de la tasse, opaque.");
            Assert.AreEqual(1f, Alpha(shard));

            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(fade, shard.sharedMaterial, "Le fondu utilise le matériau transparent.");
            float early = Alpha(shard);
            Assert.That(early, Is.InRange(0.01f, 0.99f));
            yield return new WaitForSeconds(0.1f);
            Assert.Less(Alpha(shard), early, "De plus en plus transparent.");

            yield return TestWorld.WaitFor(() => debris == null, 1f, "Puis les débris disparaissent.");
        }

        [UnityTest]
        public IEnumerator Debris_DoNotBlockThePlayer()
        {
            CharacterController body = player.gameObject.AddComponent<CharacterController>();
            body.radius = 0.5f;
            body.height = 2f;
            body.stepOffset = 0f;
            Debris debris = null;
            yield return BreakACup(CreateFadeMaterial(), d => debris = d);

            // Un morceau fixe juste devant le joueur : il le traverse.
            Rigidbody shard = debris.GetComponentInChildren<Rigidbody>();
            shard.isKinematic = true;
            shard.transform.position = player.transform.position + Vector3.forward * 0.8f;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();

            float start = player.transform.position.z;
            for (int i = 0; i < 10; i++)
                body.Move(Vector3.forward * 0.1f);

            Assert.Greater(player.transform.position.z - start, 0.95f, "Les débris n'arrêtent pas le joueur.");
        }

        [UnityTest]
        public IEnumerator Debris_DestroyedDuringTheFade_NoError()
        {
            Debris debris = null;
            yield return BreakACup(CreateFadeMaterial(), d => debris = d);
            yield return new WaitForSeconds(0.5f);

            Object.DestroyImmediate(debris.gameObject);
            // Une exception ferait échouer le test.
            yield return new WaitForSeconds(0.5f);
        }
    }
}
