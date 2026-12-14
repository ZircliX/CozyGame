using System;
using UnityEngine;

namespace CozyGame.Gameplay.Days
{
    /// <summary>
    /// Store de la fenêtre du stand : il descend quand la journée se termine (récap), et remonte quand la suivante commence.
    /// Seule la position locale du store bouge, de sa position de départ (levé) à celle-ci + <see cref="loweredOffset"/>.
    /// </summary>
    public class StoreShutter : MonoBehaviour
    {
        [Tooltip("Vide : la première DayCycle de la scène.")]
        [SerializeField] private DayCycle day;
        [Tooltip("La partie qui descend. Vide : ce transform.")]
        [SerializeField] private Transform shutter;
        [Tooltip("Déplacement local du store une fois baissé, par rapport à sa position levée.")]
        [SerializeField] private Vector3 loweredOffset = new(0f, -1.5f, 0f);
        [Tooltip("Durée de la descente (et de la remontée), en secondes.")]
        [SerializeField, Min(0f)] private float duration = 1.2f;

        private Vector3 raisedPosition;
        private int moveVersion;

        public bool IsLowered { get; private set; }

        private void Awake()
        {
            if (shutter == null)
                shutter = transform;
            raisedPosition = shutter.localPosition;

            if (day == null)
                day = FindAnyObjectByType<DayCycle>();
            if (day != null)
                day.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (day != null)
                day.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(DayCycle.DayState state)
        {
            bool lower = state == DayCycle.DayState.Recap;
            if (lower == IsLowered)
                return;

            IsLowered = lower;
            _ = MoveAsync(lower ? raisedPosition + loweredOffset : raisedPosition);
        }

        private async Awaitable MoveAsync(Vector3 target)
        {
            // Un nouveau changement interrompt le mouvement en cours.
            int version = ++moveVersion;
            Vector3 start = shutter.localPosition;
            try
            {
                for (float time = 0f; time < duration; time += Time.deltaTime)
                {
                    // Descente qui ralentit en bas, comme un store qu'on tire.
                    float t = 1f - Mathf.Pow(1f - time / duration, 3f);
                    shutter.localPosition = Vector3.Lerp(start, target, t);
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                    if (version != moveVersion)
                        return;
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            shutter.localPosition = target;
        }
    }
}
