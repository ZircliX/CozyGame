using System;
using System.Collections.Generic;
using CozyGame.Core;
using CozyGame.Gameplay.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.Character
{
    /// <summary>
    /// Clic gauche (Interact) : interagit avec ce qui est visé.
    /// Clic droit (Release) maintenu : lâche l'objet tenu ; mains vides, déclenche l'action longue de la cible visée
    /// (vider les toppings d'une tasse). Un simple clic droit ne fait rien. <see cref="HoldProgress"/> alimente la jauge.
    /// </summary>
    [RequireComponent(typeof(Hands))]
    public class PlayerInteraction : MonoBehaviour
    {
        [Tooltip("Origine et direction du rayon d'interaction (la caméra).")]
        [SerializeField] private Transform viewPoint;
        [SerializeField] private LayerMask interactionMask = ~0;

        private readonly List<IInteractable> candidates = new();
        private bool isReleasePressed;
        private bool holdDone;
        // L'objet tenu (à lâcher) ou l'IHoldInteractable visé.
        private object holdTarget;
        private float holdTime;

        public Hands Hands { get; private set; }

        /// <summary>Point touché par le dernier <see cref="TryGetTarget"/> (ex : où poser sur un plateau).</summary>
        public Vector3 AimPoint { get; private set; }

        /// <summary>0 → 1 pendant le maintien du clic droit, quand il mène à une action (jauge autour du viseur).</summary>
        public float HoldProgress => holdTarget != null && HoldDuration > 0f ? holdTime / HoldDuration : 0f;

        private static float HoldDuration => GameMetrics.Global.HoldDuration;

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
            if (context.performed)
                PressRelease();
            else if (context.canceled)
                EndRelease();
        }

        /// <summary>Clic droit enfoncé : le maintien commence. Ignoré si le joueur est figé.</summary>
        public void PressRelease()
        {
            if (!isActiveAndEnabled)
                return;

            isReleasePressed = true;
            holdDone = false;
        }

        /// <summary>Clic droit relâché : le maintien en cours est abandonné.</summary>
        public void EndRelease()
        {
            isReleasePressed = false;
            ResetHold();
        }

        private void OnDisable() => EndRelease();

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
            object target = Hands.IsHolding ? Hands.Held : AimedHoldTarget();

            // Changer de cible (ou regarder ailleurs) recommence le maintien.
            if (!ReferenceEquals(target, holdTarget))
            {
                holdTarget = target;
                holdTime = 0f;
            }

            if (holdTarget == null)
                return;

            holdTime += Time.deltaTime;
            if (holdTime < HoldDuration)
                return;

            object completed = holdTarget;
            holdDone = true;
            ResetHold();
            ActionStarted?.Invoke(this);
            if (completed is IHoldInteractable holdInteractable)
                holdInteractable.HoldInteract(this);
            else
                Hands.Release();
        }

        /// <summary>
        /// Ce que ferait un clic droit maintenu maintenant : lâcher l'objet tenu (« Throw away the cup ») ou, mains vides,
        /// l'action longue de la cible visée (« Remove the toppings »). Null s'il ne ferait rien.
        /// </summary>
        public string GetHoldPrompt()
        {
            if (Hands.IsHolding)
                return Hands.Held.ReleasePrompt;

            IHoldInteractable target = AimedHoldTarget();
            return target?.GetHoldPrompt(this);
        }

        private IHoldInteractable AimedHoldTarget()
        {
            if (!Raycast(out RaycastHit hit))
                return null;

            var target = hit.collider.GetComponentInParent<IHoldInteractable>();
            return target != null && target.CanHoldInteract(this) ? target : null;
        }

        /// <summary>Un composant ou une interface de l'objet visé (ou de l'un de ses parents), qu'on puisse agir dessus ou non.</summary>
        public bool TryGetAimedInterface<T>(out T found) where T : class
        {
            found = Raycast(out RaycastHit hit) ? hit.collider.GetComponentInParent<T>() : null;
            return found != null;
        }

        private void ResetHold()
        {
            holdTarget = null;
            holdTime = 0f;
        }

        // Triggers inclus : un ItemSlot peut n'avoir qu'un collider trigger.
        private bool Raycast(out RaycastHit hit) =>
            Physics.Raycast(viewPoint.position, viewPoint.forward, out hit, GameMetrics.Global.InteractionRange, interactionMask, QueryTriggerInteraction.Collide);
    }
}
