using UnityEngine;

namespace CozyGame.Gameplay.Progression
{
    /// <summary>
    /// Donnée que la réputation peut débloquer : topping, recette ou machine.
    /// Les déblocages et leur ordre sont définis dans une <see cref="ReputationTable"/>.
    /// </summary>
    public abstract class UnlockableData : ScriptableObject
    {
        /// <summary>Nom affiché (récap, UI). Repli sur le nom de l'asset s'il n'est pas renseigné.</summary>
        public abstract string DisplayName { get; }

        protected string NameOrAssetName(string displayName) => string.IsNullOrEmpty(displayName) ? name : displayName;
    }
}
