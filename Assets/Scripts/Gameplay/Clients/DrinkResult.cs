using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>Note d'une boisson servie (voir <see cref="DrinkEvaluator"/>) : de quoi remplir le futur ticket.</summary>
    public class DrinkResult
    {
        public OrderedDrink Ordered { get; }
        /// <summary>Boisson et ajouts dans la tasse conformes à la recette.</summary>
        public bool BaseCorrect { get; }
        public int Score { get; }
        public IReadOnlyList<ToppingData> CorrectToppings { get; }
        public IReadOnlyList<ToppingData> MissingToppings { get; }
        /// <summary>Toppings non demandés, ou en double.</summary>
        public IReadOnlyList<ToppingData> ExtraToppings { get; }

        /// <summary>Commande réussie : score strictement positif.</summary>
        public bool IsSuccess => Score > 0;

        public DrinkResult(OrderedDrink ordered, bool baseCorrect, int score,
            IReadOnlyList<ToppingData> correctToppings, IReadOnlyList<ToppingData> missingToppings, IReadOnlyList<ToppingData> extraToppings)
        {
            Ordered = ordered;
            BaseCorrect = baseCorrect;
            Score = score;
            CorrectToppings = correctToppings;
            MissingToppings = missingToppings;
            ExtraToppings = extraToppings;
        }
    }
}
