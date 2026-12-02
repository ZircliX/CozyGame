using System;

namespace ZTools.ObjectiveSystem.Core
{
    /// <summary>
    /// The non-generic base interface for all runtime objectives.
    /// This allows the ObjectivesManager to treat all objectives polymorphically.
    /// </summary>
    public interface IObjectiveHandler
    {
        /// <summary>
        /// Gets the base objective data (polymorphic access to common properties).
        /// </summary>
        ObjectiveData ObjectiveData { get; }
        int StepIndex { get; }

        /// <summary>
        /// Gets the current progress towards objective completion.
        /// </summary>
        ObjectiveProgression CurrentProgress { get; }

        /// <summary>
        /// The current state of the objective (<see cref="ObjectiveState"/>).
        /// </summary>
        ObjectiveState State { get; }
        
        event Action<ObjectiveProgression> OnObjectiveProgress;
        event Action<int> OnObjectiveStepChanged;
        
        event Action<IObjectiveHandler, ObjectiveState> OnObjectiveStateChanged;

        /// <summary>
        /// Initializes the objective and sets it to its initial state.
        /// </summary>
        bool InitializeObjective(ObjectiveData data);

        /// <summary>
        /// Disposes of the objective, cleans up subscriptions, and sets it to a disposed state.
        /// </summary>
        void DisposeObjective();

        /// <summary>
        /// Processes a game gameEvent, potentially updating the objective's progress.
        /// </summary>
        /// <param name="gameEvent">The game gameEvent to process.</param>
        bool ProcessEvent(IGameEvent gameEvent);

        void ResetProgress();
        void SetStepIndex(int stepIndex);
    }
}