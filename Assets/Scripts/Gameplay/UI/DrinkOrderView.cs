using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using DG.Tweening;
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
    /// Le ticket descend du haut de l'écran à la prise de commande ; une fois la commande complète, il reste le temps de lire
    /// les coches puis remonte et disparaît (au plus tard à la sortie du client ou à l'arrivée du suivant).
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

        [Tooltip("Durée du glissement du ticket (arrivée et départ), en secondes.")]
        [SerializeField, Min(0f)] private float slideDuration = 0.35f;
        [Tooltip("Temps laissé pour lire les coches une fois la commande complète, avant que le ticket remonte, en secondes.")]
        [SerializeField, Min(0f)] private float hideDelay = 2.5f;

        private readonly List<Row> rows = new();
        private Customer shownCustomer;
        private Vector2 restPosition;

        private void Awake()
        {
            PrepareTemplate();
            if (panel != null)
                restPosition = panel.anchoredPosition;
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
            customers.OrderCompleted += OnOrderCompleted;
            customers.CustomerLeft += OnCustomerLeft;
        }

        private void OnDestroy()
        {
            if (customers == null)
                return;

            customers.CustomerArrived -= OnCustomerArrived;
            customers.OrderTaken -= OnOrderTaken;
            customers.DrinkServed -= OnDrinkServed;
            customers.OrderCompleted -= OnOrderCompleted;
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
            GameAudio.Play(GameAudio.Sounds.OrderDisplay, GameAudio.Sounds.OrderDisplayDelay);

            // Arrive d'au-dessus de l'écran.
            panel.DOKill();
            panel.anchoredPosition = HiddenPosition();
            panel.DOAnchorPos(restPosition, slideDuration).SetEase(Ease.OutBack, 0.8f).SetLink(panel.gameObject);
        }

        /// <summary>Juste au-dessus du bord haut de l'écran (le panneau est ancré en haut).</summary>
        private Vector2 HiddenPosition() => restPosition + Vector2.up * (panel.rect.height + 40f);

        // Commande donnée : le temps de voir les coches, puis le ticket remonte.
        private void OnOrderCompleted(Customer customer)
        {
            if (customer == shownCustomer)
                _ = SlideOutAsync(customer);
        }

        private async Awaitable SlideOutAsync(Customer customer)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(hideDelay, destroyCancellationToken);
                if (customer != shownCustomer)
                    return;

                panel.DOKill();
                panel.DOAnchorPos(HiddenPosition(), slideDuration).SetEase(Ease.InBack, 0.8f).SetLink(panel.gameObject);
                await Awaitable.WaitForSecondsAsync(slideDuration, destroyCancellationToken);
                if (customer == shownCustomer)
                    Hide();
            }
            catch (OperationCanceledException)
            {
                // HUD détruit.
            }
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

            GameAudio.PlayJingle(result.IsSuccess ? GameAudio.Sounds.OrderResultGood : GameAudio.Sounds.OrderResultBad);

            Row row = rows.Find(candidate => candidate.Drink == result.Ordered);
            if (row == null)
                return;

            ShowResult(row.DrinkItem, result.IsSuccess, 0f);
            float delay = 0f;
            foreach ((ToppingData topping, Transform item) in row.Toppings)
                ShowResult(item, Contains(result.CorrectToppings, topping), delay += MarkStagger);
        }

        // Les marques d'une boisson apparaissent l'une après l'autre.
        private const float MarkStagger = 0.12f;

        private static void ShowResult(Transform item, bool right, float delay)
        {
            HudLocator.SetResult(item, right);
            if (item != null)
                UiAnimations.Spawn(HudLocator.FindDeep(item, right ? "Result_Right" : "Result_Wrong"), 0.35f, delay);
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
            if (panel == null)
                return;

            panel.DOKill();
            panel.anchoredPosition = restPosition;
            HudLocator.SetVisible(panel.gameObject, false);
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
