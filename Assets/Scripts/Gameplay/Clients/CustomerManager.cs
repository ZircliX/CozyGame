using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using UnityEngine;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Fait venir les clients un par un tant que <see cref="AcceptingCustomers"/> est vrai (piloté par la journée).
    /// Chaque commande est tirée parmi les recettes et toppings débloqués par la réputation.
    /// Relaie les événements du client courant pour l'UI et les statistiques.
    /// </summary>
    public class CustomerManager : MonoBehaviour
    {
        [SerializeField] private Customer customerPrefab;

        [Tooltip("Où le client apparaît.")]
        [SerializeField] private Transform spawnPoint;

        [Tooltip("Où le client attend ses boissons, devant la fenêtre du stand (à portée du joueur). Son axe Z donne l'orientation du client.")]
        [SerializeField] private Transform windowPoint;

        [Tooltip("Où le client disparaît une fois servi.")]
        [SerializeField] private Transform exitPoint;

        [Tooltip("Vide : celui du même GameObject.")]
        [SerializeField] private ReputationManager reputation;

        [SerializeField] private OrderSettings orderSettings = new();

        [Tooltip("Délai avant le premier client après l'ouverture, en secondes.")]
        [SerializeField, Min(0f)] private float firstCustomerDelay = 1f;

        [Tooltip("Délai entre le départ d'un client et l'arrivée du suivant, en secondes.")]
        [SerializeField, Min(0f)] private float delayBetweenCustomers = 3f;

        private readonly System.Random random = new();
        private float timer;
        private bool warnedNoRecipe;

        /// <summary>Le client présent (en route, à la fenêtre ou en train de partir), null s'il n'y en a pas.</summary>
        public Customer Current { get; private set; }
        public bool AcceptingCustomers { get; private set; }

        /// <summary>Un client est arrivé à la fenêtre : sa commande peut être affichée.</summary>
        public event Action<Customer> CustomerArrived;
        public event Action<Customer, DrinkResult> DrinkServed;
        /// <summary>Un client entièrement servi est parti.</summary>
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

            Customer customer = Instantiate(customerPrefab, spawn.position, spawn.rotation);
            customer.name = customerPrefab.name;
            // Le modèle peut être un objet inactif de la scène.
            customer.gameObject.SetActive(true);
            Current = customer;

            customer.ArrivedAtWindow += OnArrivedAtWindow;
            customer.DrinkServed += OnDrinkServed;
            customer.Left += OnLeft;
            customer.Begin(order, window, exit);
        }

        private void OnArrivedAtWindow(Customer customer)
        {
            // Il arrive de côté : on le tourne vers le stand, selon l'orientation du point fenêtre.
            if (windowPoint != null)
                customer.transform.rotation = windowPoint.rotation;

            CustomerArrived?.Invoke(customer);
        }

        private void OnDrinkServed(Customer customer, DrinkResult result) => DrinkServed?.Invoke(customer, result);

        private void OnLeft(Customer customer)
        {
            customer.ArrivedAtWindow -= OnArrivedAtWindow;
            customer.DrinkServed -= OnDrinkServed;
            customer.Left -= OnLeft;

            if (customer == Current)
            {
                Current = null;
                timer = delayBetweenCustomers;
            }

            CustomerLeft?.Invoke(customer);
        }
    }
}
