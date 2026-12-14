using CozyGame.Gameplay.Character;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Cercle autour du viseur qui se remplit pendant un clic droit maintenu (lâcher l'objet tenu, vider une tasse...),
    /// d'après <see cref="PlayerInteraction.HoldProgress"/>. Caché le reste du temps.
    /// </summary>
    public class HoldRingView : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("Le cercle entier (fond + remplissage).")]
        [SerializeField] private GameObject ring;
        [Tooltip("Image en remplissage radial (Image Type = Filled, Radial 360).")]
        [SerializeField] private Image fill;

        private void Start()
        {
            player = HudLocator.Resolve(player);
            HudLocator.SetVisible(ring, false);
        }

        private void Update()
        {
            float progress = player != null && player.isActiveAndEnabled ? player.HoldProgress : 0f;
            HudLocator.SetVisible(ring, progress > 0f);
            if (progress > 0f && fill != null)
                fill.fillAmount = Mathf.Clamp01(progress);
        }
    }
}
