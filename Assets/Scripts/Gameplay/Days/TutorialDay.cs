using System;
using CozyGame.Core;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using UnityEngine;

namespace CozyGame.Gameplay.Days
{
    /// <summary>
    /// Le jour 1 est le tutoriel (flow Miro « Flow - Onboarding ») : un seul client scripté, le vieux bonhomme de neige,
    /// commande un vin chaud sans topping ; la réputation reste à 0 et la journée se termine dès qu'il est servi.
    /// Une fois sa commande prise, la recette est présentée (<see cref="RecipeIntroduced"/> : le carnet s'ouvre dessus).
    /// <see cref="CurrentMission"/> donne l'étape en cours, déduite de l'état du jeu (stand, client, marmite, tasse remplie) :
    /// une tasse lâchée (donc vidée) renvoie à l'étape « verser le vin ».
    /// </summary>
    public class TutorialDay : MonoBehaviour
    {
        public enum Mission
        {
            None,
            OpenStand,
            TalkToCustomer,
            PourWine,
            WaitForHeat,
            FillCup,
            ServeCustomer,
        }

        [Tooltip("Vide : celle du même GameObject.")]
        [SerializeField] private DayCycle day;
        [Tooltip("Vide : celui du même GameObject.")]
        [SerializeField] private CustomerManager customers;
        [Tooltip("La marmite où le joueur prépare le vin chaud.")]
        [SerializeField] private Machine machine;
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("La boisson commandée par le client du tutoriel.")]
        [SerializeField] private RecipeData recipe;
        [Tooltip("Ce que dit le client du tutoriel en commandant.")]
        [SerializeField, TextArea] private string greeting =
            "Oh, I'm so happy to see that the shop has reopened! To celebrate, I'm going to indulge in a good mulled wine, please!";

        private Customer scriptedCustomer;
        private Container filledCup;
        private Mission current;

        /// <summary>Vrai pendant le jour du tutoriel, jusqu'au récap.</summary>
        public bool IsActive => day != null && day.Day == GameMetrics.Global.TutorialDay && day.State != DayCycle.DayState.Recap;

        public Mission CurrentMission
        {
            get
            {
                Refresh();
                return current;
            }
        }

        /// <summary>Le texte de la mission en cours (en anglais, pour le bandeau), null s'il n'y en a pas.</summary>
        public string CurrentMissionText => TextOf(CurrentMission);

        public event Action<Mission> MissionChanged;

        /// <summary>La recette du tutoriel est présentée au joueur, juste après la prise de commande.</summary>
        public event Action<RecipeData> RecipeIntroduced;

        public static string TextOf(Mission mission) => mission switch
        {
            Mission.OpenStand => "Open the stand",
            Mission.TalkToCustomer => "Talk to the customer",
            Mission.PourWine => "Pour the wine into the pot",
            Mission.WaitForHeat => "Wait for the wine to heat up",
            Mission.FillCup => "Fill a cup from the pot",
            Mission.ServeCustomer => "Serve the customer",
            _ => null,
        };

        private void Awake()
        {
            if (day == null)
                day = GetComponent<DayCycle>();
            if (customers == null)
                customers = GetComponent<CustomerManager>();

            if (day != null)
                day.DayStarted += OnDayStarted;

            if (customers != null)
            {
                customers.CustomerArrived += OnCustomerArrived;
                customers.OrderTaken += OnOrderTaken;
            }

            if (machine != null)
                machine.StateChanged += OnMachineStateChanged;
        }

        private void Start()
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerInteraction>();

            // DayStarted a pu partir avant notre abonnement : on applique les règles du jour en cours.
            if (day != null)
                OnDayStarted(day.Day);
        }

        private void OnDestroy()
        {
            if (day != null)
                day.DayStarted -= OnDayStarted;

            if (customers != null)
            {
                customers.CustomerArrived -= OnCustomerArrived;
                customers.OrderTaken -= OnOrderTaken;
            }

            if (machine != null)
                machine.StateChanged -= OnMachineStateChanged;
        }

        private void Update() => Refresh();

        private void OnDayStarted(int dayNumber)
        {
            bool tutorial = dayNumber == GameMetrics.Global.TutorialDay;
            day.ReputationFrozen = tutorial;
            scriptedCustomer = null;
            filledCup = null;

            if (customers == null)
                return;

            customers.SetScriptedOrder(tutorial && recipe != null
                ? new CustomerOrder(new[] { new OrderedDrink(recipe, Array.Empty<ToppingData>()) }, greeting)
                : null);
        }

        // Le client du tutoriel est le seul de la journée : elle se terminera dès qu'il sera servi.
        private void OnCustomerArrived(Customer customer)
        {
            if (!IsActive || scriptedCustomer != null)
                return;

            scriptedCustomer = customer;
            day.CloseEarly();
        }

        private void OnOrderTaken(Customer customer)
        {
            if (IsActive && customer == scriptedCustomer && recipe != null)
                RecipeIntroduced?.Invoke(recipe);

            Refresh();
        }

        // La marmite vient de remplir la tasse que tient le joueur : c'est elle qu'il faut servir.
        private void OnMachineStateChanged(Machine changed)
        {
            if (changed.State == Machine.MachineState.Empty && player != null && player.Hands.TryGetHeld(out Container cup) && !cup.IsEmpty)
                filledCup = cup;

            Refresh();
        }

        private void Refresh()
        {
            Mission mission = Compute();
            if (mission == current)
                return;

            current = mission;
            MissionChanged?.Invoke(mission);
        }

        private Mission Compute()
        {
            if (!IsActive)
                return Mission.None;

            if (day.State == DayCycle.DayState.Closed)
                return Mission.OpenStand;

            Customer customer = scriptedCustomer != null ? scriptedCustomer : customers != null ? customers.Current : null;
            if (customer == null || !customer.IsOrderTaken)
                return Mission.TalkToCustomer;

            if (customer.Order == null || customer.Order.IsComplete)
                return Mission.None;

            if (machine != null && machine.State == Machine.MachineState.Working)
                return Mission.WaitForHeat;
            if (machine != null && machine.State == Machine.MachineState.Ready)
                return Mission.FillCup;

            return filledCup != null && !filledCup.IsEmpty ? Mission.ServeCustomer : Mission.PourWine;
        }
    }
}
