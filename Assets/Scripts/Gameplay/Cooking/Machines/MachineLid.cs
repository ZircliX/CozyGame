using System;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Couvercle d'une machine (marmite) : posé décalé sur le haut quand elle est vide ou prête,
    /// fermé pendant la chauffe. La pose fermée est celle du couvercle dans le prefab.
    /// </summary>
    public class MachineLid : MonoBehaviour
    {
        [Tooltip("Vide : la Machine de ce GameObject ou d'un parent.")]
        [SerializeField] private Machine machine;

        [Tooltip("Le couvercle, placé fermé dans le prefab.")]
        [SerializeField] private Transform lid;

        [Tooltip("Décalage local ajouté à la pose fermée quand le couvercle est ouvert.")]
        [SerializeField] private Vector3 openOffset = new(0.1f, 0.03f, 0f);

        [Tooltip("Rotation locale (euler) ajoutée à la pose fermée quand le couvercle est ouvert.")]
        [SerializeField] private Vector3 openRotation = new(0f, 0f, -12f);

        [SerializeField, Min(0f)] private float moveDuration = 0.3f;

        private Vector3 closedPosition;
        private Quaternion closedRotation;
        private int moveVersion;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (machine == null)
                machine = GetComponentInParent<Machine>();

            if (lid == null)
                return;

            closedPosition = lid.localPosition;
            closedRotation = lid.localRotation;

            if (machine != null)
                machine.StateChanged += OnStateChanged;

            // Pose de départ immédiate, sans animation.
            IsOpen = ShouldBeOpen();
            lid.SetLocalPositionAndRotation(TargetPosition(IsOpen), TargetRotation(IsOpen));
        }

        private void OnDestroy()
        {
            if (machine != null)
                machine.StateChanged -= OnStateChanged;
        }

        private bool ShouldBeOpen() => machine == null || machine.State != Machine.MachineState.Working;

        private Vector3 TargetPosition(bool open) => open ? closedPosition + openOffset : closedPosition;

        private Quaternion TargetRotation(bool open) => open ? closedRotation * Quaternion.Euler(openRotation) : closedRotation;

        private void OnStateChanged(Machine changed)
        {
            bool open = ShouldBeOpen();
            if (open == IsOpen)
                return;

            IsOpen = open;
            _ = MoveAsync(TargetPosition(open), TargetRotation(open));
        }

        private async Awaitable MoveAsync(Vector3 targetPosition, Quaternion targetRotation)
        {
            // Un nouveau changement d'état interrompt l'animation en cours.
            int version = ++moveVersion;
            Vector3 startPosition = lid.localPosition;
            Quaternion startRotation = lid.localRotation;
            try
            {
                for (float time = 0f; time < moveDuration; time += Time.deltaTime)
                {
                    float t = Mathf.SmoothStep(0f, 1f, time / moveDuration);
                    lid.SetLocalPositionAndRotation(
                        Vector3.Lerp(startPosition, targetPosition, t),
                        Quaternion.Slerp(startRotation, targetRotation, t));
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                    if (version != moveVersion)
                        return;
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            lid.SetLocalPositionAndRotation(targetPosition, targetRotation);
        }
    }
}
