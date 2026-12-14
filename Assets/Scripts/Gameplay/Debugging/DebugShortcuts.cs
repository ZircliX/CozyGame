using System.Collections.Generic;
using CozyGame.Core;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Debugging
{
    /// <summary>
    /// Raccourcis de debug (éditeur et development builds seulement, désactivables dans <see cref="GameMetrics"/>) :
    /// installés tout seuls au lancement, ils agissent sur la scène chargée. F1 affiche la liste.
    /// Les méthodes publiques font la même chose que les touches.
    /// </summary>
    public class DebugShortcuts : MonoBehaviour
    {
        public const float FastTimeScale = 4f;

        private static readonly string[] Help =
        {
            "F1  Show / hide these shortcuts",
            "F2  +10 reputation (Shift: +100)",
            "F3  Reach the next reputation level",
            "F4  Open the stand / close it now / next day",
            "F5  Call a customer now",
            "F6  Serve the current customer perfectly",
            "F7  Time x1 / x" + FastTimeScale,
            "F9  Unlock everything",
        };

        private bool showHelp;
        private string message;
        private float messageUntil;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            GameMetrics metrics = GameMetrics.Global;
            if (metrics != null && !metrics.DebugShortcuts)
                return;

            var host = new GameObject(nameof(DebugShortcuts));
            DontDestroyOnLoad(host);
            host.AddComponent<DebugShortcuts>();
        }
#endif

        private void OnDestroy() => Time.timeScale = 1f;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            bool shift = keyboard.shiftKey.isPressed;
            if (keyboard.f1Key.wasPressedThisFrame)
                showHelp = !showHelp;
            if (keyboard.f2Key.wasPressedThisFrame)
                GiveReputation(shift ? 100 : 10);
            if (keyboard.f3Key.wasPressedThisFrame)
                ReachNextLevel();
            if (keyboard.f4Key.wasPressedThisFrame)
                AdvanceDay();
            if (keyboard.f5Key.wasPressedThisFrame)
                CallCustomer();
            if (keyboard.f6Key.wasPressedThisFrame)
                ServeCurrentCustomer();
            if (keyboard.f7Key.wasPressedThisFrame)
                ToggleFastTime();
            if (keyboard.f9Key.wasPressedThisFrame)
                UnlockEverything();
        }

        /// <summary>Ajoute de la réputation, même le jour du tutoriel (où le service n'en rapporte pas).</summary>
        public void GiveReputation(int amount)
        {
            if (!TryFind(out ReputationManager reputation))
                return;

            reputation.AddReputation(amount);
            Say($"+{amount} reputation ({reputation.Reputation})");
        }

        /// <summary>Juste assez de réputation pour le niveau suivant (et ses déblocages).</summary>
        public void ReachNextLevel()
        {
            if (!TryFind(out ReputationManager reputation) || reputation.Table == null)
                return;

            ReputationLevel[] levels = reputation.Table.Levels;
            int next = reputation.Level + 1;
            if (next >= levels.Length)
            {
                Say("Already at the last level");
                return;
            }

            GiveReputation(Mathf.Max(1, levels[next].RequiredReputation - reputation.Reputation));
        }

        /// <summary>Atteint le dernier niveau : tout est débloqué.</summary>
        public void UnlockEverything()
        {
            if (!TryFind(out ReputationManager reputation) || reputation.Table == null || reputation.Table.Levels.Length == 0)
                return;

            int missing = reputation.Table.Levels[^1].RequiredReputation - reputation.Reputation;
            if (missing > 0)
                GiveReputation(missing);
            Say("Everything unlocked");
        }

        /// <summary>Stand fermé : l'ouvre. Ouvert : le ferme (dès que le client présent est servi). Récap : jour suivant.</summary>
        public void AdvanceDay()
        {
            if (!TryFind(out DayCycle day))
                return;

            switch (day.State)
            {
                case DayCycle.DayState.Closed:
                    day.OpenStand();
                    Say("Stand opened");
                    break;
                case DayCycle.DayState.Open:
                    day.CloseEarly();
                    Say("Closing after the current customer");
                    break;
                case DayCycle.DayState.Recap:
                    day.ConfirmRecap();
                    Say($"Day {day.Day}");
                    break;
            }
        }

        /// <summary>Fait venir un client tout de suite, s'il n'y en a pas déjà un.</summary>
        public void CallCustomer()
        {
            if (!TryFind(out CustomerManager customers))
                return;

            Say(customers.CallNextCustomerNow() ? "Customer called" : "A customer is already there");
        }

        /// <summary>Prend la commande du client à la fenêtre et lui sert exactement ce qu'il a commandé.</summary>
        public void ServeCurrentCustomer()
        {
            if (!TryFind(out CustomerManager customers) || customers.Current == null
                || customers.Current.State != Customer.CustomerState.Waiting)
            {
                Say("No customer waiting at the window");
                return;
            }

            Customer customer = customers.Current;
            customer.TakeOrder();
            foreach (OrderedDrink drink in new List<OrderedDrink>(customer.Order.Drinks))
            {
                if (drink.IsServed)
                    continue;

                var cupObject = new GameObject("Debug Cup");
                cupObject.SetActive(false);
                Container cup = cupObject.AddComponent<Container>();
                cupObject.SetActive(true);
                foreach (IngredientData ingredient in drink.Recipe.Ingredients)
                    cup.TryAdd(ingredient);
                foreach (ToppingData topping in drink.Toppings)
                    cup.TryAdd(topping);

                customer.Serve(cup);
                Destroy(cupObject);
            }

            Say("Customer served");
        }

        /// <summary>Accélère le temps (×4) ou le remet à la normale.</summary>
        public void ToggleFastTime()
        {
            Time.timeScale = Mathf.Approximately(Time.timeScale, 1f) ? FastTimeScale : 1f;
            Say($"Time x{Time.timeScale}");
        }

        private bool TryFind<T>(out T found) where T : Object
        {
            found = FindAnyObjectByType<T>();
            if (found == null)
                Say($"No {typeof(T).Name} in the scene");
            return found != null;
        }

        private void Say(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 2f;
            Debug.Log($"[Debug] {text}");
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14 };
            if (showHelp)
                GUI.Box(new Rect(10f, 10f, 360f, 22f * (Help.Length + 1)), "Debug shortcuts\n" + string.Join("\n", Help), style);

            if (message != null && Time.unscaledTime < messageUntil)
                GUI.Box(new Rect(10f, Screen.height - 40f, 360f, 28f), message, style);
        }
    }
}
