using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Affiche le contenu d'un <see cref="Container"/> : la boisson et les toppings déposés.
    /// Séparé du Container pour que celui-ci reste de la pure donnée.
    /// </summary>
    [RequireComponent(typeof(Container))]
    public class ContainerVisual : MonoBehaviour
    {
        [Tooltip("Objet affiché quand le récipient contient une boisson (ex : le liquide dans la tasse).")]
        [SerializeField] private GameObject liquid;
        [Tooltip("Emplacements des toppings, utilisés dans l'ordre (on reboucle s'il y a plus de toppings que de points).")]
        [SerializeField] private Transform[] toppingPoints;

        private readonly List<GameObject> toppingVisuals = new();
        private Container container;

        private void Awake()
        {
            container = GetComponent<Container>();
        }

        private void OnEnable()
        {
            container.ContentChanged += Refresh;
            Refresh(container);
        }

        private void OnDisable()
        {
            container.ContentChanged -= Refresh;
        }

        private void Refresh(Container _)
        {
            if (liquid != null)
                liquid.SetActive(container.Ingredients.Count > 0);

            foreach (GameObject visual in toppingVisuals)
                Destroy(visual);
            toppingVisuals.Clear();

            if (toppingPoints == null || toppingPoints.Length == 0)
                return;

            for (int i = 0; i < container.Toppings.Count; i++)
            {
                GameObject prefab = container.Toppings[i].Visual;
                if (prefab == null)
                    continue;

                GameObject visual = Instantiate(prefab, toppingPoints[i % toppingPoints.Length]);

                // Sinon le rayon du joueur toucherait les toppings de la tasse qu'il tient.
                foreach (Collider visualCollider in visual.GetComponentsInChildren<Collider>())
                    visualCollider.enabled = false;

                toppingVisuals.Add(visual);
            }
        }
    }
}
