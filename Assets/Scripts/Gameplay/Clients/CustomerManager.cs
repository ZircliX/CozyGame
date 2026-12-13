using System;
using System.Collections.Generic;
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

        [SerializeField] private OrderSettings orderSettings = new();

        [Tooltip("Délai avant le premier client après l'ouverture, en secondes.")]
        [SerializeField, Min(0f)] private float firstCustomerDelay = 1f;

        [Tooltip("Délai entre la dernière boisson servie à un client et l'apparition du suivant, en secondes.")]
        [SerializeField, Min(0f)] private float delayBetweenCustomers = 0.5f;

        private readonly System.Random random = new();
        private float timer;
        private bool warnedNoRecipe;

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
            timer = firstCustomerDelay;
        }

        /// <summary>Plus de nouveau client ; celui qui est présent reste jusqu'à être servi.</summary>
        public void StopAccepting() => AcceptingCustomers = false;

        private void Update()
        {
            if (!AcceptingCustomers || Current != null)
                return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
                SpawnCustomer();
        }

        private void SpawnCustomer()
        {
            List<RecipeData> recipes = reputation != null ? reputation.GetUnlocked<RecipeData>() : new List<RecipeData>();
            if (recipes.Count == 0 || customerPrefab == null)
            {
                if (!warnedNoRecipe)
                    Debug.LogWarning($"{name} : aucun client possible (prefab manquant ou aucune recette débloquée).", this);

                warnedNoRecipe = true;
                return;
            }

            CustomerOrder order = CustomerOrder.Generate(recipes, reputation.GetUnlocked<ToppingData>(), orderSettings, random);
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
                timer = delayBetweenCustomers;
            }

            OrderCompleted?.Invoke(customer);
        }

        private void OnLeft(Customer customer)
        {
            customer.ArrivedAtWindow -= OnArrivedAtWindow;
            customer.OrderTaken -= OnOrderTaken;
            customer.DrinkServed -= OnDrinkServed;
            customer.OrderCompleted -= OnOrderCompleted;
            customer.Left -= OnLeft;

            CustomerLeft?.Invoke(customer);
        }
    }
}
