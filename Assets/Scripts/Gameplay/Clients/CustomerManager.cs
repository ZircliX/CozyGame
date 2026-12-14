using System;
using System.Collections.Generic;
using CozyGame.Core;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using UnityEngine;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Fait venir les clients un par un tant que <see cref="AcceptingCustomers"/> est vrai (piloté par la journée).
    /// Le suivant est appelé dès que le précédent a reçu toute sa commande, pendant que celui-ci s'en va.
    /// Chaque commande est tirée parmi les recettes et toppings débloqués par la réputation.
    /// Relaie les événements des clients pour l'UI et les statistiques.
    /// </summary>
    public class CustomerManager : MonoBehaviour
    {
        [SerializeField] private Customer customerPrefab;

        [Tooltip("Où le client apparaît : un point que le joueur ne voit pas depuis le stand.")]
        [SerializeField] private Transform spawnPoint;

        [Tooltip("Points de passage, dans l'ordre, entre l'apparition et la fenêtre (pour contourner le décor et arriver de face).")]
        [SerializeField] private Transform[] arrivalPath = Array.Empty<Transform>();

        [Tooltip("Où le client attend ses boissons, devant la fenêtre du stand (à portée du joueur). Son axe Z donne l'orientation du client.")]
        [SerializeField] private Transform windowPoint;

        [Tooltip("Points de passage, dans l'ordre, entre la fenêtre et la sortie.")]
        [SerializeField] private Transform[] exitPath = Array.Empty<Transform>();

        [Tooltip("Où le client disparaît une fois servi : un point que le joueur ne voit pas depuis le stand.")]
        [SerializeField] private Transform exitPoint;

        [Tooltip("Vide : celui du même GameObject.")]
        [SerializeField] private ReputationManager reputation;

        private readonly System.Random random = new();
        // Tous les clients encore dans la scène : celui à servir et ceux qui s'en vont.
        private readonly List<Customer> present = new();
        private float timer;
        private bool warnedNoRecipe;
        private CustomerOrder scriptedOrder;

        /// <summary>
        /// Le client à servir (en route vers la fenêtre ou à la fenêtre), null s'il n'y en a pas.
        /// Un client entièrement servi n'est plus le client courant pendant qu'il s'en va.
        /// </summary>
        public Customer Current { get; private set; }
        public bool AcceptingCustomers { get; private set; }

        /// <summary>Un client est arrivé à la fenêtre et attend qu'on lui parle.</summary>
        public event Action<Customer> CustomerArrived;
        /// <summary>Le joueur a parlé au client : sa commande peut être affichée.</summary>
        public event Action<Customer> OrderTaken;
        public event Action<Customer, DrinkResult> DrinkServed;
        /// <summary>Un client a reçu toute sa commande et s'en va : le suivant peut venir.</summary>
        public event Action<Customer> OrderCompleted;
        /// <summary>Un client entièrement servi a atteint la sortie et disparaît.</summary>
        public event Action<Customer> CustomerLeft;

        private void Awake()
        {
            if (reputation == null)
                reputation = GetComponent<ReputationManager>();
        }

        public void StartAccepting()
        {
            AcceptingCustomers = true;
            timer = GameMetrics.Global.FirstCustomerDelay;
        }

        /// <summary>Plus de nouveau client ; celui qui est présent reste jusqu'à être servi.</summary>
        public void StopAccepting() => AcceptingCustomers = false;

        /// <summary>
        /// Le prochain client passera cette commande au lieu d'une commande tirée au hasard (client scripté du tutoriel).
        /// null annule une commande scriptée pas encore utilisée.
        /// </summary>
        public void SetScriptedOrder(CustomerOrder order) => scriptedOrder = order;

        /// <summary>
        /// Retire tout de suite tous les clients de la scène, y compris ceux qui s'en vont encore (fin de journée, derrière
        /// le récap : on ne doit pas les voir partir au début de la journée suivante). <see cref="CustomerLeft"/> est signalé pour chacun.
        /// </summary>
        public void RemoveAllCustomers()
        {
            Current = null;
            var removed = new List<Customer>(present);
            present.Clear();
            foreach (Customer customer in removed)
            {
                if (customer == null)
                    continue;

                Unsubscribe(customer);
                Destroy(customer.gameObject);
                CustomerLeft?.Invoke(customer);
            }
        }

        /// <summary>Debug : fait venir un client tout de suite, même stand fermé. False s'il y en a déjà un.</summary>
        public bool CallNextCustomerNow()
        {
            if (Current != null)
                return false;

            SpawnCustomer();
            return Current != null;
        }

        private void Update()
        {
            if (!AcceptingCustomers || Current != null)
                return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
                SpawnCustomer();
        }

        private static OrderSettings CurrentOrderSettings()
        {
            GameMetrics metrics = GameMetrics.Global;
            return new OrderSettings(metrics.TwoDrinksChance, metrics.MinToppingsPerDrink, metrics.MaxToppingsPerDrink);
        }

        private void SpawnCustomer()
        {
            List<RecipeData> recipes = reputation != null ? reputation.GetUnlocked<RecipeData>() : new List<RecipeData>();
            if ((recipes.Count == 0 && scriptedOrder == null) || customerPrefab == null)
            {
                if (!warnedNoRecipe)
                    Debug.LogWarning($"{name} : aucun client possible (prefab manquant ou aucune recette débloquée).", this);

                warnedNoRecipe = true;
                return;
            }

            CustomerOrder order = scriptedOrder ?? CustomerOrder.Generate(recipes, reputation.GetUnlocked<ToppingData>(), CurrentOrderSettings(), random);
            scriptedOrder = null;
            Transform spawn = spawnPoint != null ? spawnPoint : transform;
            Vector3 window = windowPoint != null ? windowPoint.position : spawn.position;
            Vector3 exit = exitPoint != null ? exitPoint.position : spawn.position;
            List<Vector3> arrival = PathTo(arrivalPath, window);
            List<Vector3> leaving = PathTo(exitPath, exit);

            Customer customer = Instantiate(customerPrefab, spawn.position, spawn.rotation);
            customer.name = customerPrefab.name;
            // Le modèle peut être un objet inactif de la scène.
            customer.gameObject.SetActive(true);
            Current = customer;
            present.Add(customer);

            customer.ArrivedAtWindow += OnArrivedAtWindow;
            customer.OrderTaken += OnOrderTaken;
            customer.DrinkServed += OnDrinkServed;
            customer.OrderCompleted += OnOrderCompleted;
            customer.Left += OnLeft;
            customer.Begin(order, arrival, leaving);
        }

        /// <summary>Les points de passage renseignés (les vides sont ignorés), puis la destination.</summary>
        private static List<Vector3> PathTo(Transform[] waypoints, Vector3 destination)
        {
            var path = new List<Vector3>();
            if (waypoints != null)
            {
                foreach (Transform waypoint in waypoints)
                {
                    if (waypoint != null)
                        path.Add(waypoint.position);
                }
            }

            path.Add(destination);
            return path;
        }

        private void OnArrivedAtWindow(Customer customer)
        {
            // Quel que soit son chemin d'arrivée, il se tourne vers le stand, selon l'orientation du point fenêtre.
            if (windowPoint != null)
                customer.transform.rotation = windowPoint.rotation;

            CustomerArrived?.Invoke(customer);
        }

        private void OnOrderTaken(Customer customer) => OrderTaken?.Invoke(customer);

        private void OnDrinkServed(Customer customer, DrinkResult result) => DrinkServed?.Invoke(customer, result);

        private void OnOrderCompleted(Customer customer)
        {
            if (customer == Current)
            {
                Current = null;
                timer = GameMetrics.Global.DelayBetweenCustomers;
            }

            OrderCompleted?.Invoke(customer);
        }

        private void OnLeft(Customer customer)
        {
            present.Remove(customer);
            Unsubscribe(customer);
            CustomerLeft?.Invoke(customer);
        }

        private void Unsubscribe(Customer customer)
        {
            customer.ArrivedAtWindow -= OnArrivedAtWindow;
            customer.OrderTaken -= OnOrderTaken;
            customer.DrinkServed -= OnDrinkServed;
            customer.OrderCompleted -= OnOrderCompleted;
            customer.Left -= OnLeft;
        }
    }
}
