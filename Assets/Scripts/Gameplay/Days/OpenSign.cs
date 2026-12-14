using System;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Days
{
    /// <summary>
    /// Panneau « Open » du stand : un clic quand le stand est fermé lance la journée (<see cref="DayCycle.OpenStand"/>).
    /// Il pivote pour montrer sa face « ouvert » pendant le service, et revient côté « fermé » à la fin de la journée.
    /// La journée se termine toute seule : le panneau ne sert pas à fermer.
    /// </summary>
    public class OpenSign : MonoBehaviour, IInteractable, IInteractionPrompt
    {
        [Tooltip("Vide : la première DayCycle de la scène.")]
        [SerializeField] private DayCycle dayCycle;

        [Tooltip("Partie qui pivote. Vide : ce transform.")]
        [SerializeField] private Transform pivot;

        [Tooltip("Rotation locale ajoutée à la rotation de départ (côté fermé) quand le stand est ouvert.")]
        [SerializeField] private Vector3 openRotation = new(0f, 180f, 0f);

        [SerializeField, Min(0f)] private float flipDuration = 0.3f;

        private Quaternion closedRotation;
        private int flipVersion;
        private bool shownOpen;

        private void Awake()
        {
            if (pivot == null)
                pivot = transform;

            closedRotation = pivot.localRotation;

            if (dayCycle == null)
                dayCycle = FindAnyObjectByType<DayCycle>();

            if (dayCycle != null)
                dayCycle.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (dayCycle != null)
                dayCycle.StateChanged -= OnStateChanged;
        }

        public bool CanInteract(PlayerInteraction interactor) => dayCycle != null && dayCycle.CanOpen;

        public string GetPrompt(PlayerInteraction interactor) => "Open the stand";

        public void Interact(PlayerInteraction interactor)
        {
            if (CanInteract(interactor))
                dayCycle.OpenStand();
        }

        private void OnStateChanged(DayCycle.DayState state)
        {
            bool isOpen = state is DayCycle.DayState.Open or DayCycle.DayState.Closing;
            // Son seulement quand elle passe côté ouvert (pas en revenant côté fermé).
            if (isOpen && !shownOpen)
                GameAudio.Play(GameAudio.Sounds.SignFlip, pivot);
            shownOpen = isOpen;
            _ = FlipAsync(isOpen ? closedRotation * Quaternion.Euler(openRotation) : closedRotation);
        }

        private async Awaitable FlipAsync(Quaternion target)
        {
            // Un nouveau changement d'état interrompt l'animation en cours.
            int version = ++flipVersion;
            Quaternion start = pivot.localRotation;
            try
            {
                for (float time = 0f; time < flipDuration; time += Time.deltaTime)
                {
                    pivot.localRotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, time / flipDuration));
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                    if (version != flipVersion)
                        return;
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            pivot.localRotation = target;
        }
    }
}
