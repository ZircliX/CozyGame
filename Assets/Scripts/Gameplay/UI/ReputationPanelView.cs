using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Progression;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Réputation du stand (en haut à droite) : le niveau, compté à partir de 1, et la barre d'avancement
    /// vers le niveau suivant (pleine au dernier niveau). La barre se remplit en douceur ; à un passage de niveau,
    /// elle va jusqu'au bout, le niveau change, puis elle repart de zéro.
    /// </summary>
    public class ReputationPanelView : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private TMP_Text levelText;
        [Tooltip("Image en mode Filled : fillAmount = avancement dans le niveau.")]
        [SerializeField] private Image progressFill;
        [Tooltip("Durée du remplissage de la barre, en secondes.")]
        [SerializeField, Min(0f)] private float fillDuration = 0.6f;

        private int shownLevel;
        private int shownReputation;

        private void Start()
        {
            reputation = HudLocator.Resolve(reputation);
            if (reputation != null)
                reputation.ReputationChanged += OnReputationChanged;

            if (reputation != null)
            {
                Show(reputation, levelText, progressFill);
                shownLevel = reputation.Level;
                shownReputation = reputation.Reputation;
            }
        }

        private void OnDestroy()
        {
            if (reputation != null)
                reputation.ReputationChanged -= OnReputationChanged;
        }

        private void OnReputationChanged(int value)
        {
            // Juste après le jingle du résultat de la commande.
            GameSounds sounds = GameAudio.Sounds;
            GameAudio.Play(value >= shownReputation ? sounds.ReputationGain : sounds.ReputationLoss, sounds.ReputationDelay);
            shownReputation = value;

            Animate(progressFill, levelText, shownLevel, reputation.Level, reputation.LevelProgress, fillDuration);
            shownLevel = reputation.Level;
        }

        /// <summary>Écrit le niveau (à partir de 1) et l'avancement ; partagé avec le récap de fin de journée.</summary>
        public static void Show(ReputationManager reputation, TMP_Text level, Image fill)
        {
            if (level != null)
                level.text = (reputation.Level + 1).ToString();
            if (fill != null)
                fill.fillAmount = reputation.LevelProgress;
        }

        /// <summary>
        /// Remplit la barre depuis son état actuel jusqu'à <paramref name="toProgress"/> du niveau <paramref name="toLevel"/>
        /// (comptés à partir de 0). Chaque niveau franchi remplit la barre jusqu'au bout avant de repartir de zéro.
        /// </summary>
        public static Sequence Animate(Image fill, TMP_Text level, int fromLevel, int toLevel, float toProgress, float duration, float delay = 0f)
        {
            if (fill == null)
            {
                if (level != null)
                    level.text = (toLevel + 1).ToString();
                return null;
            }

            fill.DOKill();
            Sequence sequence = DOTween.Sequence().SetTarget(fill).SetLink(fill.gameObject).SetDelay(delay);
            if (toLevel < fromLevel && level != null)
                level.text = (toLevel + 1).ToString();

            for (int reached = fromLevel + 1; reached <= toLevel; reached++)
            {
                int shown = reached + 1;
                sequence.Append(fill.DOFillAmount(1f, duration * 0.6f).SetEase(Ease.InOutSine));
                sequence.AppendCallback(() =>
                {
                    fill.fillAmount = 0f;
                    if (level == null)
                        return;

                    level.text = shown.ToString();
                    UiAnimations.Punch(level.transform, 0.35f, 0.4f);
                });
            }

            sequence.Append(fill.DOFillAmount(Mathf.Clamp01(toProgress), duration).SetEase(Ease.OutCubic));
            return sequence;
        }
    }
}
