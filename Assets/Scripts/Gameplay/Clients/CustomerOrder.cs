using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Commande d'un client : une ou deux boissons, servies une par une dans n'importe quel ordre.
    /// </summary>
    public class CustomerOrder
    {
        private readonly List<OrderedDrink> drinks;

        public IReadOnlyList<OrderedDrink> Drinks => drinks;
        public bool IsComplete => drinks.TrueForAll(drink => drink.IsServed);
        /// <summary>Réplique écrite à l'avance (client scripté du tutoriel) ; null : la phrase est construite depuis la commande.</summary>
        public string Greeting { get; }

        public CustomerOrder(IEnumerable<OrderedDrink> drinks, string greeting = null)
        {
            this.drinks = drinks != null ? new List<OrderedDrink>(drinks) : new List<OrderedDrink>();
            Greeting = string.IsNullOrWhiteSpace(greeting) ? null : greeting;
        }

        /// <summary>
        /// Sert le contenu d'une tasse : il est attribué à la boisson restante qui obtient le meilleur score
        /// (à égalité, la première). Renvoie sa note, ou null si tout a déjà été servi.
        /// </summary>
        public DrinkResult Serve(IReadOnlyList<IngredientData> ingredients, IReadOnlyList<ToppingData> toppings)
        {
            DrinkResult best = null;
            foreach (OrderedDrink drink in drinks)
            {
                if (drink.IsServed)
                    continue;

                DrinkResult result = DrinkEvaluator.Evaluate(drink, ingredients, toppings);
                if (best == null || result.Score > best.Score)
                    best = result;
            }

            best?.Ordered.MarkServed(best);
            return best;
        }

        /// <summary>
        /// Tire une commande au hasard : 1 boisson, ou 2 selon <see cref="OrderSettings.TwoDrinksChance"/>,
        /// chacune avec une recette de <paramref name="recipes"/> et des toppings distincts de <paramref name="toppings"/>.
        /// </summary>
        public static CustomerOrder Generate(IReadOnlyList<RecipeData> recipes, IReadOnlyList<ToppingData> toppings, OrderSettings settings, Random random)
        {
            if (recipes == null || recipes.Count == 0)
                throw new ArgumentException("Aucune recette disponible pour une commande.", nameof(recipes));

            settings ??= new OrderSettings();
            random ??= new Random();
            toppings ??= Array.Empty<ToppingData>();

            int drinkCount = random.NextDouble() < settings.TwoDrinksChance ? 2 : 1;
            var drinks = new List<OrderedDrink>(drinkCount);
            for (int i = 0; i < drinkCount; i++)
                drinks.Add(new OrderedDrink(recipes[random.Next(recipes.Count)], PickToppings(toppings, settings, random)));

            return new CustomerOrder(drinks);
        }

        private static List<ToppingData> PickToppings(IReadOnlyList<ToppingData> available, OrderSettings settings, Random random)
        {
            int max = Math.Min(settings.MaxToppings, available.Count);
            int min = Math.Min(settings.MinToppings, max);
            int count = random.Next(min, max + 1);

            // Fisher-Yates partiel : les "count" premiers éléments mélangés sont tous distincts.
            var pool = new List<ToppingData>(available);
            for (int i = 0; i < count; i++)
            {
                int j = random.Next(i, pool.Count);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            return pool.GetRange(0, count);
        }
    }
}
