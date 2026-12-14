using System;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Progression;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Récap de fin de journée : à minuit, une fois le dernier client servi, l'écran fonce (noir transparent) pendant que
    /// le store du stand descend, puis le récap apparaît : le jour, les clients servis, les commandes parfaites, la réputation
    /// gagnée et la barre de niveau. Le joueur est figé (curseur libre) dès la fin de la journée.
    /// « Next Day » confirme le récap (<see cref="DayCycle.ConfirmRecap"/>), l'écran s'éclaircit et le joueur reprend la main.
    /// </summary>
    public class DayCompleteView : MonoBehaviour
    {
        [Tooltip("Vide : celle de la scène.")]
        [SerializeField] private DayCycle day;
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private ReputationManager reputation;
        [Tooltip("Vide : celui du joueur de la scène.")]
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text customersText;
        [SerializeField] private TMP_Text perfectOrdersText;
        [SerializeField] private TMP_Text reputationText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button nextDayButton;
        [Tooltip("Voile noir plein écran (avec un CanvasGroup) qui fonce l'écran derrière le récap.")]
        [SerializeField] private CanvasGroup fade;
        [Tooltip("Opacité du voile derrière le récap.")]
        [SerializeField, Range(0f, 1f)] private float fadeAlpha = 0.6f;
        [Tooltip("Durée du fondu, en secondes.")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.6f;
        [Tooltip("Délai entre la fin de la journée et l'apparition du récap (le store descend), en secondes.")]
        [SerializeField, Min(0f)] private float revealDelay = 1.4f;
        [Tooltip("Durée du remplissage de la barre de niveau (depuis son état du matin), en secondes.")]
        [SerializeField, Min(0f)] private float fillDuration = 0.8f;

        private int showVersion;
        // La barre du récap part de la réputation du début de journée.
        private int levelAtDayStart;
        private float progressAtDayStart;

        private void Awake()
        {
            HudLocator.SetVisible(overlay, false);
            HudLocator.SetVisible(fade != null ? fade.gameObject : null, false);
            if (nextDayButton != null)
                nextDayButton.onClick.AddListener(NextDay);
        }

        private void Start()
        {
            day = HudLocator.Resolve(day);
            reputation = HudLocator.Resolve(reputation);
            controlLock = HudLocator.Resolve(controlLock);
            if (day == null)
                return;

            day.DayEnded += OnDayEnded;
            day.StateChanged += OnStateChanged;
            RememberDayStart();
        }

        private void RememberDayStart()
        {
            if (reputation == null)
                return;

            levelAtDayStart = reputation.Level;
            progressAtDayStart = reputation.LevelProgress;
        }

        private void OnDestroy()
        {
            if (day != null)
            {
                day.DayEnded -= OnDayEnded;
                day.StateChanged -= OnStateChanged;
            }

            if (controlLock != null)
                controlLock.Unlock(this);
        }

        private void OnDayEnded(DayRecap recap)
        {
            if (controlLock != null)
                controlLock.Lock(this);

            _ = ShowAsync(recap, ++showVersion);
        }

        private async Awaitable ShowAsync(DayRecap recap, int version)
        {
            if (fade != null)
            {
                fade.DOKill();
                fade.alpha = 0f;
                fade.gameObject.SetActive(true);
                fade.DOFade(fadeAlpha, fadeDuration).SetLink(fade.gameObject);
            }

            try
            {
                await Awaitable.WaitForSecondsAsync(revealDelay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            // Récap confirmé (ou nouvelle journée finie) entre-temps.
            if (version != showVersion || day == null || day.State != DayCycle.DayState.Recap)
                return;

            ShowRecap(recap);
        }

        private void ShowRecap(DayRecap recap)
        {
            SetText(titleText, $"Day {recap.Day} Complete");
            SetText(customersText, recap.CustomersServed.ToString());
            SetText(perfectOrdersText, recap.DrinksRight.ToString());
            SetText(reputationText, recap.ReputationGained >= 0 ? $"+ {recap.ReputationGained}" : $"- {-recap.ReputationGained}");

            HudLocator.SetVisible(overlay, true);
            UiAnimations.PopIn(overlay != null ? overlay.transform : null, 0.3f);

            if (reputation != null)
            {
                SetText(levelText, (levelAtDayStart + 1).ToString());
                if (progressFill != null)
                    progressFill.fillAmount = progressAtDayStart;
                ReputationPanelView.Animate(progressFill, levelText, levelAtDayStart, reputation.Level, reputation.LevelProgress, fillDuration, delay: 0.3f);
            }
            else
            {
                SetText(levelText, (recap.Level + 1).ToString());
            }
        }

        /// <summary>Le récap a été confirmé (bouton ou autre) : l'overlay se ferme.</summary>
        private void OnStateChanged(DayCycle.DayState state)
        {
            if (state == DayCycle.DayState.Closed)
                RememberDayStart();
            if (state != DayCycle.DayState.Recap)
                Hide();
        }

        private void NextDay()
        {
            if (day != null)
                day.ConfirmRecap();

            Hide();
        }

        private void Hide()
        {
            showVersion++;
            HudLocator.SetVisible(overlay, false);
            if (controlLock != null)
                controlLock.Unlock(this);

            if (fade != null && fade.gameObject.activeSelf)
            {
                fade.DOKill();
                fade.DOFade(0f, fadeDuration).SetLink(fade.gameObject)
                    .OnComplete(() => fade.gameObject.SetActive(false));
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
