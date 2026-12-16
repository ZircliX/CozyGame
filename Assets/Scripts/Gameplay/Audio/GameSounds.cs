using System;
using Ami.BroAudio;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Audio
{
    /// <summary>
    /// Les sons du jeu (entités BroAudio des librairies de Assets/Project/Audio), rangés par usage.
    /// Un seul asset, Resources/GameSounds.asset, lu par <see cref="GameAudio.Sounds"/>.
    /// Les sons de chauffe des machines sont dans leur <see cref="MachineData"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "GameSounds", menuName = "CozyGame/Game Sounds")]
    public class GameSounds : ScriptableObject
    {
        /// <summary>Son de dépôt propre à un topping (ex : la bombe de chantilly).</summary>
        [Serializable]
        public struct ToppingSound
        {
            public ToppingData Topping;
            public SoundID Sound;
        }

        [Header("Musiques")]
        [field: Tooltip("Musique du menu, en boucle.")]
        [field: SerializeField] public SoundID MenuMusic { get; private set; }
        [field: Tooltip("Musique de la partie, en boucle dans toutes les scènes autres que le menu.")]
        [field: SerializeField] public SoundID GameplayMusic { get; private set; }
        [field: Tooltip("Fondu enchaîné entre les deux musiques, en secondes.")]
        [field: SerializeField, Min(0f)] public float MusicCrossfade { get; private set; } = 1.5f;
        [field: Tooltip("Volume de la musique pendant un jingle (résultat de commande, déblocage), 1 = normal.")]
        [field: SerializeField, Range(0f, 1f)] public float DuckedMusicVolume { get; private set; } = 0.4f;

        [Header("UI")]
        [field: Tooltip("Clic sur un bouton de l'UI en jeu.")]
        [field: SerializeField] public SoundID ButtonClick { get; private set; }
        [field: SerializeField] public SoundID DialogueOpen { get; private set; }
        [field: SerializeField] public SoundID DialogueClose { get; private set; }
        [field: Tooltip("La commande du client apparaît sur le HUD.")]
        [field: SerializeField] public SoundID OrderDisplay { get; private set; }
        [field: Tooltip("Décalage après l'ouverture de la bulle, pour ne pas jouer tous les sons ensemble, en secondes.")]
        [field: SerializeField, Min(0f)] public float OrderDisplayDelay { get; private set; } = 0.35f;
        [field: Tooltip("Jingle d'une boisson réussie (score > 0).")]
        [field: SerializeField] public SoundID OrderResultGood { get; private set; }
        [field: Tooltip("Jingle d'une boisson ratée (score ≤ 0).")]
        [field: SerializeField] public SoundID OrderResultBad { get; private set; }
        [field: SerializeField] public SoundID ReputationGain { get; private set; }
        [field: SerializeField] public SoundID ReputationLoss { get; private set; }
        [field: Tooltip("Décalage du son de réputation, pour qu'il suive le jingle du résultat, en secondes.")]
        [field: SerializeField, Min(0f)] public float ReputationDelay { get; private set; } = 0.5f;
        [field: Tooltip("Annonce d'une nouvelle recette.")]
        [field: SerializeField] public SoundID RecipePopup { get; private set; }
        [field: Tooltip("Annonce de tout autre déblocage (topping...).")]
        [field: SerializeField] public SoundID Unlock { get; private set; }
        [field: SerializeField] public SoundID NotebookOpen { get; private set; }
        [field: SerializeField] public SoundID NotebookClose { get; private set; }

        [Header("Stand")]
        [field: Tooltip("La pancarte se retourne côté « ouvert » (début de journée). Pas de son dédié pour l'instant : le clic de bouton.")]
        [field: SerializeField] public SoundID SignFlip { get; private set; }

        [Header("Clients")]
        [field: Tooltip("Un pas du bonhomme, joué en boucle tant qu'il marche.")]
        [field: SerializeField] public SoundID SnowmanStep { get; private set; }
        [field: Tooltip("Temps entre deux pas, en secondes.")]
        [field: SerializeField, Min(0.05f)] public float SnowmanStepInterval { get; private set; } = 0.4f;
        [field: Tooltip("Le bonhomme parle (on prend sa commande).")]
        [field: SerializeField] public SoundID SnowmanTalk { get; private set; }
        [field: SerializeField] public SoundID SnowmanHappy { get; private set; }
        [field: SerializeField] public SoundID SnowmanUnhappy { get; private set; }

        [Header("Objets")]
        [field: SerializeField] public SoundID BottlePickup { get; private set; }
        [field: Tooltip("Bouteille versée dans une machine.")]
        [field: SerializeField] public SoundID BottlePour { get; private set; }
        [field: Tooltip("Bouteille lâchée, qui retourne à sa place.")]
        [field: SerializeField] public SoundID BottleReturn { get; private set; }
        [field: SerializeField] public SoundID CupPickup { get; private set; }
        [field: Tooltip("Tasse remplie à une machine.")]
        [field: SerializeField] public SoundID CupFill { get; private set; }
        [field: Tooltip("Tasse posée sur un emplacement.")]
        [field: SerializeField] public SoundID CupPlace { get; private set; }
        [field: Tooltip("Topping ou ajout (poudre, sucre, œuf, épices) pris en main.")]
        [field: SerializeField] public SoundID ToppingPickup { get; private set; }
        [field: Tooltip("Topping ou ajout déposé dans la tasse, sauf ceux de la liste ci-dessous.")]
        [field: SerializeField] public SoundID ToppingAdd { get; private set; }
        [field: Tooltip("Sons de dépôt propres à certains toppings.")]
        [field: SerializeField] public ToppingSound[] ToppingAddOverrides { get; private set; } = Array.Empty<ToppingSound>();
        [field: Tooltip("Tasse jetée qui se brise, vide ou pleine (ou boisson vidée d'une tasse qui retourne à sa place).")]
        [field: SerializeField] public SoundID DrinkDiscard { get; private set; }

        /// <summary>Le son de prise d'un objet : tasse, topping ou ajout, ou bouteille. Invalide pour le reste.</summary>
        public SoundID PickupSound(Carryable item)
        {
            if (item == null)
                return SoundID.Invalid;
            if (item.TryGetComponent(out Container _))
                return CupPickup;
            if (item.TryGetComponent(out Ingredient ingredient) && ingredient.Data != null)
                return ingredient.Data is ToppingData or CupAdditionData ? ToppingPickup : BottlePickup;

            return SoundID.Invalid;
        }

        /// <summary>Le son d'un objet lâché par le joueur : boisson jetée, ou bouteille qui retourne à sa place. Invalide pour le reste.</summary>
        public SoundID ReleaseSound(Carryable item)
        {
            if (item == null)
                return SoundID.Invalid;
            if (item.TryGetComponent(out Container cup))
                return cup.IsEmpty ? SoundID.Invalid : DrinkDiscard;
            if (item.TryGetComponent(out Ingredient ingredient) && ingredient.Data != null && ingredient.Data is not (ToppingData or CupAdditionData))
                return BottleReturn;

            return SoundID.Invalid;
        }

        /// <summary>Le son d'un objet lancé qui se brise : la tasse, vide ou pleine. Invalide pour le reste.</summary>
        public SoundID BreakSound(Carryable item) =>
            item != null && item.TryGetComponent(out Container _) ? DrinkDiscard : SoundID.Invalid;

        /// <summary>Le son d'un objet posé sur un emplacement : la tasse. Invalide pour le reste.</summary>
        public SoundID PlaceSound(Carryable item) =>
            item != null && item.TryGetComponent(out Container _) ? CupPlace : SoundID.Invalid;

        /// <summary>Le son d'un topping ou d'un ajout déposé dans la tasse.</summary>
        public SoundID AddSound(IngredientData item)
        {
            foreach (ToppingSound entry in ToppingAddOverrides)
            {
                if (entry.Topping != null && entry.Topping == item && entry.Sound.IsValid())
                    return entry.Sound;
            }

            return ToppingAdd;
        }
    }
}
