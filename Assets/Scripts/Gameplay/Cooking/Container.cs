using System;
using System.Collections.Generic;
using CozyGame.Core;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Récipient (tasse, bol...) : stocke une boisson et des toppings sous forme de données.
    /// Le transport est géré par <see cref="Carryable"/>, le contenu ici.
    /// <list type="bullet">
    /// <item>Clic gauche avec un topping en main : le dépose (plusieurs possibles).</item>
    /// <item>Clic gauche avec un ajout en main (poudre, œuf, sucre, épices) : l'ajoute à la boisson, si la tasse est déjà remplie.</item>
    /// <item>Clic droit maintenu en visant la tasse : retire tous les toppings.</item>
    /// <item>Lâchée (clic droit en la tenant) : la boisson est jetée.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(Carryable))]
    public class Container : MonoBehaviour, IInteractable, IHoldInteractable, IInteractionPrompt, ICarryName
    {

        [Tooltip("Contenu de départ : pratique pour tester ou pour un récipient pré-rempli.")]
        [SerializeField] private List<IngredientData> ingredients = new();
        [SerializeField] private List<ToppingData> toppings = new();

        public IReadOnlyList<IngredientData> Ingredients => ingredients;
        public IReadOnlyList<ToppingData> Toppings => toppings;
        public bool IsEmpty => ingredients.Count == 0 && toppings.Count == 0;

        /// <summary>Appelé à chaque ajout / retrait : visuels, UI, sons...</summary>
        public event Action<Container> ContentChanged;

        private void Awake()
        {
            // Jeter la boisson pour recommencer : une tasse lâchée repart vide.
            GetComponent<Carryable>().Released += _ => Clear();
        }

        // La tasse n'est visable que posée : une tasse tenue n'a plus de collider actif.
        public bool CanInteract(PlayerInteraction interactor) =>
            interactor.Hands.TryGetHeld(out Ingredient ingredient) && CanReceive(ingredient.Data);

        public string GetPrompt(PlayerInteraction interactor) => "Add";

        public void Interact(PlayerInteraction interactor)
        {
            if (!CanInteract(interactor) || !interactor.Hands.TryGetHeld(out Ingredient ingredient))
                return;

            // Compté ici et non dans TryAdd, que la machine appelle aussi pour remplir la tasse.
            if (TryAdd(ingredient.Data))
            {
                CookingEvents.RaiseIngredientUsed(ingredient.Data);
                GameAudio.Play(GameAudio.Sounds.AddSound(ingredient.Data), transform);
            }

            // L'ingrédient tenu est maintenant dans la tasse : l'objet en main disparaît.
            ingredient.Carryable.Release();
        }

        // Ce que le joueur dépose à la main. Les bouteilles, elles, vont dans une machine.
        private bool CanReceive(IngredientData item) => item switch
        {
            ToppingData => CanAdd(item),
            CupAdditionData => ingredients.Count > 0 && CanAdd(item),
            _ => false,
        };

        public bool CanHoldInteract(PlayerInteraction interactor) => toppings.Count > 0;

        public void HoldInteract(PlayerInteraction interactor) => ClearToppings();

        public string GetHoldPrompt(PlayerInteraction interactor) => "Remove the toppings";

        public string CarryName => "cup";

        public bool CanAdd(IngredientData item)
        {
            if (item == null)
                return false;

            return item is ToppingData
                ? toppings.Count < GameMetrics.Global.CupMaxToppings
                : ingredients.Count < GameMetrics.Global.CupMaxIngredients;
        }

        public bool TryAdd(IngredientData item)
        {
            if (!CanAdd(item))
                return false;

            if (item is ToppingData topping)
                toppings.Add(topping);
            else
                ingredients.Add(item);

            ContentChanged?.Invoke(this);
            return true;
        }

        /// <summary>Retire une occurrence de l'ingrédient ou du topping.</summary>
        public bool Remove(IngredientData item)
        {
            if (item == null)
                return false;

            bool removed = item is ToppingData topping
                ? toppings.Remove(topping)
                : ingredients.Remove(item);

            if (removed)
                ContentChanged?.Invoke(this);

            return removed;
        }

        public void ClearToppings()
        {
            if (toppings.Count == 0)
                return;

            toppings.Clear();
            ContentChanged?.Invoke(this);
        }

        public void Clear()
        {
            if (IsEmpty)
                return;

            ingredients.Clear();
            toppings.Clear();
            ContentChanged?.Invoke(this);
        }
    }
}
