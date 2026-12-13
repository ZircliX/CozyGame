using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Character;
using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Surface où poser des <see cref="Carryable"/> : plateau de toppings, comptoir...
    /// Un objet par point d'ancrage ; il est posé sur le point libre le plus proche de l'endroit visé.
    /// Ajoutez un collider (un trigger plat suffit) sur ce même GameObject pour que le joueur puisse le viser.
    /// </summary>
    public class ItemSlot : MonoBehaviour, IInteractable, ICarryHolder, IInteractionPrompt
    {
        [Tooltip("Un point par objet posé. Vide : un seul objet, posé sur le transform du slot.")]
        [SerializeField] private Transform[] anchors;

        private readonly List<Carryable> items = new();
        private Transform[] points;
        private Carryable[] occupants; // occupants[i] est posé sur points[i]
        private Collider[] ownColliders;

        public IReadOnlyList<Carryable> Items => items;
        public bool IsEmpty => items.Count == 0;
        public bool IsFull => items.Count >= points.Length;

        public event Action<ItemSlot> ItemChanged;

        private void Awake()
        {
            points = anchors is { Length: > 0 } ? anchors : new[] { transform };
            occupants = new Carryable[points.Length];

            // Seulement ceux du slot : les objets posés deviennent des enfants et ont leurs propres colliders.
            ownColliders = GetComponents<Collider>();
        }

        public bool CanAccept(Carryable item) => item != null && !IsFull && Accepts(item);

        /// <summary>Pose l'objet sur le point libre le plus proche du centre.</summary>
        public bool TryPlace(Carryable item) => TryPlace(item, transform.position);

        /// <summary>Pose l'objet sur le point libre le plus proche de <paramref name="near"/> (l'endroit visé).</summary>
        public bool TryPlace(Carryable item, Vector3 near)
        {
            if (!CanAccept(item))
                return false;

            int index = FindNearest(near, occupied: false);
            item.AttachTo(this, points[index], collidersEnabled: true);
            occupants[index] = item;
            items.Add(item);
            OnContentChanged();
            return true;
        }

        /// <summary>L'objet posé le plus proche de <paramref name="point"/>, null si le slot est vide.</summary>
        public Carryable GetNearestItem(Vector3 point)
        {
            int index = FindNearest(point, occupied: true);
            return index >= 0 ? occupants[index] : null;
        }

        // Mains pleines : on pose. Mains vides : on reprend l'objet le plus proche (si le joueur vise le slot plutôt que l'objet).
        public bool CanInteract(PlayerInteraction interactor) =>
            interactor.Hands.IsHolding ? CanAccept(interactor.Hands.Held) : !IsEmpty;

        public string GetPrompt(PlayerInteraction interactor) => interactor.Hands.IsHolding ? "Put down" : "Take";

        public void Interact(PlayerInteraction interactor)
        {
            if (interactor.Hands.IsHolding)
                interactor.Hands.PlaceIn(this, interactor.AimPoint);
            else
                interactor.Hands.PickUp(GetNearestItem(interactor.AimPoint));
        }

        /// <summary>Filtre des objets acceptés, en plus de la place disponible. Tout est accepté par défaut.</summary>
        protected virtual bool Accepts(Carryable item) => true;

        void ICarryHolder.OnItemRemoved(Carryable item)
        {
            int index = Array.FindIndex(occupants, occupant => ReferenceEquals(occupant, item));
            if (index < 0)
                return;

            occupants[index] = null;
            items.Remove(item);
            OnContentChanged();
        }

        private int FindNearest(Vector3 point, bool occupied)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < points.Length; i++)
            {
                bool isOccupied = occupants[i] != null;
                if (isOccupied != occupied)
                    continue;

                float distance = (points[i].position - point).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private void OnContentChanged()
        {
            // Slot plein : son collider s'efface pour que le rayon du joueur atteigne à coup sûr les objets posés.
            // Avec un collider plat (plateau), les objets restent visables même quand il reste de la place.
            foreach (Collider slotCollider in ownColliders)
                slotCollider.enabled = !IsFull;

            ItemChanged?.Invoke(this);
        }
    }
}
