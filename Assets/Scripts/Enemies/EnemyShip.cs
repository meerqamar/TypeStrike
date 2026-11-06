using System.Collections.Generic;
using UnityEngine;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Abstract base class for all enemy ships descending toward the player base.
    /// Maintains a static registry of active ships for zero-allocation targeting queries.
    /// </summary>
    public abstract class EnemyShip : MonoBehaviour
    {
        private static readonly List<EnemyShip> s_activeShips = new List<EnemyShip>();
        public static IReadOnlyList<EnemyShip> ActiveShips => s_activeShips;

        public abstract string Word { get; }
        public abstract bool IsAlive { get; }
        public abstract bool IsOnScreen { get; }

        /// <summary>
        /// Derived from the first letter of Word in lowercase. Returns '\0' if Word is empty.
        /// </summary>
        public char FirstLetter =>
            string.IsNullOrEmpty(Word) ? '\0' : char.ToLowerInvariant(Word[0]);

        protected virtual void OnEnable()
        {
            if (!s_activeShips.Contains(this))
            {
                s_activeShips.Add(this);
            }
        }

        protected virtual void OnDisable()
        {
            s_activeShips.Remove(this);
        }

        protected virtual void OnDestroy()
        {
            s_activeShips.Remove(this);
        }

        /// <summary>
        /// Clears the static registry. Helpful for EditMode test isolation.
        /// </summary>
        public static void ClearRegistry()
        {
            s_activeShips.Clear();
        }

        public abstract void OnLocked();
        public abstract void OnUnlocked();
        public abstract void OnLetterMatched(int typedCount);
        public abstract void OnWordCompleted();
    }
}
