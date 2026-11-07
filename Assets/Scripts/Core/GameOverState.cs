namespace TypeStrike.Core
{
    /// <summary>
    /// Active when player hull reaches 0.
    /// State transitions are handled centrally by GameFlowStateMachine.
    /// </summary>
    public class GameOverState : IGameState
    {
        public void Enter()
        {
        }

        public void Exit()
        {
        }
    }
}
