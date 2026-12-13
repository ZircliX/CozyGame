using CozyGame.Gameplay.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Réputation du stand (en haut à droite) : le niveau, compté à partir de 1, et la barre d'avancement
    /// vers le niveau suivant (pleine au dernier niveau).
    /// </summary>
    public class ReputationPanelView : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private TMP_Text levelText;
        [Tooltip("Image en mode Filled : fillAmount = avancement dans le niveau.")]
        [SerializeField] private Image progressFill;

        private void Start()
        {
            reputation = HudLocator.Resolve(reputation);
            if (reputation != null)
                reputation.ReputationChanged += OnReputationChanged;

            Refresh();
        }

        private void OnDestroy()
        {
            if (reputation != null)
                reputation.ReputationChanged -= OnReputationChanged;
        }

        private void OnReputationChanged(int _) => Refresh();

        private void Refresh()
        {
            if (reputation == null)
                return;

            Show(reputation, levelText, progressFill);
        }

        /// <summary>Écrit le niveau (à partir de 1) et l'avancement ; partagé avec le récap de fin de journée.</summary>
        public static void Show(ReputationManager reputation, TMP_Text level, Image fill)
        {
            if (level != null)
                level.text = (reputation.Level + 1).ToString();
            if (fill != null)
                fill.fillAmount = reputation.LevelProgress;
        }
    }
}
