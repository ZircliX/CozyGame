using System.Collections.Generic;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Progression;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Bulle de dialogue (en bas) : quand le joueur parle au client, il dit sa commande
    /// (« Hello! I'd love a mulled wine with cinnamon, please. »). Elle disparaît dès la première action du joueur
    /// en jeu (prendre une bouteille, lancer une machine...) ; la commande reste lisible sur le ticket.
    /// </summary>
    public class DialogueView : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private CustomerManager customers;
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("Noms affichés des boissons et toppings.")]
        [SerializeField] private UiCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text dialogueText;

        private void Awake() => HudLocator.SetVisible(panel, false);

        private void Start()
        {
            player = HudLocator.Resolve(player);
            if (player != null)
                player.ActionStarted += OnPlayerAction;

            customers = HudLocator.Resolve(customers);
            if (customers == null)
                return;

            customers.OrderTaken += OnOrderTaken;
            customers.OrderCompleted += OnOrderCompleted;
        }

        private void OnDestroy()
        {
            if (player != null)
                player.ActionStarted -= OnPlayerAction;

            if (customers == null)
                return;

            customers.OrderTaken -= OnOrderTaken;
            customers.OrderCompleted -= OnOrderCompleted;
        }

        private void OnOrderTaken(Customer customer)
        {
            if (dialogueText != null)
                dialogueText.text = customer.Order != null && customer.Order.Greeting != null ? customer.Order.Greeting : Sentence(customer.Order);

            if (HudLocator.SetVisibleChanged(panel, true))
                GameAudio.Play(GameAudio.Sounds.DialogueOpen);
        }

        private void OnPlayerAction(PlayerInteraction _) => Hide();

        private void OnOrderCompleted(Customer customer) => Hide();

        private void Hide()
        {
            if (HudLocator.SetVisibleChanged(panel, false))
                GameAudio.Play(GameAudio.Sounds.DialogueClose);
        }

        private string Sentence(CustomerOrder order)
        {
            var drinks = new List<(string drink, IReadOnlyList<string> toppings)>();
            if (order != null)
            {
                foreach (OrderedDrink drink in order.Drinks)
                {
                    var toppings = new List<string>(drink.Toppings.Count);
                    foreach (ToppingData topping in drink.Toppings)
                        toppings.Add(NameOf(topping));

                    drinks.Add((NameOf(drink.Recipe), toppings));
                }
            }

            return OrderSentence.Build(drinks);
        }

        private string NameOf(UnlockableData item) =>
            catalog != null ? catalog.NameOf(item) : item != null ? item.DisplayName : string.Empty;
    }
}
