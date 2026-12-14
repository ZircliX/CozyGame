using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Viseur et action proposée sous le viseur (« Talk », « Take », « Pour »...) : le texte vient de l'objet visé
    /// (<see cref="IInteractionPrompt"/>), seulement s'il accepte l'interaction maintenant. Sinon, l'objet visé peut dire
    /// ce qui manque (<see cref="IInteractionHint"/>, « Bring an empty cup ») : texte seul, sans l'icône de clic.
    /// En dessous, l'action du clic droit maintenu (« Hold to throw away the cup »), quand il en a une.
    /// Tout est caché quand le joueur est figé par un overlay.
    /// </summary>
    public class InteractionPromptView : MonoBehaviour
    {
        public const string HoldPrefix = "Hold to ";

        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("Vide : celui du joueur.")]
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text promptText;
        [Tooltip("Icône de clic du panneau, cachée pour une simple indication. Vide : l'enfant « Interaction_Icon » du panneau.")]
        [SerializeField] private GameObject clickIcon;
        [Tooltip("Ligne du clic droit maintenu (icône clic droit + texte), sous celle du clic gauche.")]
        [SerializeField] private GameObject holdPanel;
        [SerializeField] private TMP_Text holdText;

        private void Start()
        {
            player = HudLocator.Resolve(player);
            if (controlLock == null && player != null)
                controlLock = player.GetComponent<PlayerControlLock>();
            if (clickIcon == null && panel != null)
                clickIcon = HudLocator.FindDeep(panel.transform, "Interaction_Icon")?.gameObject;

            HudLocator.SetVisible(panel, false);
            HudLocator.SetVisible(holdPanel, false);
        }

        private void Update()
        {
            bool playing = player != null && player.isActiveAndEnabled && (controlLock == null || !controlLock.IsLocked);
            HudLocator.SetVisible(crosshair, playing);

            string prompt = playing ? CurrentPrompt() : null;
            string hint = playing && prompt == null ? CurrentHint() : null;
            Show(prompt ?? hint, isHint: prompt == null);
            ShowHold(playing ? player.GetHoldPrompt() : null);
        }

        /// <summary>« Throw away the cup » → « Hold to throw away the cup ».</summary>
        public static string HoldLine(string action) =>
            string.IsNullOrEmpty(action) ? null : HoldPrefix + char.ToLowerInvariant(action[0]) + action[1..];

        private void ShowHold(string action)
        {
            string text = HoldLine(action);
            bool visible = text != null;
            bool changed = HudLocator.SetVisibleChanged(holdPanel, visible);
            if (!visible || holdText == null)
                return;

            if (holdText.text != text)
            {
                holdText.text = text;
                changed = true;
            }

            if (changed && holdPanel.transform is RectTransform rect)
            {
                holdText.ForceMeshUpdate();
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }

        private void Show(string text, bool isHint)
        {
            bool visible = !string.IsNullOrEmpty(text);
            bool changed = HudLocator.SetVisibleChanged(panel, visible);
            if (!visible)
                return;

            changed |= HudLocator.SetVisibleChanged(clickIcon, !isHint);
            if (promptText != null && promptText.text != text)
            {
                promptText.text = text;
                changed = true;
            }

            // Mise en page tout de suite : l'icône et le texte sont placés dès la première frame, à la bonne largeur.
            if (changed && panel != null && panel.transform is RectTransform rect)
            {
                if (promptText != null)
                    promptText.ForceMeshUpdate();
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }

        private string CurrentPrompt() =>
            player.TryGetTarget(out IInteractable target) && target is IInteractionPrompt prompt ? prompt.GetPrompt(player) : null;

        private string CurrentHint() =>
            player.TryGetAimedInterface(out IInteractionHint hint) ? hint.GetHint(player) : null;
    }
}
