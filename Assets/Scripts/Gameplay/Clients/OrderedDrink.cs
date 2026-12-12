using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>Une boisson demandée par un client : la recette (la base) et les toppings voulus.</summary>
    public class OrderedDrink
    {
        private readonly List<ToppingData> toppings;

        public RecipeData Recipe { get; }
        public IReadOnlyList<ToppingData> Toppings => toppings;

        /// <summary>Note obtenue quand la boisson a été servie, null avant.</summary>
        public DrinkResult Result { get; private set; }
        public bool IsServed => Result != null;

        public OrderedDrink(RecipeData recipe, IEnumerable<ToppingData> toppings)
        {
            Recipe = recipe;
            this.toppings = toppings != null ? new List<ToppingData>(toppings) : new List<ToppingData>();
        }

        internal void MarkServed(DrinkResult result) => Result = result;
    }
}
