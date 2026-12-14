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
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>Les sons du jeu (Google Sheet « Cozy Game - Sound List ») joués aux bons moments.</summary>
    public class SoundTests
    {
        private readonly List<SoundID> played = new();

        private static GameSounds Sounds => GameAudio.Sounds;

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

        private int Count(SoundID id) => played.Count(sound => sound.Equals(id));

        private void AssertPlayed(SoundID id, string message) =>
            Assert.Greater(Count(id), 0, $"{message} (joués : {string.Join(", ", played.Select(sound => sound.ToString()))})");

        private void AssertNotPlayed(SoundID id, string message) => Assert.AreEqual(0, Count(id), message);

        // ---------- Objets en main ----------

        [TestCase("Wine", "bottle")]
        [TestCase("Sugar", "addition")]
        public void Pickup_Ingredient_PlaysItsKindOfSound(string ingredientName, string kind)
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            Ingredient item = TestWorld.CreateIngredient(TestWorld.Ingredient(ingredientName));

            player.Hands.PickUp(item.Carryable);

            AssertPlayed(kind == "bottle" ? Sounds.BottlePickup : Sounds.ToppingPickup, $"{ingredientName} pris en main.");
        }

        [Test]
        public void Pickup_ToppingAndCup_PlayTheirSounds()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Topping("Cream")).Carryable);
            AssertPlayed(Sounds.ToppingPickup, "Topping pris.");
            player.Hands.Release();

            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());
            AssertPlayed(Sounds.CupPickup, "Tasse prise.");
        }

        [Test]
        public void Release_FilledCup_DiscardsTheDrink()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateCup(TestWorld.Ingredient("Wine")).GetComponent<Carryable>());

            player.Hands.Release();

            AssertPlayed(Sounds.DrinkDiscard, "Boisson jetée.");
        }

        [Test]
        public void Release_EmptyCup_NoDiscard()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());

            player.Hands.Release();

            AssertNotPlayed(Sounds.DrinkDiscard, "Tasse vide : rien à jeter.");
        }

        [Test]
        public void Release_Bottle_ReturnsToItsPlace()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable);

            player.Hands.Release();

            AssertPlayed(Sounds.BottleReturn, "La bouteille repart à sa place.");
        }

        [Test]
        public void PlaceIn_Cup_PlaysCupPlace()
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            ItemSlot slot = TestWorld.Create<ItemSlot>("Test Counter");
            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());

            Assert.IsTrue(player.Hands.PlaceIn(slot));

            AssertPlayed(Sounds.CupPlace, "Tasse posée.");
        }

        // ---------- Toppings et ajouts dans la tasse ----------

        private void AddToCup(Container cup, IngredientData item)
        {
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(item).Carryable);
            played.Clear();
            cup.Interact(player);
        }

        [Test]
        public void AddToCup_Cream_SpraysCream()
        {
            Container cup = TestWorld.CreateCup(TestWorld.Ingredient("Wine"));
            AddToCup(cup, TestWorld.Topping("Cream"));

            AssertPlayed(Sounds.AddSound(TestWorld.Topping("Cream")), "Bombe de chantilly.");
            AssertNotPlayed(Sounds.ToppingAdd, "Pas le son générique.");
        }

        [TestCase("Marshmallow")]
        public void AddToCup_OtherTopping_DropsIn(string toppingName)
        {
            Container cup = TestWorld.CreateCup(TestWorld.Ingredient("Wine"));
            AddToCup(cup, TestWorld.Topping(toppingName));

            AssertPlayed(Sounds.ToppingAdd, "Topping qui tombe dans la tasse.");
        }

        [Test]
        public void AddToCup_Addition_DropsIn()
        {
            Container cup = TestWorld.CreateCup(TestWorld.Ingredient("Milk"));
            AddToCup(cup, TestWorld.Ingredient("Sugar"));

            AssertPlayed(Sounds.ToppingAdd, "Ajout versé dans la tasse.");
        }

        // ---------- Machines ----------

        private static Machine CreateMachine(string dataName, float workDuration)
        {
            MachineData data = Object.Instantiate(TestWorld.Machine(dataName));
            TestWorld.SetField(data, "<WorkDuration>k__BackingField", workDuration);
            return TestWorld.Create<Machine>($"Test {dataName}", machine => TestWorld.SetField(machine, "data", data));
        }

        [UnityTest]
        public IEnumerator Pot_PourThenFill_PlaysPourLoopAndFill()
        {
            Machine pot = CreateMachine("Pot", 0.3f);
            PlayerInteraction player = TestWorld.CreatePlayer();
            player.Hands.PickUp(TestWorld.CreateIngredient(TestWorld.Ingredient("Wine")).Carryable);

            pot.Interact(player);
            AssertPlayed(Sounds.BottlePour, "Bouteille versée.");
            AssertPlayed(pot.Data.WorkSound, "La marmite chauffe.");
            AssertNotPlayed(Sounds.BottleReturn, "Versée, pas lâchée.");

            yield return TestWorld.WaitFor(() => pot.State == Machine.MachineState.Ready);
            player.Hands.PickUp(TestWorld.CreateCup().GetComponent<Carryable>());
            pot.Interact(player);

            AssertPlayed(Sounds.CupFill, "Tasse remplie.");
        }

        [Test]
        public void MilkWarmer_Start_PlaysItsLoopWithoutPouring()
        {
            Machine warmer = CreateMachine("Milk Warmer", 5f);
            PlayerInteraction player = TestWorld.CreatePlayer();

            warmer.Interact(player);

            AssertPlayed(warmer.Data.WorkSound, "Le lait chauffe.");
            AssertNotPlayed(Sounds.BottlePour, "Pas de bouteille.");
        }

        [Test]
        public void Machines_HaveTheirOwnWorkSound()
        {
            Assert.IsTrue(TestWorld.Machine("Pot").WorkSound.IsValid(), "Boucle de la marmite.");
            Assert.IsTrue(TestWorld.Machine("Milk Warmer").WorkSound.IsValid(), "Boucle du chauffe-lait.");
            Assert.IsFalse(TestWorld.Machine("Pot").WorkSound.Equals(TestWorld.Machine("Milk Warmer").WorkSound));
        }

        // ---------- Clients ----------

        private static Customer CreateCustomer() =>
            TestWorld.Create<Customer>("Test Customer", customer => customer.gameObject.AddComponent<CapsuleCollider>());

        private static CustomerOrder MulledWineOrder() =>
            new(new[] { new OrderedDrink(TestWorld.Recipe("Mulled Wine"), new ToppingData[0]) });

        [UnityTest]
        public IEnumerator Customer_Walking_PlaysFootstepsThere_AndBack()
        {
            TestWorld.SetMetric(nameof(GameMetrics.CustomerMoveSpeed), 2f);
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), new Vector3(0f, 0f, 2f), Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);
            Assert.GreaterOrEqual(Count(Sounds.SnowmanStep), 2, "Des pas pendant la marche (1 s).");

            int arrivalSteps = Count(Sounds.SnowmanStep);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(arrivalSteps, Count(Sounds.SnowmanStep), "Immobile à la fenêtre : plus de pas.");

            customer.TakeOrder();
            customer.Serve(TestWorld.CreateCup(TestWorld.Recipe("Mulled Wine").Ingredients));
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Count(Sounds.SnowmanStep), arrivalSteps, "Et en repartant.");
        }

        [UnityTest]
        public IEnumerator Customer_Talk_PlaysItsVoice()
        {
            Customer customer = CreateCustomer();
            customer.Begin(MulledWineOrder(), Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => customer.State == Customer.CustomerState.Waiting);

            customer.TakeOrder();

            Assert.AreEqual(1, Count(Sounds.SnowmanTalk), "Le bonhomme parle quand on prend sa commande.");
        }

        [UnityTest]
        public IEnumerator Customer_RightDrink_IsHappy_WrongDrink_IsNot()
        {
            Customer happy = CreateCustomer();
            happy.Begin(MulledWineOrder(), Vector3.zero, Vector3.zero);
            Customer unhappy = CreateCustomer();
            unhappy.Begin(MulledWineOrder(), Vector3.zero, Vector3.zero);
            yield return TestWorld.WaitFor(() => happy.State == Customer.CustomerState.Waiting && unhappy.State == Customer.CustomerState.Waiting);
            happy.TakeOrder();
            unhappy.TakeOrder();

            happy.Serve(TestWorld.CreateCup(TestWorld.Recipe("Mulled Wine").Ingredients));
            Assert.AreEqual(1, Count(Sounds.SnowmanHappy));
            AssertNotPlayed(Sounds.SnowmanUnhappy, "Bonne boisson.");
            AssertNotPlayed(Sounds.DrinkDiscard, "Une tasse servie n'est pas jetée.");

            unhappy.Serve(TestWorld.CreateCup(TestWorld.Ingredient("Cider")));
            Assert.AreEqual(1, Count(Sounds.SnowmanUnhappy), "Mauvaise base : déçu.");
        }

        // ---------- Stand ----------

        [UnityTest]
        public IEnumerator Sign_OpeningTheStand_PlaysTheFlip_NotWhenItCloses()
        {
            DayCycle day = TestWorld.Create<DayCycle>("Test Loop", d => TestWorld.SetMetric(nameof(GameMetrics.DayDuration), 0.2f));
            OpenSign sign = TestWorld.Create<OpenSign>("Test Sign", s => TestWorld.SetField(s, "dayCycle", day));
            PlayerInteraction player = TestWorld.CreatePlayer();
            yield return null;
            Assert.AreEqual(0, Count(Sounds.SignFlip), "Rien avant l'ouverture.");

            sign.Interact(player);
            Assert.AreEqual(1, Count(Sounds.SignFlip), "La pancarte se retourne côté ouvert.");

            yield return TestWorld.WaitFor(() => day.State == DayCycle.DayState.Recap);
            day.ConfirmRecap();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, Count(Sounds.SignFlip), "Pas de son quand elle revient côté fermé.");
        }

        // ---------- Musique ----------

        [Test]
        public void Music_MenuScene_PlaysMenuMusic_OtherScenes_GameplayMusic()
        {
            Scene menu = SceneManager.CreateScene(GameMetrics.Global.MenuScene);
            try
            {
                GameAudio.PlayMusicFor(menu);
                AssertPlayed(Sounds.MenuMusic, "Scène du menu : musique du menu.");
            }
            finally
            {
                SceneManager.UnloadSceneAsync(menu);
            }

            GameAudio.PlayMusicFor(SceneManager.GetActiveScene());
            AssertPlayed(Sounds.GameplayMusic, "Scène de jeu (ou de test) : musique de partie.");
        }

        [UnityTest]
        public IEnumerator Music_SameSceneAgain_KeepsPlaying()
        {
            GameAudio.PlayMusicFor(SceneManager.GetActiveScene());
            yield return null;
            played.Clear();

            GameAudio.PlayMusicFor(SceneManager.GetActiveScene());

            AssertNotPlayed(Sounds.GameplayMusic, "La musique en cours n'est pas relancée (journée suivante).");
        }
    }
}
