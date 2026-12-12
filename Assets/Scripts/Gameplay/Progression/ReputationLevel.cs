using System;
using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>Un niveau de la <see cref="ReputationTable"/> : son seuil et ce qu'il débloque.</summary>
    [Serializable]
    public class ReputationLevel
    {
        [field: Tooltip("Réputation totale à atteindre pour ce niveau.")]
        [field: SerializeField, Min(0)] public int RequiredReputation { get; private set; }

        [field: Tooltip("Toppings, recettes et machines débloqués en atteignant ce niveau.")]
        [field: SerializeField] public UnlockableData[] Unlocks { get; private set; } = Array.Empty<UnlockableData>();

        public ReputationLevel() { }

        public ReputationLevel(int requiredReputation, params UnlockableData[] unlocks)
        {
            RequiredReputation = requiredReputation;
            Unlocks = unlocks ?? Array.Empty<UnlockableData>();
        }
    }
}
