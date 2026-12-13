using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Days;
using CozyGame.Gameplay.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Récap de fin de journée : à minuit, une fois le dernier client servi, affiche le jour, les clients servis,
    /// les commandes parfaites, la réputation gagnée et la barre de niveau, et fige le joueur (curseur libre).
    /// « Next Day » confirme le récap (<see cref="DayCycle.ConfirmRecap"/>) et rend la main au joueur.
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

        private void Awake()
        {
            HudLocator.SetVisible(overlay, false);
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
            SetText(titleText, $"Day {recap.Day} Complete");
            SetText(customersText, recap.CustomersServed.ToString());
            SetText(perfectOrdersText, recap.DrinksRight.ToString());
            SetText(reputationText, recap.ReputationGained >= 0 ? $"+ {recap.ReputationGained}" : $"- {-recap.ReputationGained}");

            if (reputation != null)
                ReputationPanelView.Show(reputation, levelText, progressFill);
            else
                SetText(levelText, (recap.Level + 1).ToString());

            HudLocator.SetVisible(overlay, true);
            if (controlLock != null)
                controlLock.Lock(this);
        }

        /// <summary>Le récap a été confirmé (bouton ou autre) : l'overlay se ferme.</summary>
        private void OnStateChanged(DayCycle.DayState state)
        {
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
            HudLocator.SetVisible(overlay, false);
            if (controlLock != null)
                controlLock.Unlock(this);
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
