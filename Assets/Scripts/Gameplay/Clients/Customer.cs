using System;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Clients
{
    /// <summary>
    /// Client (bonhomme de neige) : arrive jusqu'à la fenêtre du stand, attend ses boissons, puis repart et disparaît.
    /// Clic gauche avec une tasse remplie en main : la boisson lui est donnée et notée (<see cref="CustomerOrder.Serve"/>).
    /// Créé par le <see cref="CustomerManager"/>.
    /// </summary>
    public class Customer : MonoBehaviour, IInteractable
    {
        public enum CustomerState
        {
            Arriving,
            Waiting,
            Leaving,
        }

        [Tooltip("Vitesse de déplacement, en m/s.")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 2f;

        private Vector3 exitPosition;

        public CustomerOrder Order { get; private set; }
        public CustomerState State { get; private set; } = CustomerState.Arriving;

        /// <summary>Le client est à la fenêtre : c'est le moment d'afficher sa commande.</summary>
        public event Action<Customer> ArrivedAtWindow;
        public event Action<Customer, DrinkResult> DrinkServed;
        /// <summary>Le client, entièrement servi, a atteint la sortie ; il est détruit juste après.</summary>
        public event Action<Customer> Left;

        /// <summary>Donne sa commande au client et l'envoie vers la fenêtre.</summary>
        public void Begin(CustomerOrder order, Vector3 windowPosition, Vector3 exitPosition)
        {
            Order = order;
            this.exitPosition = exitPosition;
            State = CustomerState.Arriving;
            _ = ArriveAsync(windowPosition);
        }

        /// <summary>Le client attend, il lui reste une boisson à recevoir et la tasse contient une boisson.</summary>
        public bool CanServe(Container cup) =>
            State == CustomerState.Waiting && Order is { IsComplete: false } && cup != null && cup.Ingredients.Count > 0;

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
                _ = LeaveAsync();

            return result;
        }

        public bool CanInteract(PlayerInteraction interactor) =>
            interactor.Hands.TryGetHeld(out Container cup) && CanServe(cup);

        public void Interact(PlayerInteraction interactor)
        {
            if (interactor.Hands.TryGetHeld(out Container cup))
                Serve(cup);
        }

        private async Awaitable ArriveAsync(Vector3 windowPosition)
        {
            if (!await MoveToAsync(windowPosition))
                return;

            State = CustomerState.Waiting;
            ArrivedAtWindow?.Invoke(this);
        }

        private async Awaitable LeaveAsync()
        {
            State = CustomerState.Leaving;
            if (!await MoveToAsync(exitPosition))
                return;

            Left?.Invoke(this);
            Destroy(gameObject);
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
