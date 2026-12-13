using System.Collections.Generic;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Petit panneau à droite du viseur : ce que contient la tasse visée. Première ligne : la boisson si son contenu
    /// est une recette (« Mulled Wine »), sinon ses ingrédients (« Milk, Sugar ») ou « Empty cup ».
    /// Deuxième ligne, s'il y en a : ses toppings (« + Whipped Cream, Cinnamon »). Caché quand le joueur est figé.
    /// </summary>
    public class CupContentView : MonoBehaviour
    {
        public const string EmptyCup = "Empty cup";

        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("Noms affichés des recettes, ingrédients et toppings.")]
        [SerializeField] private UiCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [Tooltip("Ligne des toppings, cachée quand il n'y en a pas.")]
        [SerializeField] private TMP_Text detailsText;

        private Container shown;

        private void Awake() => HudLocator.SetVisible(panel, false);

        private void Start() => player = HudLocator.Resolve(player);

        private void OnDisable() => Show(null);

        private void Update()
        {
            Container aimed = null;
            if (player != null && player.isActiveAndEnabled)
                player.TryGetAimed(out aimed);

            if (aimed != shown)
                Show(aimed);
        }

        private void Show(Container cup)
        {
            if (shown != null)
                shown.ContentChanged -= Refresh;

            shown = cup;
            HudLocator.SetVisible(panel, cup != null);
            if (cup == null)
                return;

            cup.ContentChanged += Refresh;
            Refresh(cup);
        }

        private void Refresh(Container cup)
        {
            if (titleText != null)
                titleText.text = Title(cup.Ingredients, catalog);

            string details = Details(cup.Toppings, catalog);
            if (detailsText == null)
                return;

            detailsText.gameObject.SetActive(details != null);
            if (details != null)
                detailsText.text = details;
        }

        /// <summary>La recette reconnue, sinon la liste des ingrédients, sinon « Empty cup ».</summary>
        public static string Title(IReadOnlyList<IngredientData> ingredients, UiCatalog catalog)
        {
            if (ingredients == null || ingredients.Count == 0)
                return EmptyCup;

            if (catalog != null)
            {
                foreach (UiCatalog.RecipeEntry entry in catalog.Recipes)
                {
                    if (entry?.Recipe != null && DrinkEvaluator.IsSameBase(entry.Recipe.Ingredients, ingredients))
                        return NameOf(entry.Recipe, catalog);
                }
            }

            var names = new List<string>(ingredients.Count);
            foreach (IngredientData ingredient in ingredients)
                names.Add(NameOf(ingredient, catalog));

            return string.Join(", ", names);
        }

        /// <summary>« + Whipped Cream, Cinnamon », null sans topping.</summary>
        public static string Details(IReadOnlyList<ToppingData> toppings, UiCatalog catalog)
        {
            if (toppings == null || toppings.Count == 0)
                return null;

            var names = new List<string>(toppings.Count);
            foreach (ToppingData topping in toppings)
                names.Add(NameOf(topping, catalog));

            return "+ " + string.Join(", ", names);
        }

        private static string NameOf(UnlockableData item, UiCatalog catalog) =>
            catalog != null ? catalog.NameOf(item) : item != null ? item.DisplayName : string.Empty;
    }
}
