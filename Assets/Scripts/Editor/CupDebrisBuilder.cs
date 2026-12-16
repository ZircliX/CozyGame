using System.Collections.Generic;
using System.Linq;
using CozyGame.Gameplay.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Editor
{
    /// <summary>
    /// Découpe le modèle de la tasse en morceaux et les enregistre dans un prefab de <see cref="Debris"/>, branché sur la tasse.
    /// À relancer (menu CozyGame/Rebuild Cup Debris) si le modèle de la tasse change. Le tirage est fixe : même tasse, mêmes morceaux.
    /// </summary>
    public static class CupDebrisBuilder
    {
        public const string CupPath = "Assets/Project/Prefabs/Tasse.prefab";
        public const string DebrisPath = "Assets/Project/Prefabs/Morceaux de tasse.prefab";
        public const string MeshesPath = "Assets/Project/Meshes/Cup_Debris.asset";
        public const string FadeMaterialPath = "Assets/Project/Materials/Cup_Debris_Fade.mat";
        public const string PhysicsMaterialPath = "Assets/Project/Materials/Cup_Debris.physicMaterial";

        public const int ShardCount = 10;

        // L'enfant de la tasse qui porte son modèle (corps et anse), sans la boisson ni les toppings.
        private const string ModelName = "Cup";
        private const int IgnoreRaycastLayer = 2;
        private const int Seed = 7;

        // Chaque coupe laisse au moins cette part de la surface au plus petit des deux morceaux.
        private const float MinShare = 0.3f;

        [MenuItem("CozyGame/Rebuild Cup Debris")]
        public static void Rebuild()
        {
            using var cup = new PrefabUtility.EditPrefabContentsScope(CupPath);
            Transform root = cup.prefabContentsRoot.transform;
            MeshFilter[] filters = root.Find(ModelName).GetComponentsInChildren<MeshFilter>();
            Material material = filters[0].GetComponent<MeshRenderer>().sharedMaterial;

            Bounds bounds = BoundsOf(filters, root);
            List<SliceMesh> shards = Shatter(filters.Select(filter => Closed(filter, root)).ToList());
            Debris debris = SaveDebris(shards, material);
            WireCup(root.gameObject, debris, bounds);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Cozy] {shards.Count} morceaux de tasse enregistrés dans {DebrisPath}");
        }

        private static SliceMesh Closed(MeshFilter filter, Transform root)
        {
            SliceMesh mesh = SliceMesh.From(filter.sharedMesh, root.worldToLocalMatrix * filter.transform.localToWorldMatrix);
            // L'anse est ouverte aux deux bouts, cachés dans le corps de la tasse tant qu'elle est entière.
            if (!mesh.TryClose())
                throw new System.InvalidOperationException($"Le modèle {filter.name} a un trou qui ne se rebouche pas simplement.");

            return mesh;
        }

        // Coupe toujours le plus grand morceau, par un plan au hasard, jusqu'à en avoir assez.
        private static List<SliceMesh> Shatter(List<SliceMesh> shards)
        {
            var random = new System.Random(Seed);
            while (shards.Count < ShardCount)
            {
                SliceMesh largest = shards.OrderByDescending(shard => shard.Area).First();
                shards.Remove(largest);
                (SliceMesh front, SliceMesh back) = Split(largest, random);
                shards.Add(front);
                shards.Add(back);
            }

            return shards;
        }

        private static (SliceMesh, SliceMesh) Split(SliceMesh shard, System.Random random)
        {
            float area = shard.Area;
            Vector3 center = shard.Centroid;
            for (int attempt = 0; attempt < 2000; attempt++)
            {
                var plane = new Plane(RandomDirection(random), center + RandomDirection(random) * 0.02f);
                if (MeshSlicer.TrySlice(shard, plane, out SliceMesh front, out SliceMesh back)
                    && Mathf.Min(front.Area, back.Area) > area * MinShare
                    // Un morceau d'un seul tenant : sinon deux éclats séparés bougeraient ensemble.
                    && front.PartCount == 1 && back.PartCount == 1)
                    return (front, back);
            }

            throw new System.InvalidOperationException("Aucune coupe propre trouvée pour un morceau de la tasse.");
        }

        private static Vector3 RandomDirection(System.Random random)
        {
            Vector3 direction;
            do
            {
                direction = new Vector3((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f);
            } while (direction.sqrMagnitude is > 1f or < 0.01f);

            return direction.normalized;
        }

        private static Debris SaveDebris(List<SliceMesh> shards, Material material)
        {
            Material fade = SaveFadeMaterial(material);
            PhysicsMaterial physics = SavePhysicsMaterial();
            AssetDatabase.DeleteAsset(MeshesPath);

            var root = new GameObject("Morceaux de tasse") { layer = IgnoreRaycastLayer };
            try
            {
                for (int i = 0; i < shards.Count; i++)
                {
                    Vector3 pivot = shards[i].Centroid;
                    Mesh mesh = shards[i].ToMesh($"Cup_Debris_{i + 1:00}", pivot);
                    if (i == 0)
                        AssetDatabase.CreateAsset(mesh, MeshesPath);
                    else
                        AssetDatabase.AddObjectToAsset(mesh, MeshesPath);

                    CreateShard(root.transform, $"Morceau {i + 1}", pivot, mesh, material, physics);
                }

                var debris = root.AddComponent<Debris>();
                var serialized = new SerializedObject(debris);
                serialized.FindProperty("fadeMaterial").objectReferenceValue = fade;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, DebrisPath).GetComponent<Debris>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreateShard(Transform parent, string name, Vector3 position, Mesh mesh, Material material, PhysicsMaterial physics)
        {
            var shard = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(Rigidbody))
            {
                layer = IgnoreRaycastLayer,
            };
            shard.transform.SetParent(parent, false);
            shard.transform.localPosition = position;
            shard.GetComponent<MeshFilter>().sharedMesh = mesh;
            shard.GetComponent<MeshRenderer>().sharedMaterial = material;

            var collider = shard.GetComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = mesh;
            collider.sharedMaterial = physics;
            // Les enveloppes convexes de morceaux voisins se chevauchent : sans ça, ils se repousseraient violemment.
            collider.excludeLayers = 1 << IgnoreRaycastLayer;

            var body = shard.GetComponent<Rigidbody>();
            body.mass = 0.05f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        /// <summary>Variante transparente du matériau de la tasse : ses textures suivent celles de la tasse.</summary>
        private static Material SaveFadeMaterial(Material source)
        {
            var fade = AssetDatabase.LoadAssetAtPath<Material>(FadeMaterialPath);
            if (fade == null)
            {
                fade = new Material(source.shader);
                AssetDatabase.CreateAsset(fade, FadeMaterialPath);
            }

            fade.parent = source;
            // Un nouveau matériau surcharge tout, textures vides comprises : on repart du matériau de la tasse.
            fade.RevertAllPropertyOverrides();
            fade.SetFloat("_Surface", 1f);
            fade.SetFloat("_Blend", 0f);
            // Sinon les reflets resteraient visibles une fois le morceau transparent.
            fade.SetFloat("_BlendModePreserveSpecular", 0f);
            fade.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            fade.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            fade.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            fade.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            fade.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            fade.SetOverrideTag("RenderType", "Transparent");
            fade.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(fade);
            return fade;
        }

        private static PhysicsMaterial SavePhysicsMaterial()
        {
            var physics = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsMaterialPath);
            if (physics != null)
                return physics;

            physics = new PhysicsMaterial
            {
                bounciness = 0.3f,
                dynamicFriction = 0.6f,
                staticFriction = 0.6f,
                // Le décor n'a pas de matériau physique : c'est le rebond des morceaux qui compte.
                bounceCombine = PhysicsMaterialCombine.Maximum,
            };
            AssetDatabase.CreateAsset(physics, PhysicsMaterialPath);
            return physics;
        }

        private static void WireCup(GameObject cup, Debris debris, Bounds bounds)
        {
            bool isNew = !cup.TryGetComponent(out Throwable throwable);
            if (isNew)
                throwable = cup.AddComponent<Throwable>();

            var serialized = new SerializedObject(throwable);
            serialized.FindProperty("debrisPrefab").objectReferenceValue = debris;
            // Réglages de départ seulement : une reconstruction garde ceux de l'utilisateur.
            if (isNew)
            {
                serialized.FindProperty("center").vector3Value = new Vector3(0f, bounds.center.y, 0f);
                serialized.FindProperty("radius").floatValue = bounds.extents.y;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Bounds BoundsOf(MeshFilter[] filters, Transform root)
        {
            Bounds bounds = filters[0].GetComponent<Renderer>().bounds;
            foreach (MeshFilter filter in filters)
                bounds.Encapsulate(filter.GetComponent<Renderer>().bounds);
            bounds.center -= root.position;
            return bounds;
        }
    }
}
