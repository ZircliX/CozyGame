using UnityEngine;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Le HUD est une prefab : il ne peut pas référencer les objets de la scène. Chaque vue garde un champ
    /// optionnel (renseigné à la main au besoin) et retrouve sinon l'objet du jeu par son type.
    /// </summary>
    public static class HudLocator
    {
        /// <summary>Renvoie <paramref name="assigned"/> s'il est renseigné, sinon le premier objet actif de ce type.</summary>
        public static T Resolve<T>(T assigned) where T : Object =>
            assigned != null ? assigned : Object.FindAnyObjectByType<T>();

        /// <summary>Active ou cache un objet d'UI sans erreur s'il manque.</summary>
        public static void SetVisible(GameObject target, bool visible)
        {
            if (target != null && target.activeSelf != visible)
                target.SetActive(visible);
        }

        /// <summary>Comme <see cref="SetVisible"/>, et indique si l'état a changé.</summary>
        public static bool SetVisibleChanged(GameObject target, bool visible)
        {
            if (target == null || target.activeSelf == visible)
                return false;

            target.SetActive(visible);
            return true;
        }

        /// <summary>Affiche la coche ou la croix d'un item de commande (objets « Result_Right » / « Result_Wrong », où qu'ils soient dans l'item).</summary>
        public static void SetResult(Transform item, bool? right)
        {
            if (item == null)
                return;

            Transform rightMark = FindDeep(item, "Result_Right");
            Transform wrongMark = FindDeep(item, "Result_Wrong");
            if (rightMark != null)
                rightMark.gameObject.SetActive(right == true);
            if (wrongMark != null)
                wrongMark.gameObject.SetActive(right == false);
        }

        /// <summary>Le premier descendant (actif ou non) qui porte ce nom.</summary>
        public static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child != root && child.name == name)
                    return child;
            }

            return null;
        }
    }
}
