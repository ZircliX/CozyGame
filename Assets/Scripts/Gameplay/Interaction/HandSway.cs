using System;
using UnityEngine;

namespace CozyGame.Gameplay.Interaction
{
    /// <summary>
    /// Balancement de l'objet tenu : quand la caméra tourne ou que le joueur marche, le point de prise traîne un peu derrière
    /// (décalage et inclinaison), puis revient en douceur à sa place. Réglages portés par <see cref="Hands"/>.
    /// </summary>
    [Serializable]
    public class HandSway
    {
        [SerializeField] private bool enabled = true;
        [Tooltip("Décalage par degré/seconde de rotation de la caméra, en mètres.")]
        [SerializeField, Min(0f)] private float lookOffset = 0.00012f;
        [Tooltip("Inclinaison par degré/seconde de rotation de la caméra, en degrés.")]
        [SerializeField, Min(0f)] private float lookTilt = 0.03f;
        [Tooltip("Décalage par m/s de déplacement du joueur, en mètres (l'objet traîne derrière).")]
        [SerializeField, Min(0f)] private float moveOffset = 0.008f;
        [Tooltip("Décalage maximal, en mètres.")]
        [SerializeField, Min(0f)] private float maxOffset = 0.04f;
        [Tooltip("Inclinaison maximale, en degrés.")]
        [SerializeField, Min(0f)] private float maxTilt = 8f;
        [Tooltip("Vitesse de suivi : plus c'est grand, plus l'objet rattrape vite sa place.")]
        [SerializeField, Min(0.1f)] private float smoothing = 9f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Quaternion lastViewRotation;
        private Vector3 lastViewPosition;
        private Vector3 offset;
        private Vector3 tilt;
        private bool started;

        /// <summary>Position du point de prise au repos (sans balancement).</summary>
        public Vector3 RestPosition => restPosition;

        /// <summary>Mémorise la pose de repos du point de prise.</summary>
        public void Begin(Transform holdPoint)
        {
            restPosition = holdPoint.localPosition;
            restRotation = holdPoint.localRotation;
            offset = tilt = Vector3.zero;
            started = false;
        }

        /// <summary>Décale le point de prise d'après le mouvement de son parent (la caméra) depuis le dernier appel.</summary>
        public void Apply(Transform holdPoint, float deltaTime)
        {
            Transform view = holdPoint.parent;
            if (!enabled || view == null || deltaTime <= 0f)
                return;

            if (!started)
            {
                lastViewRotation = view.rotation;
                lastViewPosition = view.position;
                started = true;
            }

            // Vitesse de rotation de la caméra (en °/s, dans son repère) et vitesse de déplacement locale.
            Vector3 turn = (Quaternion.Inverse(lastViewRotation) * view.rotation).eulerAngles;
            float yawRate = Mathf.DeltaAngle(0f, turn.y) / deltaTime;
            float pitchRate = Mathf.DeltaAngle(0f, turn.x) / deltaTime;
            Vector3 velocity = view.InverseTransformDirection(view.position - lastViewPosition) / deltaTime;
            lastViewRotation = view.rotation;
            lastViewPosition = view.position;

            Vector3 targetOffset = new Vector3(-yawRate, pitchRate, 0f) * lookOffset - velocity * moveOffset;
            targetOffset = Vector3.ClampMagnitude(targetOffset, maxOffset);
            Vector3 targetTilt = new Vector3(-pitchRate, -yawRate, yawRate) * lookTilt;
            targetTilt = Vector3.ClampMagnitude(targetTilt, maxTilt);

            float blend = 1f - Mathf.Exp(-smoothing * deltaTime);
            offset = Vector3.Lerp(offset, targetOffset, blend);
            tilt = Vector3.Lerp(tilt, targetTilt, blend);

            holdPoint.localPosition = restPosition + offset;
            holdPoint.localRotation = restRotation * Quaternion.Euler(tilt);
        }
    }
}
