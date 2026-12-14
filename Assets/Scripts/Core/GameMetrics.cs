using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Paramètres globaux du jeu, lus en direct par les composants : modifier l'asset en Play Mode prend effet aussitôt.
    /// Les réglages propres à un objet restent sur ses données (durée de chauffe dans <c>MachineData</c>,
    /// paliers de réputation dans <c>ReputationTable</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "GameMetrics", menuName = "CozyGame/GameMetrics", order = 1)]
    public class GameMetrics : ScriptableObject
    {
        public static GameMetrics Global => GameController.GameMetrics;

        [field: Header("Scenes")]
        [field: SerializeField] public string MenuScene { get; private set; }
        [field: SerializeField] public string GameScene { get; private set; }

        [field: Header("Journée")]
        [field: Tooltip("Durée réelle d'une journée, de l'ouverture à minuit, en secondes.")]
        [field: SerializeField, Min(1f)] public float DayDuration { get; private set; } = 300f;

        [field: Tooltip("Heure affichée à l'ouverture du stand.")]
        [field: SerializeField, Range(0f, 24f)] public float StartHour { get; private set; } = 18f;

        [field: Tooltip("Heure de fermeture : plus aucun client n'arrive ensuite.")]
        [field: SerializeField, Range(0f, 24f)] public float EndHour { get; private set; } = 24f;

        [field: Tooltip("Pause entre le dernier client servi et la fermeture du stand (récap), en secondes.")]
        [field: SerializeField, Min(0f)] public float CloseDelayAfterLastCustomer { get; private set; } = 1f;

        [field: Tooltip("Le jour qui sert de tutoriel (une seule commande scriptée, réputation bloquée).")]
        [field: SerializeField, Min(1)] public int TutorialDay { get; private set; } = 1;

        [field: Header("Clients")]
        [field: Tooltip("Délai avant le premier client après l'ouverture, en secondes.")]
        [field: SerializeField, Min(0f)] public float FirstCustomerDelay { get; private set; } = 1f;

        [field: Tooltip("Délai entre une commande terminée et l'apparition du client suivant, en secondes.")]
        [field: SerializeField, Min(0f)] public float DelayBetweenCustomers { get; private set; } = 0.5f;

        [field: Tooltip("Vitesse de marche des clients, en m/s.")]
        [field: SerializeField, Min(0.1f)] public float CustomerMoveSpeed { get; private set; } = 3.5f;

        [field: Tooltip("Probabilité qu'un client commande 2 boissons au lieu d'une.")]
        [field: SerializeField, Range(0f, 1f)] public float TwoDrinksChance { get; private set; } = 0.3f;

        [field: Tooltip("Nombre minimum de toppings par boisson commandée (limité aux toppings débloqués).")]
        [field: SerializeField, Min(0)] public int MinToppingsPerDrink { get; private set; }

        [field: Tooltip("Nombre maximum de toppings par boisson commandée (limité aux toppings débloqués).")]
        [field: SerializeField, Min(0)] public int MaxToppingsPerDrink { get; private set; } = 2;

        [field: Header("Joueur")]
        [field: Tooltip("Vitesse de déplacement du joueur, en m/s.")]
        [field: SerializeField, Min(0f)] public float PlayerMoveSpeed { get; private set; } = 2.5f;

        [field: Tooltip("Distance maximale d'interaction, en mètres.")]
        [field: SerializeField, Min(0f)] public float InteractionRange { get; private set; } = 2.5f;

        [field: Tooltip("Durée du maintien du clic droit pour lâcher l'objet tenu ou faire une action longue, en secondes.")]
        [field: SerializeField, Min(0f)] public float HoldDuration { get; private set; } = 0.8f;

        [field: Tooltip("Sensibilité de la souris, en degrés par pixel.")]
        [field: SerializeField, Min(0f)] public float MouseSensitivity { get; private set; } = 0.05f;

        [field: Tooltip("Sensibilité de la manette, en degrés par seconde.")]
        [field: SerializeField, Min(0f)] public float GamepadSensitivity { get; private set; } = 180f;

        [field: Tooltip("Inverse l'axe vertical de la caméra.")]
        [field: SerializeField] public bool InvertY { get; private set; }

        [field: Header("Tasse")]
        [field: Tooltip("Nombre maximum d'ingrédients (base + ajouts) dans une tasse.")]
        [field: SerializeField, Min(1)] public int CupMaxIngredients { get; private set; } = 4;

        [field: Tooltip("Nombre maximum de toppings sur une tasse.")]
        [field: SerializeField, Min(0)] public int CupMaxToppings { get; private set; } = 3;

        [field: Header("Debug")]
        [field: Tooltip("Raccourcis clavier de debug (F1 pour la liste), dans l'éditeur et les development builds.")]
        [field: SerializeField] public bool DebugShortcuts { get; private set; } = true;

        private void OnValidate()
        {
            EndHour = Mathf.Max(EndHour, StartHour);
            MaxToppingsPerDrink = Mathf.Max(MaxToppingsPerDrink, MinToppingsPerDrink);
        }
    }
}
