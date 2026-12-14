using System;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Fait le lien entre les données du jeu et les éléments d'UI déjà dessinés : item du panneau de commande,
    /// petite icône, fiche du carnet de recettes, nom affiché (« Mulled Cider » pour la recette « Hot Cider »).
    /// Une donnée absente du catalogue garde son nom de données et n'a pas d'item.
    /// </summary>
    [CreateAssetMenu(menuName = "CozyGame/UI Catalog", fileName = "UI Catalog")]
    public class UiCatalog : ScriptableObject
    {
        [Serializable]
        public class RecipeEntry
        {
            [field: SerializeField] public RecipeData Recipe { get; private set; }
            [field: SerializeField, Tooltip("Nom affiché. Vide : celui de la recette.")] public string DisplayName { get; private set; }
            [field: SerializeField, Tooltip("Item du panneau de commande (icône, nom, coche/croix).")] public GameObject OrderItem { get; private set; }
            [field: SerializeField, Tooltip("Petite icône, pour la bannière « New Recipe Unlocked ».")] public GameObject SmallIcon { get; private set; }
            [field: SerializeField, Tooltip("Fiche du carnet de recettes.")] public GameObject BookItem { get; private set; }
        }

        [Serializable]
        public class ToppingEntry
        {
            [field: SerializeField] public ToppingData Topping { get; private set; }
            [field: SerializeField, Tooltip("Nom affiché. Vide : celui du topping.")] public string DisplayName { get; private set; }
            [field: SerializeField, Tooltip("Item du panneau de commande (icône, nom, coche/croix).")] public GameObject OrderItem { get; private set; }
            [field: SerializeField, Tooltip("Petite icône, pour l'annonce « New Topping Unlocked ».")] public GameObject SmallIcon { get; private set; }
        }

        [Serializable]
        public class IngredientEntry
        {
            [field: SerializeField] public IngredientData Ingredient { get; private set; }
            [field: SerializeField, Tooltip("Nom affiché. Vide : celui de l'ingrédient.")] public string DisplayName { get; private set; }
        }

        /// <summary>Une partie du carnet de recettes : les recettes d'une machine.</summary>
        [Serializable]
        public class BookSection
        {
            [field: SerializeField, Tooltip("Machine de la section. Tant qu'elle est verrouillée, l'en-tête porte un cadenas.")] public MachineData Machine { get; private set; }
            [field: SerializeField, Tooltip("Titre de l'en-tête, suivi du compte « (1/3) ».")] public string Title { get; private set; }
            [field: SerializeField] public RecipeData[] Recipes { get; private set; } = Array.Empty<RecipeData>();
            [field: SerializeField, Tooltip("Fiche affichée à la place d'une recette pas encore débloquée.")] public GameObject LockedItem { get; private set; }
        }

        [field: SerializeField] public RecipeEntry[] Recipes { get; private set; } = Array.Empty<RecipeEntry>();
        [field: SerializeField] public ToppingEntry[] Toppings { get; private set; } = Array.Empty<ToppingEntry>();
        [field: SerializeField, Tooltip("Bouteilles et ajouts : noms affichés du contenu d'une tasse.")]
        public IngredientEntry[] Ingredients { get; private set; } = Array.Empty<IngredientEntry>();
        [field: SerializeField] public BookSection[] BookSections { get; private set; } = Array.Empty<BookSection>();

        public bool TryGet(RecipeData recipe, out RecipeEntry entry)
        {
            entry = recipe != null ? Array.Find(Recipes, candidate => candidate != null && candidate.Recipe == recipe) : null;
            return entry != null;
        }

        public bool TryGet(ToppingData topping, out ToppingEntry entry)
        {
            entry = topping != null ? Array.Find(Toppings, candidate => candidate != null && candidate.Topping == topping) : null;
            return entry != null;
        }

        public bool TryGet(IngredientData ingredient, out IngredientEntry entry)
        {
            entry = ingredient != null ? Array.Find(Ingredients, candidate => candidate != null && candidate.Ingredient == ingredient) : null;
            return entry != null;
        }

        /// <summary>Nom affiché dans l'UI : celui du catalogue, sinon celui des données.</summary>
        public string NameOf(UnlockableData item)
        {
            if (item == null)
                return string.Empty;

            string name = item switch
            {
                RecipeData recipe when TryGet(recipe, out RecipeEntry entry) => entry.DisplayName,
                ToppingData topping when TryGet(topping, out ToppingEntry entry) => entry.DisplayName,
                IngredientData ingredient and not ToppingData when TryGet(ingredient, out IngredientEntry entry) => entry.DisplayName,
                _ => null,
            };

            return string.IsNullOrWhiteSpace(name) ? item.DisplayName : name;
        }
    }
}
