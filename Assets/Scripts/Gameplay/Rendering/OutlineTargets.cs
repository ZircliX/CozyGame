using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Gameplay.Rendering
{
    /// <summary>
    /// Renderers à entourer d'un contour ce frame-ci (l'objet visé par le joueur). Rempli par le gameplay
    /// (<see cref="UI.InteractionHighlight"/>), lu par <see cref="InteractionOutlineFeature"/> au rendu.
    /// </summary>
    public static class OutlineTargets
    {
        private static readonly List<Renderer> Current = new();

        public static IReadOnlyList<Renderer> Renderers => Current;

        /// <summary>Remplace les renderers entourés (vide : plus de contour).</summary>
        public static void Set(IEnumerable<Renderer> renderers)
        {
            Current.Clear();
            if (renderers == null)
                return;

            foreach (Renderer renderer in renderers)
            {
                if (IsOutlinable(renderer))
                    Current.Add(renderer);
            }
        }

        public static void Clear() => Current.Clear();

        // Les particules (vapeur) et les traits n'ont pas de silhouette à entourer.
        private static bool IsOutlinable(Renderer renderer) =>
            renderer != null && renderer is MeshRenderer or SkinnedMeshRenderer;
    }
}
