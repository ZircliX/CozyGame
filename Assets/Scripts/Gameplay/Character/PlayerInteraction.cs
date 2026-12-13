using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Character
{
    /// <summary>
    /// Clic gauche (Interact) : interagit avec ce qui est visé.
    /// Clic droit (Release) : lâche l'objet tenu ; maintenu sur une cible, déclenche son action longue.
    /// </summary>
    [RequireComponent(typeof(Hands))]
    public class PlayerInteraction : MonoBehaviour
    {
        [Tooltip("Origine et direction du rayon d'interaction (la caméra).")]
        [SerializeField] private Transform viewPoint;
        [SerializeField, Min(0f)] private float range = 2.5f;
        [SerializeField] private LayerMask interactionMask = ~0;
        [Tooltip("Durée du maintien du clic droit pour une action longue (vider les toppings d'une tasse).")]
        [SerializeField, Min(0f)] private float holdDuration = 0.8f;

        private readonly List<IInteractable> candidates = new();
        private bool isReleasePressed;
        private bool holdDone;
        private IHoldInteractable holdTarget;
        private float holdTime;

        public Hands Hands { get; private set; }

        /// <summary>Point touché par le dernier <see cref="TryGetTarget"/> (ex : où poser sur un plateau).</summary>
        public Vector3 AimPoint { get; private set; }

        /// <summary>0 → 1 pendant le maintien du clic droit sur une cible valide (pour une jauge UI).</summary>
        public float HoldProgress => holdTarget != null && holdDuration > 0f ? holdTime / holdDuration : 0f;

        /// <summary>
        /// Le joueur agit en jeu (clic sur une cible, objet lâché, action longue), juste avant que l'action ait lieu :
        /// ce qu'elle déclenche (la commande d'un client à qui l'on parle) s'affiche après.
        /// </summary>
        public event Action<PlayerInteraction> ActionStarted;

        private void Awake()
        {
            Hands = GetComponent<Hands>();
        }

        private void Update()
        {
            if (isReleasePressed && !holdDone)
                UpdateHold();
            else
                ResetHold();
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            if (context.performed)
                TryInteract();
        }

        /// <summary>Interagit avec la cible visée. Rien ne se passe si le joueur est figé (composant désactivé).</summary>
        public bool TryInteract()
        {
            // PlayerInput appelle ses événements même sur un composant désactivé.
            if (!isActiveAndEnabled || !TryGetTarget(out IInteractable target))
                return false;

            ActionStarted?.Invoke(this);
            target.Interact(this);
            return true;
        }

        public void OnRelease(InputAction.CallbackContext context)
        {
            if (!isActiveAndEnabled)
            {
                isReleasePressed = false;
                return;
            }

            if (context.performed)
            {
                isReleasePressed = true;
                holdDone = false;
                if (Hands.IsHolding)
                {
                    ActionStarted?.Invoke(this);
                    Hands.Release();
                }
            }
            else if (context.canceled)
            {
                isReleasePressed = false;
            }
        }

        /// <summary>L'interactable visé qui accepte l'interaction maintenant. Public pour une future surbrillance / UI de prompt.</summary>
        public bool TryGetTarget(out IInteractable target)
        {
            target = null;
            if (!Raycast(out RaycastHit hit))
                return false;

            AimPoint = hit.point;

            // On remonte depuis le collider touché (souvent un enfant du mesh) :
            // un objet posé qui ne fait rien laisse la main à son support (tasse en main, on vise une tasse du plateau → on pose à côté).
            for (Transform current = hit.collider.transform; current != null; current = current.parent)
            {
                // Un objet peut porter plusieurs interactables (tasse : Carryable pour la prendre, Container pour la garnir).
                current.GetComponents(candidates);
                foreach (IInteractable candidate in candidates)
                {
                    if (candidate.CanInteract(this))
                    {
                        target = candidate;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Le composant <typeparamref name="T"/> de l'objet visé (ou de l'un de ses parents), qu'on puisse interagir avec lui ou non.
        /// Ex : la tasse visée, pour afficher son contenu.
        /// </summary>
        public bool TryGetAimed<T>(out T component) where T : Component
        {
            component = Raycast(out RaycastHit hit) ? hit.collider.GetComponentInParent<T>() : null;
            return component != null;
        }

        private void UpdateHold()
        {
            IHoldInteractable target = null;
            if (Raycast(out RaycastHit hit))
            {
                target = hit.collider.GetComponentInParent<IHoldInteractable>();
                if (target != null && !target.CanHoldInteract(this))
                    target = null;
            }

            // Changer de cible (ou regarder ailleurs) recommence le maintien.
            if (target != holdTarget)
            {
                holdTarget = target;
                holdTime = 0f;
            }

            if (holdTarget == null)
                return;

            holdTime += Time.deltaTime;
            if (holdTime < holdDuration)
                return;

            IHoldInteractable completed = holdTarget;
            holdDone = true;
            ResetHold();
            ActionStarted?.Invoke(this);
            completed.HoldInteract(this);
        }

        private void ResetHold()
        {
            holdTarget = null;
            holdTime = 0f;
        }

        // Triggers inclus : un ItemSlot peut n'avoir qu'un collider trigger.
        private bool Raycast(out RaycastHit hit) =>
            Physics.Raycast(viewPoint.position, viewPoint.forward, out hit, range, interactionMask, QueryTriggerInteraction.Collide);
    }
}
