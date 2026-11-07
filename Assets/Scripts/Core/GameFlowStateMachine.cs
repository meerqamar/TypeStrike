namespace TypeStrike.Core
{
    /// <summary>
    /// High-level states for the game loop.
    /// </summary>
    public enum GameFlowState
    {
        Menu,
        Playing,
        WaveBreak,
        Paused,
        Won,
        GameOver
    }

    /// <summary>
    /// Pure C# state machine that manages game flow transitions.
    /// Contains zero UnityEngine dependencies so it can be 100% unit tested in EditMode.
    /// Centralizing transition rules here avoids duplicate transition logic in individual state classes.
    /// </summary>
    public class GameFlowStateMachine
    {
        public GameFlowState CurrentState { get; private set; }

        private readonly HullTracker _hullTracker;

        public GameFlowStateMachine(HullTracker hullTracker = null, GameFlowState initialState = GameFlowState.Menu)
        {
            _hullTracker = hullTracker;
            CurrentState = initialState;
        }

        public GameFlowStateMachine(GameFlowState initialState) : this(null, initialState)
        {
        }

        /// <summary>
        /// Transitions from Menu to Playing.
        /// </summary>
        public bool StartGame()
        {
            if (CurrentState == GameFlowState.Menu)
            {
                CurrentState = GameFlowState.Playing;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Transitions from Playing to Paused.
        /// </summary>
        public bool Pause()
        {
            if (CurrentState == GameFlowState.Playing)
            {
                CurrentState = GameFlowState.Paused;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Transitions from Paused to Playing.
        /// </summary>
        public bool Resume()
        {
            if (CurrentState == GameFlowState.Paused)
            {
                CurrentState = GameFlowState.Playing;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Called when an active wave is cleared.
        /// If more waves remain, transitions from Playing to WaveBreak.
        /// If no waves remain, ignored for now (Sprint 4 handles boss waves).
        /// </summary>
        public bool WaveCleared(bool wavesRemain)
        {
            if (CurrentState == GameFlowState.Playing && wavesRemain)
            {
                CurrentState = GameFlowState.WaveBreak;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Transitions from WaveBreak to Playing when the break timer completes.
        /// </summary>
        public bool BreakFinished()
        {
            if (CurrentState == GameFlowState.WaveBreak)
            {
                CurrentState = GameFlowState.Playing;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Transitions to GameOver when player Hull reaches 0.
        /// Valid in:
        /// - Playing: normal gameplay lethal damage.
        /// - WaveBreak: lingering enemy breaches during break.
        /// - Paused: handles cases where a damage event arrived in the frame just before pause took effect.
        /// </summary>
        public bool HullDepleted()
        {
            if (CurrentState == GameFlowState.Playing ||
                CurrentState == GameFlowState.WaveBreak ||
                CurrentState == GameFlowState.Paused)
            {
                CurrentState = GameFlowState.GameOver;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Transitions from Won or GameOver directly into Playing (arcade retry / play again).
        /// Automatically resets HullTracker to full (8) if provided.
        /// </summary>
        public bool Restart()
        {
            if (CurrentState == GameFlowState.GameOver || CurrentState == GameFlowState.Won)
            {
                CurrentState = GameFlowState.Playing;
                _hullTracker?.Reset();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Transitions from Playing to Won when all waves / boss conditions are completed.
        /// </summary>
        public bool GameWon()
        {
            if (CurrentState == GameFlowState.Playing)
            {
                CurrentState = GameFlowState.Won;
                return true;
            }
            return false;
        }
    }
}
