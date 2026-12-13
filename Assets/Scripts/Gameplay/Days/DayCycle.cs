using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using UnityEngine;

namespace CozyGame.Gameplay.Days
{
    /// <summary>
    /// Une journée au stand, de 18h à minuit :
    /// <list type="number">
    /// <item><b>Closed</b> : 18h, horloge arrêtée ; le joueur ouvre le stand avec le panneau (<see cref="OpenSign"/>).</item>
    /// <item><b>Open</b> : l'horloge avance jusqu'à minuit en <see cref="dayDuration"/> secondes, les clients arrivent.</item>
    /// <item><b>Closing</b> : minuit passé, plus de nouveau client ; celui qui est présent attend d'être servi,
    /// et la journée se termine dès sa dernière boisson.</item>
    /// <item><b>Recap</b> : récapitulatif publié (<see cref="DayEnded"/>), avec les déblocages de la journée ;
    /// <see cref="ConfirmRecap"/> (« OK ») lance la journée suivante, stand fermé.</item>
    /// </list>
    /// Chaque boisson servie s'ajoute aux statistiques et à la réputation (qui débloque aussitôt ses niveaux).
    /// </summary>
    public class DayCycle : MonoBehaviour
    {
        public enum DayState
        {
            Closed,
            Open,
            Closing,
            Recap,
        }

        [Tooltip("Vide : celui du même GameObject.")]
        [SerializeField] private CustomerManager customers;

        [Tooltip("Vide : celui du même GameObject.")]
        [SerializeField] private ReputationManager reputation;

        [Tooltip("Durée réelle d'une journée, de l'ouverture à minuit, en secondes.")]
        [SerializeField, Min(1f)] private float dayDuration = 300f;

        [SerializeField, Range(0f, 24f)] private float startHour = 18f;
        [SerializeField, Range(0f, 24f)] private float endHour = 24f;

        private float elapsed;
        private int reputationAtDayStart;

        public int Day { get; private set; } = 1;
        public DayState State { get; private set; } = DayState.Closed;
        public DayStats Stats { get; private set; } = new();
        /// <summary>Récap de la dernière journée terminée, null avant la première.</summary>
        public DayRecap LastRecap { get; private set; }

        /// <summary>Avancement de la journée, de 0 (ouverture) à 1 (minuit).</summary>
        public float DayProgress => dayDuration > 0f ? Mathf.Clamp01(elapsed / dayDuration) : 1f;
        /// <summary>Heure du jeu, de 18 à 24.</summary>
        public float Hour => Mathf.Lerp(startHour, endHour, DayProgress);
        /// <summary>Heure au format « HH:MM » (minuit = « 00:00 »).</summary>
        public string Clock
        {
            get
            {
                int minutes = Mathf.FloorToInt(Hour * 60f);
                return $"{minutes / 60 % 24:00}:{minutes % 60:00}";
            }
        }

        public bool CanOpen => State == DayState.Closed;

        public event Action<DayState> StateChanged;
        public event Action<DayRecap> DayEnded;
        /// <summary>Une journée commence (stand fermé, 18h) : la première au lancement, puis après chaque récap.</summary>
        public event Action<int> DayStarted;

        private int CurrentReputation => reputation != null ? reputation.Reputation : 0;

        private void Awake()
        {
            if (customers == null)
                customers = GetComponent<CustomerManager>();
            if (reputation == null)
                reputation = GetComponent<ReputationManager>();

            if (customers != null)
            {
                customers.DrinkServed += OnDrinkServed;
                customers.OrderCompleted += OnOrderCompleted;
            }

            if (reputation != null)
                reputation.Unlocked += OnUnlocked;

            CookingEvents.IngredientUsed += OnIngredientUsed;
            reputationAtDayStart = CurrentReputation;
        }

        private void Start() => DayStarted?.Invoke(Day);

        private void OnDestroy()
        {
            if (customers != null)
            {
                customers.DrinkServed -= OnDrinkServed;
                customers.OrderCompleted -= OnOrderCompleted;
            }

            if (reputation != null)
                reputation.Unlocked -= OnUnlocked;

            CookingEvents.IngredientUsed -= OnIngredientUsed;
        }

        /// <summary>Ouvre le stand (clic sur le panneau) : l'horloge démarre et les clients arrivent.</summary>
        public void OpenStand()
        {
            if (!CanOpen)
                return;

            SetState(DayState.Open);
            if (customers != null)
                customers.StartAccepting();
        }

        /// <summary>« OK » sur le récap : journée suivante, 18h, stand fermé.</summary>
        public void ConfirmRecap()
        {
            if (State != DayState.Recap)
                return;

            Day++;
            elapsed = 0f;
            Stats = new DayStats();
            reputationAtDayStart = CurrentReputation;
            SetState(DayState.Closed);
            DayStarted?.Invoke(Day);
        }

        private void Update()
        {
            if (State != DayState.Open)
                return;

            elapsed += Time.deltaTime;
            if (elapsed < dayDuration)
                return;

            elapsed = dayDuration;
            if (customers != null)
                customers.StopAccepting();

            SetState(DayState.Closing);
            if (customers == null || customers.Current == null)
                EndDay();
        }

        private void OnDrinkServed(Customer customer, DrinkResult result)
        {
            Stats.RecordDrink(result);
            if (reputation != null && result != null)
                reputation.AddReputation(result.Score);
        }

        // Pas besoin d'attendre qu'il ait disparu : le client s'en va pendant le récap.
        private void OnOrderCompleted(Customer customer)
        {
            Stats.RecordCustomerServed();

            if (State == DayState.Closing)
                EndDay();
        }

        private void OnUnlocked(UnlockableData item) => Stats.RecordUnlock(item);

        private void OnIngredientUsed(IngredientData ingredient)
        {
            if (State != DayState.Recap)
                Stats.RecordIngredient(ingredient);
        }

        private void EndDay()
        {
            int level = reputation != null ? reputation.Level : 0;
            LastRecap = new DayRecap(Day, Stats, CurrentReputation - reputationAtDayStart, CurrentReputation, level, Stats.Unlocks);

            SetState(DayState.Recap);
            DayEnded?.Invoke(LastRecap);
        }

        private void SetState(DayState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
