using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Progression;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Annonce d'un déblocage (en haut au centre) : recette ou topping débloqué par la réputation, ou recette présentée
    /// par le tutoriel. Le cadeau (cache) apparaît avec « New Recipe Unlocked! » écrit en dessous, puis s'efface et montre
    /// le nom ; l'icône apparaît à son tour, puis s'envole vers le carnet en bas à droite. Plusieurs déblocages passent l'un après l'autre ; à la fin,
    /// s'il y avait des recettes, le carnet s'ouvre et les met en avant (pas pendant le récap de fin de journée).
    /// Le carnet ne contient pas de toppings : il reste fermé pour eux.
    /// </summary>
    public class NewRecipeBannerView : MonoBehaviour
    {
        public const string RecipeCoverMessage = "New Recipe Unlocked!";
        public const string ToppingCoverMessage = "New Topping Unlocked!";
        public const string FlyingIconName = "Unlock_Flying_Icon";

        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private ReputationManager reputation;
        [Tooltip("Vide : celui de la scène (tutoriel du jour 1).")]
        [SerializeField] private TutorialDay tutorial;
        [Tooltip("Vide : celle de la scène. Le carnet ne s'ouvre pas pendant le récap.")]
        [SerializeField] private DayCycle day;
        [Tooltip("Vide : celui du même GameObject.")]
        [SerializeField] private RecipeBookView book;
        [Tooltip("Nom affiché et petite icône de chaque recette / topping.")]
        [SerializeField] private UiCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text recipeText;
        [Tooltip("Cache (papier cadeau) posé sur le nom au début de l'annonce.")]
        [SerializeField] private GameObject cover;
        [Tooltip("« New Recipe Unlocked! », sous le cadeau.")]
        [SerializeField] private TMP_Text coverText;
        [Tooltip("Icône d'exemple de la prefab : remplacée par celle de la recette, à la même place.")]
        [SerializeField] private RectTransform iconSlot;
        [Tooltip("Où l'icône s'envole : le carnet de recettes en bas à droite. Vide : pas d'envol.")]
        [SerializeField] private RectTransform flyTarget;
        [Tooltip("Durée du cache, en secondes.")]
        [SerializeField, Min(0f)] private float coverDuration = 1f;
        [Tooltip("Durée d'affichage du nom après le cache, en secondes.")]
        [SerializeField, Min(0f)] private float revealDuration = 2f;
        [Tooltip("Durée de l'envol de l'icône vers le carnet, en secondes.")]
        [SerializeField, Min(0f)] private float flyDuration = 0.8f;

        private readonly Queue<UnlockableData> pending = new();
        private readonly List<RecipeData> toOpen = new();
        private GameObject icon;
        private bool showing;

        private void Awake()
        {
            HudLocator.SetVisible(iconSlot != null ? iconSlot.gameObject : null, false);
            HudLocator.SetVisible(panel, false);
            if (book == null)
                book = GetComponent<RecipeBookView>();
        }

        private void Start()
        {
            reputation = HudLocator.Resolve(reputation);
            tutorial = HudLocator.Resolve(tutorial);
            day = HudLocator.Resolve(day);

            if (reputation != null)
                reputation.Unlocked += OnUnlocked;
            if (tutorial != null)
                tutorial.RecipeIntroduced += OnUnlocked;
        }

        private void OnDestroy()
        {
            if (reputation != null)
                reputation.Unlocked -= OnUnlocked;
            if (tutorial != null)
                tutorial.RecipeIntroduced -= OnUnlocked;
        }

        private void OnUnlocked(UnlockableData item)
        {
            if (item is not (RecipeData or ToppingData))
                return;

            pending.Enqueue(item);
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
                    UnlockableData item = pending.Dequeue();
                    Show(item);
                    await Awaitable.WaitForSecondsAsync(coverDuration, destroyCancellationToken);
                    Reveal();
                    await Awaitable.WaitForSecondsAsync(revealDuration, destroyCancellationToken);
                    await FlyToBookAsync();

                    if (item is RecipeData recipe)
                        toOpen.Add(recipe);
                }

                HudLocator.SetVisible(panel, false);
                OpenBook();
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

        private void Show(UnlockableData item)
        {
            if (recipeText != null)
                recipeText.text = catalog != null ? catalog.NameOf(item) : item.DisplayName;
            if (coverText != null)
                coverText.text = item is ToppingData ? ToppingCoverMessage : RecipeCoverMessage;

            ReplaceIcon(IconOf(item));
            HudLocator.SetVisible(icon, false);
            HudLocator.SetVisible(panel, true);
            GameAudio.PlayJingle(item is RecipeData ? GameAudio.Sounds.RecipePopup : GameAudio.Sounds.Unlock);
            UiAnimations.PopIn(panel != null ? panel.transform : null, 0.25f);

            // Le cadeau surgit, puis le texte apparaît dessous. Spawn d'abord : il termine l'effacement précédent (qui le cache).
            UiAnimations.Spawn(cover != null ? cover.transform : null, 0.45f);
            HudLocator.SetVisible(cover, true);
            if (coverText != null)
            {
                coverText.gameObject.SetActive(true);
                coverText.DOKill();
                coverText.alpha = 0f;
                coverText.DOFade(1f, 0.3f).SetDelay(0.2f).SetLink(coverText.gameObject);
            }
        }

        // Le cadeau s'efface sur le nom, puis l'icône surgit.
        private void Reveal()
        {
            UiAnimations.Vanish(cover != null ? cover.transform : null);
            if (coverText != null)
            {
                coverText.DOKill();
                coverText.DOFade(0f, 0.2f).SetLink(coverText.gameObject)
                    .OnComplete(() => coverText.gameObject.SetActive(false));
            }

            UiAnimations.Punch(recipeText != null ? recipeText.transform : null, 0.2f, 0.4f);
            HudLocator.SetVisible(icon, true);
            UiAnimations.Spawn(icon != null ? icon.transform : null, 0.4f, 0.15f);
        }

        private GameObject IconOf(UnlockableData item)
        {
            if (catalog == null)
                return null;

            return item switch
            {
                RecipeData recipe when catalog.TryGet(recipe, out UiCatalog.RecipeEntry entry) => entry.SmallIcon,
                ToppingData topping when catalog.TryGet(topping, out UiCatalog.ToppingEntry entry) => entry.SmallIcon,
                _ => null,
            };
        }

        /// <summary>Une copie de l'icône vole jusqu'au carnet en rapetissant ; l'annonce se cache pendant ce temps.</summary>
        private async Awaitable FlyToBookAsync()
        {
            if (icon == null || flyTarget == null || flyDuration <= 0f)
                return;

            var source = (RectTransform)icon.transform;
            GameObject flying = Instantiate(icon, transform);
            flying.name = FlyingIconName;
            var rect = (RectTransform)flying.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = source.rect.size;
            rect.position = source.TransformPoint(source.rect.center);
            rect.SetAsLastSibling();
            HudLocator.SetVisible(panel, false);

            try
            {
                DOTween.Sequence()
                    .Join(rect.DOMove(flyTarget.TransformPoint(flyTarget.rect.center), flyDuration).SetEase(Ease.InOutCubic))
                    .Join(rect.DOScale(0.45f, flyDuration).SetEase(Ease.InCubic))
                    .SetLink(flying);
                await Awaitable.WaitForSecondsAsync(flyDuration, destroyCancellationToken);
                UiAnimations.Punch(flyTarget, 0.2f, 0.3f);
            }
            finally
            {
                flying.SetActive(false);
                Destroy(flying);
            }
        }

        private void OpenBook()
        {
            if (toOpen.Count == 0)
                return;

            bool recap = day != null && day.State == DayCycle.DayState.Recap;
            if (book != null && !recap)
                book.OpenAt(toOpen);

            toOpen.Clear();
        }

        private void ReplaceIcon(GameObject prefab)
        {
            if (icon != null)
                Destroy(icon);
            icon = null;

            if (iconSlot == null || prefab == null)
                return;

            icon = Instantiate(prefab, iconSlot.parent);
            icon.name = prefab.name;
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
