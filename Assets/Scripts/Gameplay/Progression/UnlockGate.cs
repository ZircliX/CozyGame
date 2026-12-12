using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// Cache ce GameObject tant que l'élément associé (topping, machine...) n'est pas débloqué par la réputation,
    /// et le fait apparaître au déblocage. Sans élément ou sans <see cref="ReputationManager"/>, l'objet reste visible.
    /// </summary>
    public class UnlockGate : MonoBehaviour
    {
        [Tooltip("Ce qui doit être débloqué pour que cet objet apparaisse.")]
        [SerializeField] private UnlockableData unlock;

        [Tooltip("Vide : le premier ReputationManager de la scène.")]
        [SerializeField] private ReputationManager reputation;

        public UnlockableData Unlock => unlock;

        // Awake et OnDestroy (et non OnEnable/OnDisable) : l'abonnement doit survivre quand l'objet se cache lui-même.
        private void Awake()
        {
            if (reputation == null)
                reputation = FindAnyObjectByType<ReputationManager>();

            if (unlock == null || reputation == null)
                return;

            reputation.Unlocked += OnUnlocked;
            gameObject.SetActive(reputation.IsUnlocked(unlock));
        }

        private void OnDestroy()
        {
            if (reputation != null)
                reputation.Unlocked -= OnUnlocked;
        }

        private void OnUnlocked(UnlockableData item)
        {
            if (item == unlock)
                gameObject.SetActive(true);
        }
    }
}
