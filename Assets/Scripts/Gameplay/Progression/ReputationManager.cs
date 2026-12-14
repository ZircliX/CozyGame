using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// Tient la progression de la partie (<see cref="ReputationProgress"/>) selon la <see cref="ReputationTable"/>.
    /// Le contenu de départ (niveau 0) est débloqué dès le premier accès, sans événement.
    /// Chaque seuil atteint débloque aussitôt son niveau (<see cref="Unlocked"/>, <see cref="LevelChanged"/>).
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
        /// <summary>Avancement vers le niveau suivant, de 0 à 1 (1 au dernier niveau).</summary>
        public float LevelProgress => Progress.LevelProgress(table != null ? table.Levels : null);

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

        /// <summary>Appelé pour chaque élément débloqué.</summary>
        public event Action<UnlockableData> Unlocked;

        /// <summary>Appelé avec le nouveau niveau quand un seuil est franchi.</summary>
        public event Action<int> LevelChanged;

        private void Awake() => EnsureInitialized();

        public bool IsUnlocked(UnlockableData item) => Progress.IsUnlocked(item);

        /// <summary>
        /// Utilisable en jeu : débloqué lui-même, ou fourni par un élément débloqué (ingrédient d'une recette débloquée).
        /// Les bouteilles, poudres, œufs... ne sont pas dans la table : ils apparaissent avec leur première recette.
        /// </summary>
        public bool IsAvailable(UnlockableData item)
        {
            if (item == null)
                return false;
            if (IsUnlocked(item))
                return true;

            foreach (UnlockableData unlocked in Progress.Unlocked)
            {
                if (unlocked != null && unlocked.Provides(item))
                    return true;
            }

            return false;
        }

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

        /// <summary>
        /// Ajoute le score d'une boisson (négatif si ratée) et débloque aussitôt les niveaux atteints.
        /// La réputation ne descend pas sous 0, et un déblocage n'est jamais perdu.
        /// </summary>
        public void AddReputation(int amount)
        {
            int before = Progress.Reputation;
            progress.AddReputation(amount);
            if (progress.Reputation == before)
                return;

            // Déblocages d'abord : la barre lue dans ReputationChanged est déjà celle du nouveau niveau.
            ApplyLevelUps();
            ReputationChanged?.Invoke(progress.Reputation);
        }

        /// <summary>Débloque les niveaux atteints. Renvoie les nouveaux éléments.</summary>
        public IReadOnlyList<UnlockableData> ApplyLevelUps()
        {
            int levelBefore = Progress.Level;
            List<UnlockableData> newlyUnlocked = progress.ApplyLevelUps(table != null ? table.Levels : null);
            foreach (UnlockableData item in newlyUnlocked)
                Unlocked?.Invoke(item);

            if (progress.Level != levelBefore)
                LevelChanged?.Invoke(progress.Level);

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
