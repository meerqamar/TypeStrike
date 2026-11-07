namespace TypeStrike.Core
{
    /// <summary>
    /// Active while the game is paused.
    /// Time.timeScale manipulation is handled by GameManager's state exit/enter hooks.
    /// State transitions are handled centrally by GameFlowStateMachine.
    /// </summary>
    public class PausedState : IGameState
    {
        public void Enter()
        {
        }

        public void Exit()
        {
        }
    }
}
