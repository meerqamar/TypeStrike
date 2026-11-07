namespace TypeStrike.Core
{
    /// <summary>
    /// Active during the break between waves.
    /// Break timer is managed by GameManager; transitions are handled by GameFlowStateMachine.
    /// </summary>
    public class WaveBreakState : IGameState
    {
        public void Enter()
        {
        }

        public void Exit()
        {
        }
    }
}
