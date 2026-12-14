using System.Collections.Generic;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Rendering;
using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Entoure d'un contour l'objet que vise le joueur, quand il peut interagir avec (comme le prompt sous le viseur).
    /// Rien n'est entouré quand le joueur est figé par un overlay. Le contour est dessiné par <see cref="InteractionOutlineFeature"/>.
    /// </summary>
    public class InteractionHighlight : MonoBehaviour
    {
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [Tooltip("Vide : celui du joueur.")]
        [SerializeField] private PlayerControlLock controlLock;

        private readonly List<Renderer> renderers = new();

        /// <summary>L'objet entouré, null si aucun.</summary>
        public GameObject Target { get; private set; }

        private void Start()
        {
            player = HudLocator.Resolve(player);
            if (controlLock == null && player != null)
                controlLock = player.GetComponent<PlayerControlLock>();
        }

        private void OnDisable()
        {
            Target = null;
            OutlineTargets.Clear();
        }

        private void LateUpdate()
        {
            bool playing = player != null && player.isActiveAndEnabled && (controlLock == null || !controlLock.IsLocked);
            Target = playing && player.TryGetTarget(out IInteractable target) && target is Component component ? component.gameObject : null;

            if (Target == null)
            {
                OutlineTargets.Clear();
                return;
            }

            // Relu à chaque frame : le contenu change (toppings déposés dans la tasse visée).
            Target.GetComponentsInChildren(renderers);
            OutlineTargets.Set(renderers);
        }
    }
}
