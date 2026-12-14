using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>Fait « pop » ce panneau à chaque fois qu'il apparaît (bulle de dialogue, panneau de la tasse...).</summary>
    public class UiPopIn : MonoBehaviour
    {
        [Tooltip("Durée de l'apparition, en secondes.")]
        [SerializeField, Min(0f)] private float duration = 0.2f;

        private void OnEnable() => UiAnimations.PopIn(transform, duration);
    }
}
