namespace TypeStrike.Core
{
    /// <summary>
    /// Lifecycle interface for game flow states.
    /// State classes hold Enter() and Exit() hooks for state-specific side effects.
    /// All transition rules are centralized in GameFlowStateMachine to eliminate duplicate logic.
    /// </summary>
    public interface IGameState
    {
        void Enter();
        void Exit();
    }
}
