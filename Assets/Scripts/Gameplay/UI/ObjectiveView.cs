using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Days;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Gameplay.UI
{
    /// <summary>
    /// Bandeau de mission (en haut au centre), seulement pendant le tutoriel : l'étape en cours de <see cref="TutorialDay"/>.
    /// Si le joueur n'a pas encore bougé quelques secondes après le début, le bandeau rappelle les touches de déplacement
    /// (lues dans le binding : ZQSD sur un clavier AZERTY).
    /// </summary>
    public class ObjectiveView : MonoBehaviour
    {
        public const string MoveHintPrefix = "Move with";

        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private TutorialDay tutorial;
        [Tooltip("Vide : celui de la scène.")]
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text objectiveText;
        [Tooltip("Délai sans bouger avant le rappel des touches de déplacement, en secondes.")]
        [SerializeField, Min(0f)] private float moveHintDelay = 5f;
        [Tooltip("Action du PlayerInput de déplacement, pour afficher ses touches.")]
        [SerializeField] private string moveActionName = "Move";

        private Vector3 startPosition;
        private bool playerMoved;
        private float idleTime;
        private string moveHint;

        private void Start()
        {
            tutorial = HudLocator.Resolve(tutorial);
            player = HudLocator.Resolve(player);
            if (player != null)
                startPosition = player.transform.position;
        }

        private void Update()
        {
            string objective = Current();
            HudLocator.SetVisible(panel, objective != null);
            if (objective != null && objectiveText != null && objectiveText.text != objective)
            {
                // Nouvelle mission : le bandeau rebondit pour attirer l'œil.
                bool wasShown = !string.IsNullOrEmpty(objectiveText.text) && panel != null && panel.activeInHierarchy;
                objectiveText.text = objective;
                if (wasShown)
                    UiAnimations.Punch(panel.transform, 0.08f, 0.35f);
            }
        }

        /// <summary>Le texte du bandeau, null s'il n'y a rien à afficher (hors tutoriel).</summary>
        private string Current()
        {
            string mission = tutorial != null ? tutorial.CurrentMissionText : null;
            if (mission == null)
                return null;

            if (tutorial.CurrentMission == TutorialDay.Mission.OpenStand && ShouldShowMoveHint())
                return MoveHint();

            return mission;
        }

        private bool ShouldShowMoveHint()
        {
            if (player == null || playerMoved)
                return false;

            if ((player.transform.position - startPosition).sqrMagnitude > 0.01f)
            {
                playerMoved = true;
                return false;
            }

            idleTime += Time.deltaTime;
            return idleTime >= moveHintDelay;
        }

        private string MoveHint()
        {
            if (moveHint != null)
                return moveHint;

            var playerInput = player != null ? player.GetComponentInParent<PlayerInput>() : FindAnyObjectByType<PlayerInput>();
            if (playerInput == null)
                playerInput = FindAnyObjectByType<PlayerInput>();

            InputAction move = playerInput != null && playerInput.actions != null ? playerInput.actions.FindAction(moveActionName) : null;
            string keys = move != null ? DirectionKeys(move) : null;
            moveHint = $"{MoveHintPrefix} {keys ?? "W A S D"}";
            return moveHint;
        }

        /// <summary>
        /// La première touche du clavier de chaque direction (haut, gauche, bas, droite), dans la disposition du clavier :
        /// « Z Q S D » en AZERTY. Les flèches, liées aux mêmes directions, sont ignorées. null si l'action n'en a pas.
        /// </summary>
        private static string DirectionKeys(InputAction move)
        {
            string[] directions = { "up", "left", "down", "right" };
            var keys = new string[directions.Length];
            for (int i = 0; i < move.bindings.Count; i++)
            {
                InputBinding binding = move.bindings[i];
                if (!binding.isPartOfComposite || !binding.effectivePath.StartsWith("<Keyboard>/") || binding.effectivePath.EndsWith("Arrow"))
                    continue;

                int direction = System.Array.IndexOf(directions, binding.name.ToLowerInvariant());
                if (direction >= 0 && keys[direction] == null)
                    keys[direction] = move.GetBindingDisplayString(i);
            }

            return System.Array.TrueForAll(keys, key => !string.IsNullOrWhiteSpace(key)) ? string.Join(" ", keys) : null;
        }
    }
}
