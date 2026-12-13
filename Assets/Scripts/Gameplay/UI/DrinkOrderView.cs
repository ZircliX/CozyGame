using System.Collections.Generic;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Ticket de commande (en haut à gauche), affiché une fois que le joueur a parlé au client :
    /// une ligne par boisson (boisson + toppings), copiée depuis la ligne modèle « Order Icons ».
    /// Avec une boisson, le fond dépasse en haut de l'écran ; avec deux, le panneau s'agrandit et il est entier.
    /// Une boisson servie reçoit une coche si elle est réussie (score &gt; 0), une croix sinon ; chacun de ses toppings
    /// demandés reçoit une coche s'il était dans la tasse, une croix s'il manquait. Les marques sont posées en bas à droite
    /// de l'icône, quelle que soit la largeur de l'item dans la ligne.
    /// Le ticket reste affiché pendant que le client servi s'en va, jusqu'à sa sortie ou l'arrivée du client suivant.
    /// </summary>
    public class DrinkOrderView : MonoBehaviour
    {
        private class Row
        {
            public OrderedDrink Drink;
            public GameObject Root;
            public Transform DrinkItem;
            public readonly List<(ToppingData topping, Transform item)> Toppings = new();
        }

        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private CustomerManager customers;
        [Tooltip("Items de commande des boissons et toppings.")]
        [SerializeField] private UiCatalog catalog;
        [Tooltip("Le panneau « Drink Order Panel » (VerticalLayoutGroup + ContentSizeFitter).")]
        [SerializeField] private RectTransform panel;
        [Tooltip("Ligne modèle « Order Icons » : copiée pour chaque boisson, ses items d'exemple sont retirés.")]
        [SerializeField] private RectTransform rowTemplate;
        [Tooltip("Le « + » placé entre la boisson et chaque topping.")]
        [SerializeField] private GameObject plusTemplate;

        [Tooltip("Position du centre de la coche / croix par rapport au centre de l'icône (en bas à droite sur la maquette).")]
        [SerializeField] private Vector2 resultMarkOffset = new(19f, -23f);

        private readonly List<Row> rows = new();
        private Customer shownCustomer;

        private void Awake()
        {
            PrepareTemplate();
            HudLocator.SetVisible(panel != null ? panel.gameObject : null, false);
        }

        private void Start()
        {
            customers = HudLocator.Resolve(customers);
            if (customers == null)
                return;

            customers.CustomerArrived += OnCustomerArrived;
            customers.OrderTaken += OnOrderTaken;
            customers.DrinkServed += OnDrinkServed;
            customers.CustomerLeft += OnCustomerLeft;
        }

        private void OnDestroy()
        {
            if (customers == null)
                return;

            customers.CustomerArrived -= OnCustomerArrived;
            customers.OrderTaken -= OnOrderTaken;
            customers.DrinkServed -= OnDrinkServed;
            customers.CustomerLeft -= OnCustomerLeft;
        }

        /// <summary>Sort le « + » de la ligne modèle, vide celle-ci de ses items d'exemple et la cache.</summary>
        private void PrepareTemplate()
        {
            if (rowTemplate == null)
                return;

            if (plusTemplate != null)
            {
                plusTemplate.SetActive(false);
                plusTemplate.transform.SetParent(transform, false);
            }

            // Immédiat : la ligne modèle peut être copiée dès la prochaine commande.
            for (int i = rowTemplate.childCount - 1; i >= 0; i--)
                DestroyImmediate(rowTemplate.GetChild(i).gameObject);

            rowTemplate.gameObject.SetActive(false);
        }

        private void OnOrderTaken(Customer customer)
        {
            Clear();
            shownCustomer = customer;
            if (customer.Order == null || rowTemplate == null || panel == null)
                return;

            foreach (OrderedDrink drink in customer.Order.Drinks)
                rows.Add(BuildRow(drink));

            panel.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        private Row BuildRow(OrderedDrink drink)
        {
            RectTransform root = Instantiate(rowTemplate, panel);
            root.name = $"Order Icons ({drink.Recipe.name})";
            root.gameObject.SetActive(true);

            var row = new Row { Drink = drink, Root = root.gameObject };
            if (catalog != null && catalog.TryGet(drink.Recipe, out UiCatalog.RecipeEntry recipe) && recipe.OrderItem != null)
                row.DrinkItem = AddItem(recipe.OrderItem, root);
            else
                Debug.LogWarning($"{name} : pas d'item de commande pour la recette {drink.Recipe.name} dans le catalogue.", this);

            foreach (ToppingData topping in drink.Toppings)
            {
                if (catalog == null || !catalog.TryGet(topping, out UiCatalog.ToppingEntry entry) || entry.OrderItem == null)
                {
                    Debug.LogWarning($"{name} : pas d'item de commande pour le topping {topping.name} dans le catalogue.", this);
                    continue;
                }

                if (plusTemplate != null)
                    Instantiate(plusTemplate, root).SetActive(true);

                row.Toppings.Add((topping, AddItem(entry.OrderItem, root)));
            }

            return row;
        }

        private Transform AddItem(GameObject prefab, Transform row)
        {
            GameObject item = Instantiate(prefab, row);
            item.name = prefab.name;
            PinResultMarks(item.transform);
            HudLocator.SetResult(item.transform, null);
            return item.transform;
        }

        /// <summary>
        /// Les marques sont prévues à une position fixe dans l'item, mais l'item s'élargit selon la ligne (une boisson seule
        /// prend toute la largeur) : on les accroche à l'icône pour qu'elles la suivent.
        /// </summary>
        private void PinResultMarks(Transform item)
        {
            AspectRatioFitter iconFitter = item.GetComponentInChildren<AspectRatioFitter>(true);
            Transform icon = iconFitter != null ? iconFitter.transform : item.childCount > 0 ? item.GetChild(0) : null;
            if (icon == null)
                return;

            foreach (string markName in new[] { "Result_Right", "Result_Wrong" })
            {
                if (HudLocator.FindDeep(item, markName) is not RectTransform mark)
                    continue;

                mark.SetParent(icon, false);
                mark.anchorMin = mark.anchorMax = new Vector2(0.5f, 0.5f);
                mark.pivot = new Vector2(0.5f, 0.5f);
                mark.anchoredPosition = resultMarkOffset;
                mark.SetAsLastSibling();
            }
        }

        private void OnDrinkServed(Customer customer, DrinkResult result)
        {
            if (result == null)
                return;

            Row row = rows.Find(candidate => candidate.Drink == result.Ordered);
            if (row == null)
                return;

            HudLocator.SetResult(row.DrinkItem, result.IsSuccess);
            foreach ((ToppingData topping, Transform item) in row.Toppings)
                HudLocator.SetResult(item, Contains(result.CorrectToppings, topping));
        }

        // Le client servi a disparu : on range son ticket (s'il est toujours affiché).
        private void OnCustomerLeft(Customer customer)
        {
            if (customer == shownCustomer)
                Hide();
        }

        // Un nouveau client est à la fenêtre : le ticket du précédent n'a plus lieu d'être.
        private void OnCustomerArrived(Customer customer)
        {
            if (customer != shownCustomer)
                Hide();
        }

        private void Hide()
        {
            Clear();
            shownCustomer = null;
            HudLocator.SetVisible(panel != null ? panel.gameObject : null, false);
        }

        private void Clear()
        {
            foreach (Row row in rows)
            {
                // Cachée tout de suite : Destroy n'agit qu'en fin de frame.
                row.Root.SetActive(false);
                Destroy(row.Root);
            }

            rows.Clear();
        }

        private static bool Contains(IReadOnlyList<ToppingData> toppings, ToppingData topping)
        {
            if (toppings == null)
                return false;

            foreach (ToppingData candidate in toppings)
            {
                if (candidate == topping)
                    return true;
            }

            return false;
        }
    }
}
