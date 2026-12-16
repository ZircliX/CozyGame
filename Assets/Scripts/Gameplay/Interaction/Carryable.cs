using System;
using CozyGame.Gameplay.Character;
using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Objet que le joueur peut prendre en main et poser dans un <see cref="ItemSlot"/>. Pas de physique libre :
    /// lâché (clic droit) ou utilisé, il retourne seul à son emplacement d'origine,
    /// ou disparaît s'il a été créé par une <see cref="ItemSource"/> (lancé d'abord s'il est <see cref="Throwable"/>).
    /// </summary>
    public class Carryable : MonoBehaviour, IInteractable, IInteractionPrompt
    {
        [Tooltip("Durée du retour à l'emplacement d'origine.")]
        [SerializeField, Min(0f)] private float returnDuration = 0.35f;

        [Tooltip("Rotation ajoutée quand l'objet est en main, pour tourner sa face avant (l'étiquette d'une bouteille...) vers le joueur, " +
                 "ou incliner une tasse pour qu'on voie ce qu'elle contient.")]
        [SerializeField] private Vector3 heldRotation;

        [Tooltip("Décalage par rapport au point de prise quand l'objet est en main (repère du point de prise).")]
        [SerializeField] private Vector3 heldPosition;

        private Collider[] colliders;
        private Transform homeParent;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private bool despawnOnRelease;

        internal ICarryHolder Holder { get; private set; }

        public bool IsHeld => Holder is Hands;
        public ItemSlot Slot => Holder as ItemSlot;
        public bool IsReturning { get; private set; }
        /// <summary>Créé par une source : lâché, il disparaît au lieu de retourner à sa place.</summary>
        public bool DisappearsOnRelease => despawnOnRelease;
        /// <summary>Orientation de l'objet en main, par rapport au point de prise (voir <see cref="heldRotation"/>).</summary>
        public Quaternion HeldRotation => Quaternion.Euler(heldRotation);
        /// <summary>Position de l'objet en main, par rapport au point de prise (voir <see cref="heldPosition"/>).</summary>
        public Vector3 HeldPosition => heldPosition;

        /// <summary>Appelé quand l'objet est lâché, juste avant qu'il reparte à sa place ou disparaisse.</summary>
        public event Action<Carryable> Released;

        private void Awake()
        {
            colliders = GetComponentsInChildren<Collider>(true);

            // Triggers : le rayon du joueur les touche toujours, mais un objet posé tout contre lui ne le repousse pas
            // (le CharacterController ignore les triggers).
            foreach (Collider itemCollider in colliders)
                itemCollider.isTrigger = true;
            homeParent = transform.parent;
            transform.GetLocalPositionAndRotation(out homePosition, out homeRotation);

            // L'objet est toujours tenu, posé ou à sa place : un Rigidbody éventuel ne doit pas le faire tomber.
            if (TryGetComponent(out Rigidbody body))
                body.isKinematic = true;
        }

        private void OnDestroy() => Detach();

        public bool CanInteract(PlayerInteraction interactor) => !IsHeld && !IsReturning && !interactor.Hands.IsHolding;

        public void Interact(PlayerInteraction interactor) => interactor.Hands.PickUp(this);

        public string GetPrompt(PlayerInteraction interactor) => "Take";

        /// <summary>
        /// Ce que fait le clic droit maintenu quand on le tient : « Throw away the cup » s'il disparaît une fois lâché
        /// (créé par une source), « Put back the wine » s'il retourne à sa place.
        /// </summary>
        public string ReleasePrompt
        {
            get
            {
                string itemName = TryGetComponent(out ICarryName named) && !string.IsNullOrEmpty(named.CarryName)
                    ? named.CarryName
                    : name.Replace("(Clone)", string.Empty).Trim();
                return $"{(despawnOnRelease ? "Throw away" : "Put back")} the {itemName.ToLowerInvariant()}";
            }
        }

        /// <summary>Crée un exemplaire qui disparaîtra (au lieu de retourner à sa place) quand il sera lâché ou utilisé.</summary>
        public static Carryable Spawn(Carryable prefab, Vector3 position, Quaternion rotation)
        {
            Carryable item = Instantiate(prefab, position, rotation);
            item.despawnOnRelease = true;
            return item;
        }

        /// <summary>Lâché ou utilisé : retourne seul à son emplacement d'origine, ou disparaît s'il vient d'une source.</summary>
        public void Release()
        {
            Detach();
            Released?.Invoke(this);

            if (despawnOnRelease)
                Destroy(gameObject);
            else
                _ = ReturnHomeAsync();
        }

        /// <summary>
        /// Appelé par <see cref="Throwable"/> : quitte son détenteur sans repartir ni disparaître, contenu compris
        /// (<see cref="Released"/> n'est pas appelé). Sans collider : il n'est plus visable.
        /// </summary>
        internal void LetGo()
        {
            Detach();
            transform.SetParent(null, true);
            SetColliders(false);
        }

        /// <summary>Appelé par <see cref="Hands"/> et <see cref="ItemSlot"/> : accroche l'objet à son nouveau détenteur.</summary>
        internal void AttachTo(ICarryHolder holder, Transform anchor, bool collidersEnabled) =>
            AttachTo(holder, anchor, collidersEnabled, Quaternion.identity);

        internal void AttachTo(ICarryHolder holder, Transform anchor, bool collidersEnabled, Quaternion localRotation) =>
            AttachTo(holder, anchor, collidersEnabled, Vector3.zero, localRotation);

        internal void AttachTo(ICarryHolder holder, Transform anchor, bool collidersEnabled, Vector3 localPosition, Quaternion localRotation)
        {
            Detach();
            IsReturning = false;
            Holder = holder;

            // Objet porté : sans collider, il ne bloque pas le rayon du joueur.
            SetColliders(collidersEnabled);
            transform.SetParent(anchor, true);
            transform.SetLocalPositionAndRotation(localPosition, localRotation);
        }

        private async Awaitable ReturnHomeAsync()
        {
            IsReturning = true;
            SetColliders(false);
            transform.SetParent(homeParent, true);
            transform.GetLocalPositionAndRotation(out Vector3 startPosition, out Quaternion startRotation);

            try
            {
                for (float time = 0f; time < returnDuration; time += Time.deltaTime)
                {
                    float t = Mathf.SmoothStep(0f, 1f, time / returnDuration);
                    transform.SetLocalPositionAndRotation(
                        Vector3.Lerp(startPosition, homePosition, t),
                        Quaternion.Slerp(startRotation, homeRotation, t));

                    await Awaitable.NextFrameAsync(destroyCancellationToken);

                    // Repris en route (AttachTo) : on abandonne le retour.
                    if (!IsReturning)
                        return;
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            transform.SetLocalPositionAndRotation(homePosition, homeRotation);
            SetColliders(true);
            IsReturning = false;
        }

        private void Detach()
        {
            if (Holder == null)
                return;

            ICarryHolder previous = Holder;
            Holder = null;
            previous.OnItemRemoved(this);
        }

        private void SetColliders(bool isEnabled)
        {
            foreach (Collider itemCollider in colliders)
                itemCollider.enabled = isEnabled;
        }
    }
}
