using CozyGame.Gameplay.Days;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>Panneau de l'heure (en haut à droite) : l'horloge de la journée, de 18:00 à 00:00.</summary>
    public class TimePanelView : MonoBehaviour
    {
        [Tooltip("Vide : celle de la scène.")]
        [SerializeField] private DayCycle day;
        [SerializeField] private TMP_Text timeText;

        private void Start() => day = HudLocator.Resolve(day);

        private void Update()
        {
            if (day == null || timeText == null)
                return;

            string clock = day.Clock;
            if (timeText.text != clock)
                timeText.text = clock;
        }
    }
}
