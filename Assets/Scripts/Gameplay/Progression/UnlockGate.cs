using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// Cache ce GameObject tant que l'élément associé (topping, machine, ingrédient...) n'est pas disponible
    /// (<see cref="ReputationManager.IsAvailable"/> : un ingrédient l'est dès qu'une recette qui l'utilise est débloquée),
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
            gameObject.SetActive(reputation.IsAvailable(unlock));
        }

        private void OnDestroy()
        {
            if (reputation != null)
                reputation.Unlocked -= OnUnlocked;
        }

        private void OnUnlocked(UnlockableData item)
        {
            if (item != null && (item == unlock || item.Provides(unlock)))
                gameObject.SetActive(true);
        }
    }
}
