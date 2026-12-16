using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Morceaux d'un objet brisé (<see cref="Throwable"/>) : ils se dispersent, restent un moment au sol, puis s'effacent
    /// en fondu et disparaissent. Purement visuels : sur la couche Ignore Raycast, ils n'arrêtent ni le rayon du joueur,
    /// ni le joueur lui-même. Les morceaux de la tasse sont générés par le menu CozyGame/Rebuild Cup Debris.
    /// </summary>
    public class Debris : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Header("Durées")]
        [Tooltip("Temps entre l'impact et le début du fondu, en secondes.")]
        [SerializeField, Min(0f)] private float restDuration = 1.5f;
        [Tooltip("Durée du fondu vers la transparence, en secondes.")]
        [SerializeField, Min(0f)] private float fadeDuration = 1f;
        [Tooltip("Version transparente du matériau des morceaux, posée au début du fondu.")]
        [SerializeField] private Material fadeMaterial;

        [Header("Dispersion")]
        [Tooltip("Vitesse d'éclatement des morceaux depuis le centre de l'objet, en m/s.")]
        [SerializeField, Min(0f)] private float scatterSpeed = 1.2f;
        [Tooltip("Part de la vitesse de l'objet que gardent les morceaux en rebondissant.")]
        [SerializeField, Range(0f, 1f)] private float bounce = 0.25f;
        [Tooltip("Rotation maximale des morceaux au départ, en degrés par seconde.")]
        [SerializeField, Min(0f)] private float spin = 500f;

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private Color color;
        private float elapsed;
        private bool isScattered;
        private bool isFading;

        /// <summary>Disperse les morceaux après un impact. Le fondu commence ensuite tout seul.</summary>
        /// <param name="velocity">Vitesse de l'objet juste avant l'impact.</param>
        /// <param name="normal">Normale de l'obstacle touché.</param>
        /// <param name="center">Centre de l'objet brisé.</param>
        /// <param name="thrower">Le lanceur, que les morceaux traversent (null = personne).</param>
        public void Scatter(Vector3 velocity, Vector3 normal, Vector3 center, Transform thrower)
        {
            isScattered = true;
            IgnoreCollisionsWith(thrower);

            Vector3 rebound = Vector3.Reflect(velocity, normal) * bounce;
            foreach (Rigidbody body in GetComponentsInChildren<Rigidbody>())
            {
                Vector3 outward = (body.worldCenterOfMass - center).normalized * (scatterSpeed * Random.Range(0.5f, 1.5f));
                Vector3 start = rebound + outward;
                // Aucun morceau ne part dans l'obstacle.
                start -= Mathf.Min(0f, Vector3.Dot(start, normal)) * normal;

                // Un morceau qui apparaît un peu dans un mur en ressort doucement.
                body.maxDepenetrationVelocity = 1f;
                body.linearVelocity = start;
                body.angularVelocity = Random.insideUnitSphere * (spin * Mathf.Deg2Rad);
            }
        }

        private void Update()
        {
            if (!isScattered)
                return;

            elapsed += Time.deltaTime;
            if (elapsed < restDuration)
                return;

            if (!isFading)
                BeginFade();

            float progress = fadeDuration > 0f ? (elapsed - restDuration) / fadeDuration : 1f;
            if (progress >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            SetAlpha(1f - progress);
        }

        private void BeginFade()
        {
            isFading = true;
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            color = fadeMaterial != null ? fadeMaterial.GetColor(BaseColor) : Color.white;

            foreach (Renderer shard in renderers)
            {
                if (fadeMaterial != null)
                    shard.sharedMaterial = fadeMaterial;
                // L'ombre d'un objet transparent reste pleine : elle survivrait au morceau.
                shard.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void SetAlpha(float alpha)
        {
            block.SetColor(BaseColor, new Color(color.r, color.g, color.b, color.a * alpha));
            foreach (Renderer shard in renderers)
                shard.SetPropertyBlock(block);
        }

        private void IgnoreCollisionsWith(Transform thrower)
        {
            if (thrower == null)
                return;

            Collider[] shards = GetComponentsInChildren<Collider>();
            foreach (Collider body in thrower.GetComponentsInChildren<Collider>())
            {
                foreach (Collider shard in shards)
                    Physics.IgnoreCollision(shard, body);
            }
        }
    }
}
