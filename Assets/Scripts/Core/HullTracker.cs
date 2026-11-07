using System;

namespace TypeStrike.Core
{
    /// <summary>
    /// Pure C# tracker for player base hull integrity.
    /// Clamps at 0 and ensures depletion is reported exactly once.
    /// </summary>
    public class HullTracker
    {
        public const int MaxHull = 8;

        public int CurrentHull { get; private set; }

        public bool IsDepleted => CurrentHull <= 0;

        private bool _hasReportedDepletion;

        /// <summary>
        /// Raised whenever Hull value changes: (currentHull).
        /// </summary>
        public event Action<int> OnHullChanged;

        /// <summary>
        /// Raised once when Hull reaches 0.
        /// </summary>
        public event Action OnHullDepleted;

        public HullTracker(int initialHull = MaxHull)
        {
            CurrentHull = Math.Max(0, initialHull);
            _hasReportedDepletion = CurrentHull == 0;
        }

        /// <summary>
        /// Deducts damage from current hull and clamps at 0.
        /// Returns true if this damage caused the hull to deplete to 0 for the first time.
        /// </summary>
        public bool TakeDamage(int damage)
        {
            if (damage <= 0)
                return false;

            int previousHull = CurrentHull;
            CurrentHull = Math.Max(0, CurrentHull - damage);

            if (CurrentHull != previousHull)
            {
                OnHullChanged?.Invoke(CurrentHull);
            }

            if (CurrentHull == 0 && !_hasReportedDepletion)
            {
                _hasReportedDepletion = true;
                OnHullDepleted?.Invoke();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Restores hull to MaxHull (8) and clears the depletion report flag.
        /// </summary>
        public void Reset()
        {
            CurrentHull = MaxHull;
            _hasReportedDepletion = false;
            OnHullChanged?.Invoke(CurrentHull);
        }
    }
}

