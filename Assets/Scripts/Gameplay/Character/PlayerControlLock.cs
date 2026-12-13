using System;
using System.Collections.Generic;
using CozyGame.Gameplay.Camera;
using UnityEngine;

namespace CozyGame.Gameplay.Character
{
    /// <summary>
    /// Fige le joueur pendant un overlay (carnet de recettes, fin de journée) : caméra, déplacement et interaction
    /// coupés, curseur libre et visible. Plusieurs overlays peuvent le demander en même temps : le joueur n'est
    /// libéré que quand le dernier a rendu la main.
    /// </summary>
    public class PlayerControlLock : MonoBehaviour
    {
        [Tooltip("Composants coupés pendant le gel. Vide : PlayerCam, PlayerMovement et PlayerInteraction de ce GameObject.")]
        [SerializeField] private Behaviour[] controls;

        private readonly HashSet<object> owners = new();
        private CursorLockMode previousLockState;
        private bool previousCursorVisible;

        public bool IsLocked => owners.Count > 0;

        /// <summary>Appelé avec true au premier gel, false à la libération.</summary>
        public event Action<bool> LockChanged;

        private void Awake()
        {
            if (controls == null || controls.Length == 0)
            {
                var found = new List<Behaviour>();
                if (TryGetComponent(out PlayerCam cam))
                    found.Add(cam);
                if (TryGetComponent(out PlayerMovement movement))
                    found.Add(movement);
                if (TryGetComponent(out PlayerInteraction interaction))
                    found.Add(interaction);
                controls = found.ToArray();
            }
        }

        public void Lock(object owner)
        {
            if (owner == null || !owners.Add(owner) || owners.Count > 1)
                return;

            previousLockState = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            SetControlsEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            LockChanged?.Invoke(true);
        }

        public void Unlock(object owner)
        {
            if (owner == null || !owners.Remove(owner) || owners.Count > 0)
                return;

            SetControlsEnabled(true);
            Cursor.lockState = previousLockState;
            Cursor.visible = previousCursorVisible;
            LockChanged?.Invoke(false);
        }

        private void SetControlsEnabled(bool value)
        {
            foreach (Behaviour control in controls)
            {
                if (control != null)
                    control.enabled = value;
            }
        }
    }
}
