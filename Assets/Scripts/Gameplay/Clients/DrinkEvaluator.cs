using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Barème du GDD. La base (boisson + ajouts dans la tasse) est juste si la tasse contient exactement
    /// les ingrédients de la recette, dans n'importe quel ordre : +10, sinon -10.
    /// Chaque topping demandé présent : +5, oublié : -5. Chaque topping non demandé (ou en double) : -5.
    /// </summary>
    public static class DrinkEvaluator
    {
        public const int BaseRight = 10;
        public const int BaseWrong = -10;
        public const int ToppingRight = 5;
        public const int ToppingWrong = -5;

        public static DrinkResult Evaluate(OrderedDrink ordered, IReadOnlyList<IngredientData> ingredients, IReadOnlyList<ToppingData> toppings)
        {
            if (ordered == null)
                throw new ArgumentNullException(nameof(ordered));

            bool baseCorrect = ordered.Recipe != null && IsSameBase(ordered.Recipe.Ingredients, ingredients);

            // Chaque topping demandé consomme une occurrence dans la tasse ; ce qui reste est en trop.
            var extra = toppings != null ? new List<ToppingData>(toppings) : new List<ToppingData>();
            var correct = new List<ToppingData>();
            var missing = new List<ToppingData>();
            foreach (ToppingData requested in ordered.Toppings)
            {
                if (extra.Remove(requested))
                    correct.Add(requested);
                else
                    missing.Add(requested);
            }

            int score = (baseCorrect ? BaseRight : BaseWrong)
                        + correct.Count * ToppingRight
                        + (missing.Count + extra.Count) * ToppingWrong;

            return new DrinkResult(ordered, baseCorrect, score, correct, missing, extra);
        }

        /// <summary>Mêmes ingrédients, avec le même nombre de chacun, dans n'importe quel ordre.</summary>
        public static bool IsSameBase(IReadOnlyList<IngredientData> expected, IReadOnlyList<IngredientData> actual)
        {
            expected ??= Array.Empty<IngredientData>();
            actual ??= Array.Empty<IngredientData>();
            if (expected.Count != actual.Count)
                return false;

            var remaining = new List<IngredientData>(actual);
            foreach (IngredientData ingredient in expected)
            {
                if (!remaining.Remove(ingredient))
                    return false;
            }

            return true;
        }
    }
}
