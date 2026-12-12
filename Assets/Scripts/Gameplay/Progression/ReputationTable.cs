using System;
using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// Table ordonnée des déblocages par la réputation. Le niveau 0 est le contenu de départ ;
    /// les suivants se débloquent dans l'ordre, en fin de journée, quand leur seuil est atteint.
    /// </summary>
    [CreateAssetMenu(fileName = "Reputation Table", menuName = "CozyGame/Reputation Table")]
    public class ReputationTable : ScriptableObject
    {
        [field: Tooltip("Niveaux dans l'ordre : le niveau 0 est le contenu de départ, les seuils doivent être croissants.")]
        [field: SerializeField] public ReputationLevel[] Levels { get; private set; } = Array.Empty<ReputationLevel>();

        private void OnValidate()
        {
            if (Levels == null)
                return;

            for (int i = 1; i < Levels.Length; i++)
            {
                if (Levels[i] != null && Levels[i - 1] != null && Levels[i].RequiredReputation < Levels[i - 1].RequiredReputation)
                    Debug.LogWarning($"{name} : le niveau {i} demande moins de réputation que le niveau {i - 1}.", this);
            }
        }
    }
}
