using System;
using CozyGame.Gameplay.Audio;
using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>Ce que tient un personnage, un objet à la fois.</summary>
    public class Hands : MonoBehaviour, ICarryHolder
    {
        [Tooltip("Point devant la caméra où l'objet porté est accroché. À placer hors de la capsule du CharacterController.")]
        [SerializeField] private Transform holdPoint;

        [Tooltip("Tourne l'objet porté vers l'œil (le parent du point de prise) : le point étant décalé sur le côté, " +
                 "un objet aligné sur la caméra serait vu de biais.")]
        [SerializeField] private bool faceViewer = true;

        [Tooltip("Balancement de l'objet tenu quand la caméra tourne ou que le joueur marche.")]
        [SerializeField] private HandSway sway = new();

        public Carryable Held { get; private set; }
        public bool IsHolding => Held != null;

        /// <summary>Appelé avec le nouvel objet porté, ou null quand les mains se vident.</summary>
        public event Action<Carryable> HeldChanged;

        /// <summary>Récupère un composant de l'objet porté, ex : <c>TryGetHeld(out Container cup)</c>.</summary>
        public bool TryGetHeld<T>(out T component) where T : Component
        {
            if (Held != null)
                return Held.TryGetComponent(out component);

            component = null;
            return false;
        }

        private void Awake()
        {
            if (holdPoint != null)
                sway.Begin(holdPoint);
        }

        private void LateUpdate()
        {
            if (holdPoint != null)
                sway.Apply(holdPoint, Time.deltaTime);
        }

        public bool PickUp(Carryable item)
        {
            if (IsHolding || item == null || item.IsHeld)
                return false;

            item.AttachTo(this, holdPoint, collidersEnabled: false, item.HeldPosition, ViewerFacing() * item.HeldRotation);
            SetHeld(item);
            GameAudio.Play(GameAudio.Sounds.PickupSound(item));
            return true;
        }

        public bool PlaceIn(ItemSlot slot) => slot != null && PlaceIn(slot, slot.transform.position);

        /// <summary>Pose l'objet tenu sur le point libre du slot le plus proche de <paramref name="near"/>.</summary>
        public bool PlaceIn(ItemSlot slot, Vector3 near)
        {
            Carryable item = Held;
            if (item == null || slot == null || !slot.TryPlace(item, near))
                return false;

            GameAudio.Play(GameAudio.Sounds.PlaceSound(item), item.transform);
            return true;
        }

        /// <summary>
        /// Lâche l'objet tenu : il retourne à sa place, ou disparaît s'il vient d'une source. Une tasse est alors lancée
        /// dans la direction du regard (<see cref="Throwable"/>), et son son joue quand elle se brise.
        /// </summary>
        public void Release()
        {
            if (!IsHolding)
                return;

            if (Held.DisappearsOnRelease && holdPoint != null && Held.TryGetComponent(out Throwable throwable))
            {
                // L'œil est le parent du point de prise.
                throwable.Throw(holdPoint.parent != null ? holdPoint.parent : holdPoint, transform);
                return;
            }

            // Avant de lâcher : une tasse lâchée est vidée.
            GameAudio.Play(GameAudio.Sounds.ReleaseSound(Held));
            Held.Release();
        }

        /// <summary>Rotation (autour de la verticale seulement) qui oriente l'avant de l'objet vers l'œil.</summary>
        private Quaternion ViewerFacing()
        {
            if (!faceViewer)
                return Quaternion.identity;

            // Position de repos : le balancement ne change pas l'orientation de l'objet pris.
            Vector3 offset = sway.RestPosition;
            return Quaternion.Euler(0f, Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, 0f);
        }

        void ICarryHolder.OnItemRemoved(Carryable item)
        {
            if (ReferenceEquals(item, Held))
                SetHeld(null);
        }

        private void SetHeld(Carryable item)
        {
            Held = item;
            HeldChanged?.Invoke(item);
        }
    }
}
