using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using TMPro;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Viseur et action proposée sous le viseur (« Talk », « Take », « Pour »...) : le texte vient de l'objet visé
    /// (<see cref="IInteractionPrompt"/>), seulement s'il accepte l'interaction maintenant. Tout est caché quand le
    /// joueur est figé par un overlay.
    /// </summary>
    public class InteractionPromptView : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("Vide : celui du joueur.")]
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text promptText;

        private void Start()
        {
            player = HudLocator.Resolve(player);
            if (controlLock == null && player != null)
                controlLock = player.GetComponent<PlayerControlLock>();

            HudLocator.SetVisible(panel, false);
        }

        private void Update()
        {
            bool playing = player != null && player.isActiveAndEnabled && (controlLock == null || !controlLock.IsLocked);
            HudLocator.SetVisible(crosshair, playing);

            string prompt = playing ? CurrentPrompt() : null;
            HudLocator.SetVisible(panel, !string.IsNullOrEmpty(prompt));
            if (!string.IsNullOrEmpty(prompt) && promptText != null && promptText.text != prompt)
                promptText.text = prompt;
        }

        private string CurrentPrompt() =>
            player.TryGetTarget(out IInteractable target) && target is IInteractionPrompt prompt ? prompt.GetPrompt(player) : null;
    }
}
