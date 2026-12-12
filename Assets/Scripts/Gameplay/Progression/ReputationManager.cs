using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// Tient la progression de la partie (<see cref="ReputationProgress"/>) selon la <see cref="ReputationTable"/>.
    /// Le contenu de départ (niveau 0) est débloqué dès le premier accès, sans événement.
    /// Les points s'ajoutent tout de suite ; les niveaux suivants ne sont appliqués que par <see cref="ApplyLevelUps"/>
    /// (en fin de journée), pour que rien n'apparaisse en plein service.
    /// </summary>
    public class ReputationManager : MonoBehaviour
    {
        [SerializeField] private ReputationTable table;

        [Tooltip("État runtime, rempli en jeu : à lire pour le debug.")]
        [SerializeField] private ReputationProgress progress = new();

        private bool initialized;

        public ReputationTable Table => table;
        public int Reputation => Progress.Reputation;
        public int Level => Progress.Level;

        public ReputationProgress Progress
        {
            get
            {
                EnsureInitialized();
                return progress;
            }
        }

        /// <summary>Appelé avec la nouvelle réputation totale.</summary>
        public event Action<int> ReputationChanged;

        /// <summary>Appelé pour chaque élément débloqué par <see cref="ApplyLevelUps"/>.</summary>
        public event Action<UnlockableData> Unlocked;

        private void Awake() => EnsureInitialized();

        public bool IsUnlocked(UnlockableData item) => Progress.IsUnlocked(item);

        /// <summary>Les éléments débloqués d'un type donné (recettes, toppings, machines), dans l'ordre de déblocage.</summary>
        public List<T> GetUnlocked<T>() where T : UnlockableData
        {
            var result = new List<T>();
            foreach (UnlockableData item in Progress.Unlocked)
            {
                if (item is T typed)
                    result.Add(typed);
            }

            return result;
        }

        /// <summary>Ajoute le score d'une boisson (négatif si ratée). La réputation ne descend pas sous 0.</summary>
        public void AddReputation(int amount)
        {
            int before = Progress.Reputation;
            progress.AddReputation(amount);
            if (progress.Reputation != before)
                ReputationChanged?.Invoke(progress.Reputation);
        }

        /// <summary>Débloque les niveaux atteints. Renvoie les nouveaux éléments (pour le récap).</summary>
        public IReadOnlyList<UnlockableData> ApplyLevelUps()
        {
            List<UnlockableData> newlyUnlocked = Progress.ApplyLevelUps(table != null ? table.Levels : null);
            foreach (UnlockableData item in newlyUnlocked)
                Unlocked?.Invoke(item);

            return newlyUnlocked;
        }

        private void EnsureInitialized()
        {
            if (initialized)
                return;

            initialized = true;
            progress ??= new ReputationProgress();
            if (table == null)
            {
                Debug.LogWarning($"{name} : aucune table de réputation, rien n'est débloqué.", this);
                return;
            }

            progress.ApplyLevelUps(table.Levels);
        }
    }
}
