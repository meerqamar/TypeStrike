namespace TypeStrike.Core
{
    /// <summary>
    /// Active while gameplay is actively running (typing words and destroying enemy ships).
    /// State transitions are handled centrally by GameFlowStateMachine.
    /// </summary>
    public class PlayingState : IGameState
    {
        public void Enter()
        {
        }

        public void Exit()
        {
        }
    }
}
