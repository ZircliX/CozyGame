using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// État runtime de la progression : points de réputation, niveau atteint et éléments débloqués.
    /// Classe simple, sérialisable pour une future sauvegarde. Un déblocage n'est jamais perdu,
    /// même si la réputation redescend.
    /// </summary>
    [Serializable]
    public class ReputationProgress
    {
        [SerializeField, Min(0)] private int reputation;

        [Tooltip("Plus haut niveau atteint ; -1 tant que le contenu de départ n'a pas été appliqué.")]
        [SerializeField] private int level = -1;

        [SerializeField] private List<UnlockableData> unlocked = new();

        public int Reputation => reputation;
        public int Level => level;
        public IReadOnlyList<UnlockableData> Unlocked => unlocked;

        public bool IsUnlocked(UnlockableData item) => item != null && unlocked.Contains(item);

        /// <summary>Ajoute (ou retire, si négatif) des points. La réputation ne descend pas sous 0.</summary>
        public void AddReputation(int amount) => reputation = Mathf.Max(0, reputation + amount);

        /// <summary>
        /// Applique, dans l'ordre, chaque niveau suivant dont le seuil est atteint.
        /// Renvoie les éléments nouvellement débloqués, dans l'ordre de la table et sans doublon.
        /// </summary>
        public List<UnlockableData> ApplyLevelUps(IReadOnlyList<ReputationLevel> levels)
        {
            var newlyUnlocked = new List<UnlockableData>();
            if (levels == null)
                return newlyUnlocked;

            while (level + 1 < levels.Count && levels[level + 1] != null && reputation >= levels[level + 1].RequiredReputation)
            {
                level++;
                foreach (UnlockableData item in levels[level].Unlocks ?? Array.Empty<UnlockableData>())
                {
                    if (item == null || unlocked.Contains(item))
                        continue;

                    unlocked.Add(item);
                    newlyUnlocked.Add(item);
                }
            }

            return newlyUnlocked;
        }

        /// <summary>
        /// Avancement de 0 à 1 entre le seuil du niveau atteint et celui du suivant (barre de réputation).
        /// 1 au dernier niveau.
        /// </summary>
        public float LevelProgress(IReadOnlyList<ReputationLevel> levels)
        {
            if (levels == null || level + 1 >= levels.Count || levels[level + 1] == null)
                return 1f;

            int from = level >= 0 && levels[level] != null ? levels[level].RequiredReputation : 0;
            int to = levels[level + 1].RequiredReputation;
            return to > from ? Mathf.Clamp01((float)(reputation - from) / (to - from)) : 1f;
        }
    }
}
