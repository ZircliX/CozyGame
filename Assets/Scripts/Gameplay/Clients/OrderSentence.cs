using System.Collections.Generic;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Phrase dite par le client quand on prend sa commande (bulle de dialogue), en anglais comme le reste de l'UI :
    /// « Hello! I'd love a hot white chocolate with whipped cream and marshmallow, please. »
    /// Les noms affichés sont fournis par l'appelant (ceux de l'UI).
    /// </summary>
    public static class OrderSentence
    {
        public static string Build(IReadOnlyList<(string drink, IReadOnlyList<string> toppings)> drinks)
        {
            var parts = new List<string>();
            if (drinks != null)
            {
                foreach ((string drink, IReadOnlyList<string> toppings) in drinks)
                {
                    string name = Lower(drink);
                    string part = $"{Article(name)} {name}";
                    if (toppings != null && toppings.Count > 0)
                    {
                        var toppingNames = new List<string>(toppings.Count);
                        foreach (string topping in toppings)
                            toppingNames.Add(Lower(topping));

                        part += " with " + JoinWithAnd(toppingNames);
                    }

                    parts.Add(part);
                }
            }

            return parts.Count == 0 ? "Hello!" : $"Hello! I'd love {JoinWithAnd(parts)}, please.";
        }

        /// <summary>« a », « a, b », puis « and » devant le dernier : « a, b and c ».</summary>
        private static string JoinWithAnd(IReadOnlyList<string> items)
        {
            if (items.Count == 1)
                return items[0];

            var head = new string[items.Count - 1];
            for (int i = 0; i < head.Length; i++)
                head[i] = items[i];

            return $"{string.Join(", ", head)} and {items[items.Count - 1]}";
        }

        private static string Article(string name) =>
            name.Length > 0 && "aeiou".IndexOf(name[0]) >= 0 ? "an" : "a";

        private static string Lower(string text) => string.IsNullOrWhiteSpace(text) ? "drink" : text.Trim().ToLowerInvariant();
    }
}
