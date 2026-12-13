using System;
using System.Text;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Debugging
{
    /// <summary>
    /// HUD de test de la cuisine : viseur, commandes, objet tenu, cible visée, état des machines et des récipients,
    /// journée, réputation, commande du client et récap de fin de journée (Entrée = « OK »).
    /// Outil de debug en attendant l'UI : à ne pas garder dans les scènes finales.
    /// </summary>
    public class CookingDebugHUD : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;

        private readonly StringBuilder text = new();
        private readonly StringBuilder recapText = new();
        private Machine[] machines = Array.Empty<Machine>();
        private Container[] containers = Array.Empty<Container>();
        private DayCycle dayCycle;
        private CustomerManager customers;
        private ReputationManager reputation;
        private float nextScan;
        private GUIStyle panelStyle;
        private GUIStyle crosshairStyle;

        private void Update()
        {
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.25f;
                machines = FindObjectsByType<Machine>();
                containers = FindObjectsByType<Container>();
                if (player == null)
                    player = FindAnyObjectByType<PlayerInteraction>();
                if (dayCycle == null)
                    dayCycle = FindAnyObjectByType<DayCycle>();
                if (customers == null)
                    customers = FindAnyObjectByType<CustomerManager>();
                if (reputation == null)
                    reputation = FindAnyObjectByType<ReputationManager>();
            }

            // « OK » du récap en attendant l'UI (le curseur est verrouillé pendant le jeu).
            Keyboard keyboard = Keyboard.current;
            if (dayCycle != null && dayCycle.State == DayCycle.DayState.Recap && keyboard != null
                && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                dayCycle.ConfirmRecap();

            BuildText();
            BuildRecapText();
        }

        private void BuildText()
        {
            text.Clear();
            text.AppendLine("Left click: interact   |   Right click: drop   |   Hold right click on a cup: remove toppings");
            text.AppendLine();
            AppendDay();

            if (player != null && player.Hands != null)
            {
                Carryable held = player.Hands.Held;
                text.Append("In hand: ").AppendLine(held != null ? Describe(held) : "nothing");
                text.Append("Target: ").AppendLine(player.TryGetTarget(out IInteractable target) ? $"{NameOf(target)} (left click)" : "-");

                if (player.HoldProgress > 0f)
                    text.AppendLine($"Hold: {Bar(player.HoldProgress)}");
            }

            foreach (Machine machine in machines)
            {
                if (machine == null)
                    continue;

                string state = machine.State switch
                {
                    Machine.MachineState.Empty => "empty - pour a bottle",
                    Machine.MachineState.Working => $"heating {Bar(machine.Progress)}",
                    _ => $"ready ({NameOf(machine.Content)}) - bring an empty cup",
                };
                text.AppendLine($"{Clean(machine.name)}: {state}");
            }

            foreach (Container container in containers)
            {
                if (container == null || !container.TryGetComponent(out Carryable carryable))
                    continue;

                string where = carryable.IsHeld ? "in hand"
                    : carryable.Slot != null ? $"on {Clean(carryable.Slot.name)}"
                    : "placed";
                text.AppendLine($"{Clean(container.name)} ({where}): {Content(container)}");
            }
        }

        private void AppendDay()
        {
            if (dayCycle != null)
            {
                text.Append($"Day {dayCycle.Day} - {dayCycle.Clock} - ").AppendLine(dayCycle.State switch
                {
                    DayCycle.DayState.Closed => "closed (click the Open sign to start)",
                    DayCycle.DayState.Open => "open",
                    DayCycle.DayState.Closing => "midnight - serving the last customer",
                    _ => "day over",
                });
            }

            if (reputation != null)
                text.AppendLine($"Reputation: {reputation.Reputation} (level {reputation.Level})");

            Customer customer = customers != null ? customers.Current : null;
            if (customer != null && customer.Order != null)
            {
                text.Append("Customer: ").AppendLine(customer.State switch
                {
                    Customer.CustomerState.Arriving => "arriving...",
                    Customer.CustomerState.Waiting when !customer.IsOrderTaken => "waiting (left click to talk)",
                    Customer.CustomerState.Waiting => "waiting (give a filled cup with left click)",
                    _ => "leaving",
                });

                foreach (OrderedDrink drink in customer.Order.Drinks)
                {
                    text.Append("  - ").Append(drink.Recipe != null ? drink.Recipe.DisplayName : "?");
                    if (drink.Toppings.Count > 0)
                        text.Append(" + ").Append(Join(drink.Toppings));
                    if (drink.IsServed)
                        text.Append($"   [served: {drink.Result.Score:+0;-0;0}, {(drink.Result.IsSuccess ? "success" : "failed")}]");
                    text.AppendLine();
                }
            }

            text.AppendLine();
        }

        private void BuildRecapText()
        {
            recapText.Clear();
            DayRecap recap = dayCycle != null && dayCycle.State == DayCycle.DayState.Recap ? dayCycle.LastRecap : null;
            if (recap == null)
                return;

            recapText.AppendLine($"END OF DAY {recap.Day}");
            recapText.AppendLine();
            recapText.AppendLine($"Customers served: {recap.CustomersServed}");
            recapText.AppendLine($"Drinks right: {recap.DrinksRight}   |   Drinks wrong: {recap.DrinksWrong}");
            recapText.AppendLine($"Score: {recap.TotalScore}   |   Reputation: {recap.ReputationGained:+0;-0;0} (total {recap.Reputation}, level {recap.Level})");
            recapText.AppendLine();
            recapText.AppendLine("Ingredients used:");
            if (recap.IngredientsUsed.Count == 0)
                recapText.AppendLine("  none");
            foreach (var pair in recap.IngredientsUsed)
                recapText.AppendLine($"  {NameOf(pair.Key)} x{pair.Value}");

            if (recap.NewUnlocks.Count > 0)
            {
                recapText.AppendLine();
                recapText.Append("Unlocked: ");
                for (int i = 0; i < recap.NewUnlocks.Count; i++)
                    recapText.Append(i > 0 ? ", " : string.Empty).Append(recap.NewUnlocks[i].DisplayName);
                recapText.AppendLine();
            }

            recapText.AppendLine();
            recapText.Append("Press Enter to start the next day");
        }

        private void OnGUI()
        {
            panelStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            crosshairStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };

            var crosshair = new Rect(Screen.width / 2f - 20f, Screen.height / 2f - 20f, 40f, 40f);
            GUI.color = Color.black;
            GUI.Label(new Rect(crosshair.x + 1f, crosshair.y + 1f, crosshair.width, crosshair.height), "+", crosshairStyle);
            GUI.color = Color.white;
            GUI.Label(crosshair, "+", crosshairStyle);

            var content = new GUIContent(text.ToString());
            float width = Mathf.Min(760f, Screen.width - 40f);
            float height = panelStyle.CalcHeight(content, width);
            GUI.Box(new Rect(10f, 10f, width + 20f, height + 20f), GUIContent.none);
            GUI.Label(new Rect(20f, 20f, width, height), content, panelStyle);

            if (recapText.Length == 0)
                return;

            var recapContent = new GUIContent(recapText.ToString());
            float recapWidth = Mathf.Min(520f, Screen.width - 40f);
            float recapHeight = panelStyle.CalcHeight(recapContent, recapWidth);
            var recapRect = new Rect((Screen.width - recapWidth) / 2f, (Screen.height - recapHeight) / 2f, recapWidth, recapHeight);
            var background = new Rect(recapRect.x - 15f, recapRect.y - 15f, recapRect.width + 30f, recapRect.height + 30f);
            // Deux boîtes superposées : un fond plus opaque, lisible par-dessus la scène.
            GUI.Box(background, GUIContent.none);
            GUI.Box(background, GUIContent.none);
            GUI.Label(recapRect, recapContent, panelStyle);
        }

        private static string Describe(Carryable item)
        {
            if (item.TryGetComponent(out Container container))
                return $"{Clean(item.name)} - {Content(container)}";

            return item.TryGetComponent(out Ingredient ingredient) ? NameOf(ingredient.Data) : Clean(item.name);
        }

        private static string Content(Container container)
        {
            if (container.IsEmpty)
                return "empty";

            var builder = new StringBuilder();
            builder.Append(container.Ingredients.Count > 0 ? Join(container.Ingredients) : "no drink");
            if (container.Toppings.Count > 0)
                builder.Append(" + toppings: ").Append(Join(container.Toppings));

            return builder.ToString();
        }

        private static string Join<T>(System.Collections.Generic.IReadOnlyList<T> items) where T : IngredientData
        {
            var builder = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
                builder.Append(i > 0 ? ", " : string.Empty).Append(NameOf(items[i]));

            return builder.ToString();
        }

        private static string NameOf(IngredientData data)
        {
            if (data == null)
                return "?";

            return string.IsNullOrEmpty(data.Name) ? data.name : data.Name;
        }

        private static string NameOf(IInteractable target) => target is Component component ? Clean(component.name) : "?";

        private static string Clean(string objectName) => objectName.Replace("(Clone)", string.Empty).Trim();

        private static string Bar(float progress)
        {
            int filled = Mathf.Clamp(Mathf.RoundToInt(progress * 10f), 0, 10);
            return $"[{new string('|', filled)}{new string('.', 10 - filled)}] {Mathf.RoundToInt(progress * 100f)}%";
        }
    }
}
