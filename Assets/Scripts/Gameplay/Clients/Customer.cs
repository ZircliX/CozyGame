using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Client (bonhomme de neige) : suit son chemin d'arrivée jusqu'à la fenêtre du stand, attend ses boissons,
    /// puis suit son chemin de sortie et disparaît.
    /// À la fenêtre, un premier clic gauche lui parle : il donne sa commande (<see cref="TakeOrder"/>).
    /// Ensuite, clic gauche avec une tasse remplie en main : la boisson lui est donnée et notée (<see cref="CustomerOrder.Serve"/>).
    /// Créé par le <see cref="CustomerManager"/>.
    /// </summary>
    public class Customer : MonoBehaviour, IInteractable, IInteractionPrompt
    {
        public enum CustomerState
        {
            Arriving,
            Waiting,
            Leaving,
        }

        [Tooltip("Vitesse de déplacement, en m/s.")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 3.5f;

        private Vector3[] exitPath = Array.Empty<Vector3>();

        public CustomerOrder Order { get; private set; }
        public CustomerState State { get; private set; } = CustomerState.Arriving;
        /// <summary>Le joueur lui a parlé : sa commande est connue et il accepte les tasses.</summary>
        public bool IsOrderTaken { get; private set; }

        /// <summary>Le client est à la fenêtre et attend qu'on lui parle.</summary>
        public event Action<Customer> ArrivedAtWindow;
        /// <summary>Le joueur lui a parlé : c'est le moment d'afficher sa commande et sa phrase.</summary>
        public event Action<Customer> OrderTaken;
        public event Action<Customer, DrinkResult> DrinkServed;
        /// <summary>Il a reçu toutes ses boissons : il part (<see cref="CustomerState.Leaving"/>).</summary>
        public event Action<Customer> OrderCompleted;
        /// <summary>Le client, entièrement servi, a atteint la sortie ; il est détruit juste après.</summary>
        public event Action<Customer> Left;

        /// <summary>Donne sa commande au client et l'envoie tout droit vers la fenêtre.</summary>
        public void Begin(CustomerOrder order, Vector3 windowPosition, Vector3 exitPosition) =>
            Begin(order, new[] { windowPosition }, new[] { exitPosition });

        /// <summary>
        /// Donne sa commande au client et l'envoie vers la fenêtre par les points de <paramref name="arrivalPath"/>
        /// (le dernier est la fenêtre). Servi, il partira par ceux de <paramref name="exitPath"/> (le dernier est la sortie).
        /// </summary>
        public void Begin(CustomerOrder order, IReadOnlyList<Vector3> arrivalPath, IReadOnlyList<Vector3> exitPath)
        {
            Order = order;
            this.exitPath = exitPath != null ? new List<Vector3>(exitPath).ToArray() : Array.Empty<Vector3>();
            State = CustomerState.Arriving;
            IsOrderTaken = false;
            _ = ArriveAsync(arrivalPath != null ? new List<Vector3>(arrivalPath).ToArray() : Array.Empty<Vector3>());
        }

        /// <summary>Le joueur lui parle à la fenêtre : il donne sa commande. Sans effet avant son arrivée ou une seconde fois.</summary>
        public void TakeOrder()
        {
            if (State != CustomerState.Waiting || IsOrderTaken)
                return;

            IsOrderTaken = true;
            OrderTaken?.Invoke(this);
        }

        /// <summary>Le client a donné sa commande, il lui reste une boisson à recevoir et la tasse contient une boisson.</summary>
        public bool CanServe(Container cup) =>
            State == CustomerState.Waiting && IsOrderTaken && Order is { IsComplete: false } && cup != null && cup.Ingredients.Count > 0;

        /// <summary>Note la tasse, la lâche (elle disparaît ou retourne vide à sa place), et part si tout est servi.</summary>
        public DrinkResult Serve(Container cup)
        {
            if (!CanServe(cup))
                return null;

            // Noter avant de lâcher : une tasse lâchée est vidée.
            DrinkResult result = Order.Serve(cup.Ingredients, cup.Toppings);
            if (cup.TryGetComponent(out Carryable carryable))
                carryable.Release();

            DrinkServed?.Invoke(this, result);

            if (Order.IsComplete)
            {
                // Annoncé avant de partir : une sortie à deux pas atteinte tout de suite ne doit pas passer devant.
                State = CustomerState.Leaving;
                OrderCompleted?.Invoke(this);
                _ = LeaveAsync();
            }

            return result;
        }

        // Tant que la commande n'est pas prise, on peut toujours lui parler, mains vides ou non.
        public bool CanInteract(PlayerInteraction interactor) =>
            State == CustomerState.Waiting
            && (!IsOrderTaken || (interactor.Hands.TryGetHeld(out Container cup) && CanServe(cup)));

        public string GetPrompt(PlayerInteraction interactor) => IsOrderTaken ? "Serve" : "Talk";

        public void Interact(PlayerInteraction interactor)
        {
            if (!IsOrderTaken)
                TakeOrder();
            else if (interactor.Hands.TryGetHeld(out Container cup))
                Serve(cup);
        }

        private async Awaitable ArriveAsync(Vector3[] path)
        {
            if (!await FollowAsync(path))
                return;

            State = CustomerState.Waiting;
            ArrivedAtWindow?.Invoke(this);
        }

        private async Awaitable LeaveAsync()
        {
            if (!await FollowAsync(exitPath))
                return;

            Left?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>Passe par chaque point dans l'ordre. Renvoie false si le client a été détruit en route.</summary>
        private async Awaitable<bool> FollowAsync(Vector3[] path)
        {
            foreach (Vector3 point in path)
            {
                if (!await MoveToAsync(point))
                    return false;
            }

            return true;
        }

        /// <summary>Avance en ligne droite vers la cible. Renvoie false si le client a été détruit en route.</summary>
        private async Awaitable<bool> MoveToAsync(Vector3 target)
        {
            try
            {
                while ((transform.position - target).sqrMagnitude > 0.0001f)
                {
                    Vector3 next = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
                    Vector3 direction = next - transform.position;
                    direction.y = 0f;
                    if (direction.sqrMagnitude > 0.000001f)
                        transform.rotation = Quaternion.LookRotation(direction);

                    transform.position = next;
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                return false;
            }

            transform.position = target;
            return true;
        }
    }
}
