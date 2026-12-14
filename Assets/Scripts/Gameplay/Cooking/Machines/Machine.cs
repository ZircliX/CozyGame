using System;
using Ami.BroAudio;
using CozyGame.Gameplay.Audio;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Interaction;
using UnityEngine;

namespace CozyGame.Gameplay.Cooking
{
    /// <summary>
    /// Marmite (ou toute machine du même principe), pilotée par son <see cref="MachineData"/> :
    /// <list type="number">
    /// <item><b>Empty</b> : clic avec une bouteille en main → elle est versée (la bouteille retourne à sa place).
    /// Machine avec un <see cref="MachineData.BuiltInIngredient"/> (chauffe-lait) : un simple clic lance la chauffe.</item>
    /// <item><b>Working</b> : chauffe pendant <see cref="MachineData.WorkDuration"/> secondes.</item>
    /// <item><b>Ready</b> : clic avec une tasse vide en main → la tasse est remplie et la machine redevient vide.</item>
    /// </list>
    /// </summary>
    public class Machine : MonoBehaviour, IInteractable, IInteractionPrompt, IInteractionHint
    {
        public enum MachineState
        {
            Empty,
            Working,
            Ready,
        }

        [SerializeField] private MachineData data;

        public MachineData Data => data;
        public MachineState State { get; private set; } = MachineState.Empty;
        /// <summary>Ce qui a été versé, null quand la machine est vide.</summary>
        public IngredientData Content { get; private set; }
        /// <summary>0 → 1 pendant la chauffe (pour une jauge, de la vapeur...).</summary>
        public float Progress { get; private set; }

        public event Action<Machine> StateChanged;

        private IAudioPlayer workPlayer;

        // Coupé si la machine disparaît en pleine chauffe.
        protected virtual void OnDestroy() => StopWorkSound();

        public virtual bool CanInteract(PlayerInteraction interactor)
        {
            if (data == null)
                return false;

            return State switch
            {
                MachineState.Empty => data.BuiltInIngredient != null
                    || (interactor.Hands.TryGetHeld(out Ingredient bottle) && Accepts(bottle.Data)),
                MachineState.Ready => interactor.Hands.TryGetHeld(out Container cup) && CanFill(cup),
                _ => false,
            };
        }

        public virtual string GetPrompt(PlayerInteraction interactor) => State switch
        {
            MachineState.Ready => "Fill the cup",
            _ when data != null && data.BuiltInIngredient != null => "Heat",
            _ => "Pour",
        };

        /// <summary>Ce qui manque pour utiliser la machine quand on ne peut pas agir dessus (affiché sous le viseur).</summary>
        public virtual string GetHint(PlayerInteraction interactor)
        {
            if (data == null || CanInteract(interactor))
                return null;

            return State switch
            {
                MachineState.Working => "Heating...",
                MachineState.Ready => "Bring an empty cup",
                _ when data.BuiltInIngredient == null => "Bring a bottle",
                _ => null,
            };
        }

        public void Interact(PlayerInteraction interactor)
        {
            if (!CanInteract(interactor))
                return;

            if (State == MachineState.Empty && data.BuiltInIngredient != null)
                StartWork(data.BuiltInIngredient);
            else if (State == MachineState.Empty && interactor.Hands.TryGetHeld(out Ingredient bottle))
                Pour(bottle);
            else if (State == MachineState.Ready && interactor.Hands.TryGetHeld(out Container cup))
                Fill(cup);
        }

        /// <summary>
        /// Les toppings et les ajouts (poudre, œuf...) vont dans la tasse, pas dans la machine.
        /// Liste vide dans les données = toutes les bouteilles sont acceptées.
        /// Une machine qui fournit son propre ingrédient (chauffe-lait) n'accepte aucune bouteille.
        /// </summary>
        public bool Accepts(IngredientData ingredient)
        {
            if (ingredient == null || ingredient is ToppingData or CupAdditionData || data.BuiltInIngredient != null)
                return false;

            IngredientData[] accepted = data.AcceptedIngredients;
            return accepted == null || accepted.Length == 0 || Array.IndexOf(accepted, ingredient) >= 0;
        }

        private bool CanFill(Container cup) => cup.Ingredients.Count == 0 && cup.CanAdd(Content);

        private void Pour(Ingredient bottle)
        {
            GameAudio.Play(GameAudio.Sounds.BottlePour, transform);
            bottle.Carryable.Release();
            StartWork(bottle.Data);
        }

        private void StartWork(IngredientData content)
        {
            Content = content;
            CookingEvents.RaiseIngredientUsed(content);
            _ = WorkAsync();
        }

        private async Awaitable WorkAsync()
        {
            Progress = 0f;
            SetState(MachineState.Working);
            workPlayer = GameAudio.Play(data.WorkSound, transform);
            try
            {
                for (float time = 0f; time < data.WorkDuration; time += Time.deltaTime)
                {
                    Progress = time / data.WorkDuration;
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Machine détruite pendant la chauffe.
                return;
            }

            Progress = 1f;
            StopWorkSound();
            SetState(MachineState.Ready);
        }

        private void StopWorkSound()
        {
            if (data != null)
                GameAudio.Stop(workPlayer, data.WorkSound);
            workPlayer = null;
        }

        private void Fill(Container cup)
        {
            cup.TryAdd(Content);
            GameAudio.Play(GameAudio.Sounds.CupFill, transform);
            Content = null;
            Progress = 0f;
            SetState(MachineState.Empty);
        }

        private void SetState(MachineState state)
        {
            State = state;
            StateChanged?.Invoke(this);
        }
    }
}
