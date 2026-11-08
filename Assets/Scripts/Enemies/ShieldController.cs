using System;
using UnityEngine;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Pure C# cyclic timer for Boolean shields.
    /// Manages the 3.0s Shield UP / 1.5s Shield DOWN cycle per AGENTS.md.
    /// Purely unit testable in EditMode without scene objects.
    /// </summary>
    public class ShieldCycleLogic
    {
        public const float DefaultUpDuration = 3.0f;
        public const float DefaultDownDuration = 1.5f;

        public bool IsShieldUp { get; private set; } = true;
        public float Timer { get; private set; }

        public ShieldCycleLogic(bool startsUp = true)
        {
            IsShieldUp = startsUp;
            Timer = 0f;
        }

        /// <summary>
        /// Advances cycle timer. Returns true if shield state flipped (UP <-> DOWN).
        /// </summary>
        public bool AdvanceTime(float deltaTime, float upDuration = DefaultUpDuration, float downDuration = DefaultDownDuration)
        {
            if (deltaTime <= 0f)
                return false;

            Timer += deltaTime;
            float targetDuration = IsShieldUp ? upDuration : downDuration;

            if (Timer >= targetDuration)
            {
                Timer = 0f;
                IsShieldUp = !IsShieldUp;
                return true;
            }

            return false;
        }

        public void ForceState(bool shieldUp)
        {
            IsShieldUp = shieldUp;
            Timer = 0f;
        }
    }

    /// <summary>
    /// Enemy shield controller component.
    /// Toggles between UP (3.0s) and DOWN (1.5s).
    /// Raises OnShieldChanged event.
    /// </summary>
    public class ShieldController : MonoBehaviour
    {
        [Header("Cycle Timers (AGENTS.md)")]
        [SerializeField] private float shieldUpDuration = 3.0f;
        [SerializeField] private float shieldDownDuration = 1.5f;

        private readonly ShieldCycleLogic _logic = new ShieldCycleLogic();

        public bool IsShieldUp => _logic.IsShieldUp;
        public float UpDuration => shieldUpDuration;
        public float DownDuration => shieldDownDuration;

        /// <summary>
        /// Raised when shield state flips: (bool isShieldUp).
        /// </summary>
        public event Action<bool> OnShieldChanged;

        private void Update()
        {
            if (_logic.AdvanceTime(Time.deltaTime, shieldUpDuration, shieldDownDuration))
            {
                OnShieldChanged?.Invoke(_logic.IsShieldUp);
            }
        }

        public void SetShield(bool isUp)
        {
            _logic.ForceState(isUp);
            OnShieldChanged?.Invoke(isUp);
        }
    }
}
