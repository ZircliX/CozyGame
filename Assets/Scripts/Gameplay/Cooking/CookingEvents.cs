using System;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>Événements globaux de la cuisine, pour les statistiques (récap de fin de journée...).</summary>
    public static class CookingEvents
    {
        /// <summary>
        /// Un ingrédient a été consommé : bouteille versée dans une machine (ou lait chauffé par le chauffe-lait),
        /// ajout ou topping posé dans une tasse par le joueur. Remplir une tasse à la machine ne compte pas une seconde fois.
        /// </summary>
        public static event Action<IngredientData> IngredientUsed;

        public static void RaiseIngredientUsed(IngredientData ingredient)
        {
            if (ingredient != null)
                IngredientUsed?.Invoke(ingredient);
        }

        // Sans rechargement de domaine en entrant en Play, les abonnés d'une partie précédente resteraient.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IngredientUsed = null;
    }
}
