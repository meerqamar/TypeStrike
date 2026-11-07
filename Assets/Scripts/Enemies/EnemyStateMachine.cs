namespace TypeStrike.Enemies
{
    /// <summary>
    /// Lifecycle states for enemy ships.
    /// </summary>
    public enum EnemyState
    {
        Spawning,
        Descending,
        Locked,
        Dying,
        ReachedBase
    }

    /// <summary>
    /// Plain C# state machine governing enemy ship lifecycle transitions.
    /// Pure logic ensures fast, isolated, deterministic EditMode unit testing.
    /// </summary>
    public class EnemyStateMachine
    {
        public EnemyState CurrentState { get; private set; } = EnemyState.Spawning;

        public bool IsAlive =>
            CurrentState != EnemyState.Dying && CurrentState != EnemyState.ReachedBase;

        public bool CanMove =>
            CurrentState == EnemyState.Descending || CurrentState == EnemyState.Locked;

        public EnemyStateMachine(EnemyState initialState = EnemyState.Spawning)
        {
            CurrentState = initialState;
        }

        /// <summary>
        /// Transitions to Descending after spawn delay.
        /// Valid from Spawning or Locked. Ignored if already Dying or ReachedBase.
        /// </summary>
        public bool StartDescent()
        {
            if (!IsAlive)
                return false;

            CurrentState = EnemyState.Descending;
            return true;
        }

        /// <summary>
        /// Locks onto the ship. Valid only from Descending.
        /// Ships in Spawning cannot be locked. Ignored if Dying or ReachedBase.
        /// </summary>
        public bool Lock()
        {
            if (CurrentState != EnemyState.Descending)
                return false;

            CurrentState = EnemyState.Locked;
            return true;
        }

        /// <summary>
        /// Unlocks the ship, returning it to Descending.
        /// Valid only from Locked. Ignored from Spawning, Descending, Dying, or ReachedBase.
        /// </summary>
        public bool Unlock()
        {
            if (CurrentState != EnemyState.Locked)
                return false;

            CurrentState = EnemyState.Descending;
            return true;
        }

        /// <summary>
        /// Transitions to Dying on word completion or burst destruction.
        /// Terminal state: once Dying or ReachedBase, ignores all triggers.
        /// </summary>
        public bool Die()
        {
            if (!IsAlive)
                return false;

            CurrentState = EnemyState.Dying;
            return true;
        }

        /// <summary>
        /// Transitions to ReachedBase when crossing the defensive base line.
        /// Terminal state: once Dying or ReachedBase, ignores all triggers.
        /// </summary>
        public bool ReachBase()
        {
            if (!IsAlive)
                return false;

            CurrentState = EnemyState.ReachedBase;
            return true;
        }
    }
}
