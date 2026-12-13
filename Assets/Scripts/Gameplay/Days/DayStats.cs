using System.Collections.Generic;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;

namespace CozyGame.Gameplay.Days
{
    /// <summary>Statistiques accumulées pendant une journée, figées dans un <see cref="DayRecap"/> à minuit.</summary>
    public class DayStats
    {
        private readonly Dictionary<IngredientData, int> ingredientsUsed = new();
        private readonly List<UnlockableData> unlocks = new();

        public int CustomersServed { get; private set; }
        /// <summary>Boissons réussies (score > 0).</summary>
        public int DrinksRight { get; private set; }
        /// <summary>Boissons ratées (score ≤ 0).</summary>
        public int DrinksWrong { get; private set; }
        public int TotalScore { get; private set; }
        /// <summary>Nombre d'utilisations de chaque ingrédient (versé dans une machine ou ajouté dans une tasse).</summary>
        public IReadOnlyDictionary<IngredientData, int> IngredientsUsed => ingredientsUsed;
        /// <summary>Toppings, recettes et machines débloqués pendant la journée, dans l'ordre.</summary>
        public IReadOnlyList<UnlockableData> Unlocks => unlocks;

        public void RecordDrink(DrinkResult result)
        {
            if (result == null)
                return;

            if (result.IsSuccess)
                DrinksRight++;
            else
                DrinksWrong++;

            TotalScore += result.Score;
        }

        public void RecordCustomerServed() => CustomersServed++;

        public void RecordUnlock(UnlockableData item)
        {
            if (item != null && !unlocks.Contains(item))
                unlocks.Add(item);
        }

        public void RecordIngredient(IngredientData ingredient)
        {
            if (ingredient == null)
                return;

            ingredientsUsed.TryGetValue(ingredient, out int count);
            ingredientsUsed[ingredient] = count + 1;
        }
    }
}
