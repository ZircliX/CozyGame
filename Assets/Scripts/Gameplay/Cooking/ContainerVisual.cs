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
        [Tooltip("Taille minimale d'un topping dans le récipient (sa plus grande dimension, en mètres) : les plus petits " +
                 "sont agrandis pour rester visibles. 0 = taille du modèle.")]
        [SerializeField, Min(0f)] private float minToppingSize = 0.1f;
        [Tooltip("Hauteur minimale (en mètres) dont un topping dépasse de son emplacement (le niveau du liquide) : ceux " +
                 "modélisés sous la surface (copeaux, étoiles) sont remontés pour reposer sur la boisson. 0 = position du modèle.")]
        [SerializeField, Min(0f)] private float minToppingEmergence = 0.015f;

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
                    FitTopping(Spawn(prefab, toppingPoints[i % toppingPoints.Length]), minToppingSize, minToppingEmergence);
            }
        }

        /// <summary>
        /// Rend un visuel de topping lisible dans son emplacement (son parent, au niveau du liquide) : agrandi autour de son pivot
        /// si sa plus grande dimension est sous <paramref name="minSize"/>, puis remonté s'il dépasse de moins de
        /// <paramref name="minEmergence"/> au-dessus de l'emplacement, sans jamais flotter au-dessus. Le prefab n'est pas modifié.
        /// </summary>
        public static void FitTopping(GameObject visual, float minSize, float minEmergence)
        {
            if (visual == null || visual.transform.parent == null)
                return;

            Transform point = visual.transform.parent;
            if (!TryGetBounds(visual, point, out Bounds bounds))
                return;

            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (minSize > 0f && size > 0f && size < minSize)
            {
                visual.transform.localScale *= minSize / size;
                TryGetBounds(visual, point, out bounds);
            }

            // Au plus jusqu'à ce que le bas du visuel touche le liquide.
            if (minEmergence > 0f && bounds.max.y < minEmergence && bounds.min.y < 0f)
                visual.transform.position += point.up * Mathf.Min(minEmergence - bounds.max.y, -bounds.min.y);
        }

        // Boîte des modèles du visuel dans le repère de l'emplacement, en mètres (y = hauteur au-dessus du liquide).
        private static bool TryGetBounds(GameObject visual, Transform point, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            Quaternion toPoint = Quaternion.Inverse(point.rotation);
            foreach (Renderer visualRenderer in visual.GetComponentsInChildren<Renderer>())
            {
                // Boîte exacte pour un mesh ; boîte monde pour un mesh skinné (dont la boîte locale suit l'os racine).
                Bounds box;
                Matrix4x4 toWorld;
                if (visualRenderer is MeshRenderer)
                    (box, toWorld) = (visualRenderer.localBounds, visualRenderer.localToWorldMatrix);
                else if (visualRenderer is SkinnedMeshRenderer)
                    (box, toWorld) = (visualRenderer.bounds, Matrix4x4.identity);
                else
                    continue;

                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 local = box.center + Vector3.Scale(box.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f));
                    Vector3 position = toPoint * (toWorld.MultiplyPoint3x4(local) - point.position);
                    if (found)
                        bounds.Encapsulate(position);
                    else
                        bounds = new Bounds(position, Vector3.zero);
                    found = true;
                }
            }

            return found;
        }

        private GameObject Spawn(GameObject prefab, Transform parent)
        {
            GameObject visual = Instantiate(prefab, parent);

            // Sinon le rayon du joueur toucherait les visuels de la tasse qu'il tient.
            foreach (Collider visualCollider in visual.GetComponentsInChildren<Collider>())
                visualCollider.enabled = false;

            spawnedVisuals.Add(visual);
            return visual;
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
