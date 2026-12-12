using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;

namespace CozyGame.Gameplay.Days
{
    /// <summary>Récapitulatif d'une journée terminée, en lecture seule : ce que l'écran de fin de journée affichera.</summary>
    public class DayRecap
    {
        public int Day { get; }
        public int CustomersServed { get; }
        public int DrinksRight { get; }
        public int DrinksWrong { get; }
        public int TotalScore { get; }
        /// <summary>Réputation de fin de journée moins celle du début (la réputation ne descend pas sous 0).</summary>
        public int ReputationGained { get; }
        public int Reputation { get; }
        public int Level { get; }
        public IReadOnlyDictionary<IngredientData, int> IngredientsUsed { get; }
        /// <summary>Toppings, recettes et machines débloqués à la fin de cette journée.</summary>
        public IReadOnlyList<UnlockableData> NewUnlocks { get; }

        public DayRecap(int day, DayStats stats, int reputationGained, int reputation, int level, IReadOnlyList<UnlockableData> newUnlocks)
        {
            if (stats == null)
                throw new ArgumentNullException(nameof(stats));

            Day = day;
            CustomersServed = stats.CustomersServed;
            DrinksRight = stats.DrinksRight;
            DrinksWrong = stats.DrinksWrong;
            TotalScore = stats.TotalScore;
            ReputationGained = reputationGained;
            Reputation = reputation;
            Level = level;

            // Copies : le récap ne doit pas changer si les statistiques continuent d'évoluer.
            var ingredients = new Dictionary<IngredientData, int>();
            foreach (KeyValuePair<IngredientData, int> pair in stats.IngredientsUsed)
                ingredients.Add(pair.Key, pair.Value);

            IngredientsUsed = ingredients;
            NewUnlocks = newUnlocks != null ? new List<UnlockableData>(newUnlocks) : new List<UnlockableData>();
        }
    }
}
