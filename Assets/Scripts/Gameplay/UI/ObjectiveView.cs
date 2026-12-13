using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Days;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Bandeau d'objectif (en haut au centre) : ce que le joueur doit faire maintenant, déduit de la journée
    /// et du client présent. Après minuit, il ne reste qu'à servir le dernier client. Caché pendant le récap.
    /// </summary>
    public class ObjectiveView : MonoBehaviour
    {
        public const string OpenStand = "Open the stand";
        public const string WaitCustomer = "Wait for a customer";
        public const string TakeOrder = "Take the customer's order";
        public const string PrepareOrder = "Prepare the order";
        public const string ServeLastCustomer = "Serve the last customer";

        [Tooltip("Vide : celle de la scène.")]
        [SerializeField] private DayCycle day;
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private CustomerManager customers;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text objectiveText;

        private void Start()
        {
            day = HudLocator.Resolve(day);
            customers = HudLocator.Resolve(customers);
        }

        private void Update()
        {
            string objective = Current();
            HudLocator.SetVisible(panel, objective != null);
            if (objective != null && objectiveText != null && objectiveText.text != objective)
                objectiveText.text = objective;
        }

        /// <summary>L'objectif du moment, null s'il n'y en a pas (récap, ou pas de journée dans la scène).</summary>
        private string Current()
        {
            if (day == null || day.State == DayCycle.DayState.Recap)
                return null;

            if (day.State == DayCycle.DayState.Closed)
                return OpenStand;

            Customer customer = customers != null ? customers.Current : null;
            bool waiting = customer != null && customer.State == Customer.CustomerState.Waiting;
            if (waiting && !customer.IsOrderTaken)
                return TakeOrder;
            if (day.State == DayCycle.DayState.Closing)
                return ServeLastCustomer;
            if (waiting)
                return PrepareOrder;

            return WaitCustomer;
        }
    }
}
