using System;
using CozyGame.Gameplay.Audio;
using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Objet que le joueur lance devant lui en le jetant (clic droit maintenu) : il vole en cloche dans la direction du regard
    /// et se brise sur le premier obstacle solide (<see cref="Debris"/>). Les objets posés (triggers) et le joueur ne l'arrêtent pas.
    /// Le vol est calculé ici, sans Rigidbody : balayé à chaque frame, l'objet ne peut pas traverser un mur.
    /// </summary>
    [RequireComponent(typeof(Carryable))]
    public class Throwable : MonoBehaviour
    {
        [Header("Lancer")]
        [Tooltip("Vitesse au départ de la main, en m/s.")]
        [SerializeField, Min(0.1f)] private float speed = 7f;
        [Tooltip("Vitesse ajoutée vers le haut, pour une trajectoire en cloche, en m/s.")]
        [SerializeField, Min(0f)] private float lift = 1.5f;
        [Tooltip("Distance à laquelle la trajectoire rejoint l'axe du regard (la main est décalée sur le côté), en mètres.")]
        [SerializeField, Min(0.1f)] private float aimDistance = 3f;
        [Tooltip("Rotation de l'objet sur lui-même pendant le vol, en degrés par seconde.")]
        [SerializeField] private float spin = 540f;
        [Tooltip("Durée de vol maximale, en secondes : un objet perdu dehors disparaît ensuite sans se briser.")]
        [SerializeField, Min(0f)] private float maxFlightTime = 4f;

        [Header("Impact")]
        [Tooltip("Centre de l'objet (repère de l'objet) : il tourne autour et c'est lui qui touche les obstacles.")]
        [SerializeField] private Vector3 center;
        [Tooltip("Rayon de l'objet autour de son centre, en mètres.")]
        [SerializeField, Min(0.01f)] private float radius = 0.12f;
        [Tooltip("Les morceaux laissés à l'impact. Vide = l'objet disparaît simplement.")]
        [SerializeField] private Debris debrisPrefab;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        private Transform thrower;
        private Vector3 velocity;
        private Vector3 spinAxis;
        private float flightTime;

        /// <summary>Lancé, et pas encore brisé.</summary>
        public bool IsFlying { get; private set; }

        /// <summary>Appelé à l'impact, juste avant que l'objet disparaisse.</summary>
        public event Action<Throwable> Broke;

        private Vector3 Center => transform.TransformPoint(center);

        /// <summary>
        /// Lance l'objet tenu dans la direction de <paramref name="eye"/>. Il quitte aussitôt les mains, contenu compris.
        /// </summary>
        public void Throw(Transform eye, Transform owner)
        {
            if (IsFlying)
                return;

            GetComponent<Carryable>().LetGo();
            thrower = owner;
            Vector3 start = Center;
            velocity = (eye.position + eye.forward * aimDistance - start).normalized * speed + Vector3.up * lift;
            spinAxis = eye.right;
            flightTime = 0f;
            IsFlying = true;

            // La main peut dépasser de l'autre côté d'un mur : on part de l'œil, qui est toujours du bon côté.
            if (TryHit(eye.position, start, out Vector3 position, out Vector3 normal))
                Break(position, normal);
        }

        private void Update()
        {
            if (!IsFlying)
                return;

            flightTime += Time.deltaTime;
            if (flightTime > maxFlightTime)
            {
                IsFlying = false;
                Destroy(gameObject);
                return;
            }

            velocity += Physics.gravity * Time.deltaTime;
            Vector3 from = Center;
            Vector3 to = from + velocity * Time.deltaTime;
            transform.rotation = Quaternion.AngleAxis(spin * Time.deltaTime, spinAxis) * transform.rotation;

            if (TryHit(from, to, out Vector3 position, out Vector3 normal))
                Break(position, normal);
            else
                MoveCenterTo(to);
        }

        private void MoveCenterTo(Vector3 position) => transform.position += position - Center;

        /// <summary>Le premier obstacle solide entre deux positions du centre. <paramref name="position"/> : où le centre s'arrête.</summary>
        private bool TryHit(Vector3 from, Vector3 to, out Vector3 position, out Vector3 normal)
        {
            Vector3 path = to - from;
            float distance = path.magnitude;
            Vector3 direction = distance > 0f ? path / distance : Vector3.down;
            float nearest = float.MaxValue;
            normal = -direction;

            // Les débris d'une tasse précédente sont sur la couche Ignore Raycast : exclus du masque par défaut.
            int count = Physics.SphereCastNonAlloc(from, radius, direction, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance >= nearest || (thrower != null && hit.transform.IsChildOf(thrower)))
                    continue;

                nearest = hit.distance;
                // Distance nulle : déjà au contact au départ, la normale est alors l'opposé de la direction.
                normal = hit.normal;
            }

            bool found = nearest < float.MaxValue;
            position = found ? from + direction * nearest : to;
            return found;
        }

        private void Break(Vector3 position, Vector3 normal)
        {
            IsFlying = false;
            MoveCenterTo(position);
            GameAudio.Play(GameAudio.Sounds.BreakSound(GetComponent<Carryable>()));

            if (debrisPrefab != null)
            {
                Debris debris = Instantiate(debrisPrefab, transform.position, transform.rotation);
                debris.Scatter(velocity, normal, position, thrower);
            }

            Broke?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
