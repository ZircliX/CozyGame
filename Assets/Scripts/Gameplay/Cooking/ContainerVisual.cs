using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Affiche le contenu d'un <see cref="Container"/> : la boisson, les détails des ajouts à sa surface et les toppings déposés.
    /// Séparé du Container pour que celui-ci reste de la pure donnée.
    /// </summary>
    [RequireComponent(typeof(Container))]
    public class ContainerVisual : MonoBehaviour
    {
        [Tooltip("Objet affiché quand le récipient contient une boisson (ex : le liquide dans la tasse).")]
        [SerializeField] private GameObject liquid;
        [Tooltip("Point au niveau du liquide où s'affichent les détails des ajouts (points d'épices, mousse...). Vide = pas de détails.")]
        [SerializeField] private Transform surface;
        [Tooltip("Emplacements des toppings, utilisés dans l'ordre (on reboucle s'il y a plus de toppings que de points).")]
        [SerializeField] private Transform[] toppingPoints;

        private readonly List<GameObject> spawnedVisuals = new();
        private readonly HashSet<GameObject> shownSurfaces = new();
        private Container container;
        private Renderer liquidRenderer;
        private Material defaultLiquidMaterial;

        private void Awake()
        {
            container = GetComponent<Container>();
            if (liquid != null && liquid.TryGetComponent(out liquidRenderer))
                defaultLiquidMaterial = liquidRenderer.sharedMaterial;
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

            if (liquidRenderer != null)
                liquidRenderer.sharedMaterial = GetLiquidMaterial();

            foreach (GameObject visual in spawnedVisuals)
                Destroy(visual);
            spawnedVisuals.Clear();

            ShowSurfaceDetails();
            ShowToppings();
        }

        // Un détail par ajout différent : des épices ajoutées deux fois ne s'affichent qu'une fois.
        private void ShowSurfaceDetails()
        {
            if (surface == null)
                return;

            shownSurfaces.Clear();
            foreach (IngredientData ingredient in container.Ingredients)
            {
                GameObject prefab = (ingredient as CupAdditionData)?.SurfaceVisual;
                if (prefab != null && shownSurfaces.Add(prefab))
                    Spawn(prefab, surface);
            }
        }

        private void ShowToppings()
        {
            if (toppingPoints == null || toppingPoints.Length == 0)
                return;

            for (int i = 0; i < container.Toppings.Count; i++)
            {
                GameObject prefab = container.Toppings[i].Visual;
                if (prefab != null)
                    Spawn(prefab, toppingPoints[i % toppingPoints.Length]);
            }
        }

        private void Spawn(GameObject prefab, Transform parent)
        {
            GameObject visual = Instantiate(prefab, parent);

            // Sinon le rayon du joueur toucherait les visuels de la tasse qu'il tient.
            foreach (Collider visualCollider in visual.GetComponentsInChildren<Collider>())
                visualCollider.enabled = false;

            spawnedVisuals.Add(visual);
        }

        // Le dernier ingrédient qui a une couleur l'emporte : lait blanc, puis chocolat en poudre → brun.
        private Material GetLiquidMaterial()
        {
            for (int i = container.Ingredients.Count - 1; i >= 0; i--)
            {
                Material material = container.Ingredients[i].LiquidMaterial;
                if (material != null)
                    return material;
            }

            return defaultLiquidMaterial;
        }
    }
}
