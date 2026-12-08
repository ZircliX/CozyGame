using System;
using System.Text;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Debugging
{
    /// <summary>
    /// HUD de test de la cuisine : viseur, commandes, objet tenu, cible visée, état des machines et des récipients.
    /// Outil de debug : à ne pas garder dans les scènes finales.
    /// </summary>
    public class CookingDebugHUD : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;

        private readonly StringBuilder text = new();
        private Machine[] machines = Array.Empty<Machine>();
        private Container[] containers = Array.Empty<Container>();
        private float nextScan;
        private GUIStyle panelStyle;
        private GUIStyle crosshairStyle;

        private void Update()
        {
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.25f;
                machines = FindObjectsByType<Machine>(FindObjectsSortMode.None);
                containers = FindObjectsByType<Container>(FindObjectsSortMode.None);
                if (player == null)
                    player = FindFirstObjectByType<PlayerInteraction>();
            }

            BuildText();
        }

        private void BuildText()
        {
            text.Clear();
            text.AppendLine("Left click: interact   |   Right click: drop   |   Hold right click on a cup: remove toppings");
            text.AppendLine();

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
