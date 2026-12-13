using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Bannière « New Recipe Unlocked » (en haut au centre) : à chaque recette débloquée par la réputation,
    /// le cache annonce la nouveauté, puis se retire et montre le nom et l'icône de la recette.
    /// Plusieurs recettes débloquées d'un coup passent l'une après l'autre.
    /// </summary>
    public class NewRecipeBannerView : MonoBehaviour
    {
        public const string CoverMessage = "New Recipe Unlocked!";

        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private ReputationManager reputation;
        [Tooltip("Nom affiché et petite icône de chaque recette.")]
        [SerializeField] private UiCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text recipeText;
        [Tooltip("Cache posé sur le nom de la recette au début de l'annonce.")]
        [SerializeField] private GameObject cover;
        [SerializeField] private TMP_Text coverText;
        [Tooltip("Icône d'exemple de la prefab : remplacée par celle de la recette, à la même place.")]
        [SerializeField] private RectTransform iconSlot;
        [Tooltip("Durée du cache, en secondes.")]
        [SerializeField, Min(0f)] private float coverDuration = 1f;
        [Tooltip("Durée d'affichage de la recette après le cache, en secondes.")]
        [SerializeField, Min(0f)] private float revealDuration = 2.5f;

        private readonly Queue<RecipeData> pending = new();
        private GameObject icon;
        private bool showing;

        private void Awake()
        {
            HudLocator.SetVisible(iconSlot != null ? iconSlot.gameObject : null, false);
            HudLocator.SetVisible(panel, false);
        }

        private void Start()
        {
            reputation = HudLocator.Resolve(reputation);
            if (reputation != null)
                reputation.Unlocked += OnUnlocked;
        }

        private void OnDestroy()
        {
            if (reputation != null)
                reputation.Unlocked -= OnUnlocked;
        }

        private void OnUnlocked(UnlockableData item)
        {
            if (item is not RecipeData recipe)
                return;

            pending.Enqueue(recipe);
            if (!showing)
                _ = ShowAllAsync();
        }

        private async Awaitable ShowAllAsync()
        {
            showing = true;
            try
            {
                while (pending.Count > 0)
                {
                    Show(pending.Dequeue());
                    await Awaitable.WaitForSecondsAsync(coverDuration, destroyCancellationToken);
                    HudLocator.SetVisible(cover, false);
                    await Awaitable.WaitForSecondsAsync(revealDuration, destroyCancellationToken);
                }

                HudLocator.SetVisible(panel, false);
            }
            catch (OperationCanceledException)
            {
                // HUD détruit pendant l'annonce.
            }
            finally
            {
                showing = false;
            }
        }

        private void Show(RecipeData recipe)
        {
            if (recipeText != null)
                recipeText.text = catalog != null ? catalog.NameOf(recipe) : recipe.DisplayName;
            if (coverText != null)
                coverText.text = CoverMessage;

            ReplaceIcon(recipe);
            HudLocator.SetVisible(cover, true);
            HudLocator.SetVisible(panel, true);
        }

        private void ReplaceIcon(RecipeData recipe)
        {
            if (icon != null)
                Destroy(icon);
            icon = null;

            if (iconSlot == null || catalog == null || !catalog.TryGet(recipe, out UiCatalog.RecipeEntry entry) || entry.SmallIcon == null)
                return;

            icon = Instantiate(entry.SmallIcon, iconSlot.parent);
            icon.name = entry.SmallIcon.name;
            icon.SetActive(true);

            // Même place que l'icône d'exemple, et dessous le cache comme elle.
            var rect = (RectTransform)icon.transform;
            rect.anchorMin = iconSlot.anchorMin;
            rect.anchorMax = iconSlot.anchorMax;
            rect.pivot = iconSlot.pivot;
            rect.anchoredPosition = iconSlot.anchoredPosition;
            rect.sizeDelta = iconSlot.sizeDelta;
            rect.SetSiblingIndex(iconSlot.GetSiblingIndex() + 1);
        }
    }
}
