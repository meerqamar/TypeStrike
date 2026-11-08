using System;
using UnityEngine;
using TypeStrike.Input;
using TypeStrike.Enemies;

namespace TypeStrike.Player
{
    /// <summary>
    /// Pure C# arithmetic for player charge meter.
    /// Clamped strictly between 0 and 100.
    /// Supports EditMode unit testing with zero UnityEngine types.
    /// </summary>
    public class ChargeLogic
    {
        public const int MaxCharge = 100;
        public const int MinCharge = 0;

        public const int CleanWordBonus = 10;
        public const int TypoPenalty = 20;
        public const int CancelPenalty = 10;
        public const int PodDockBonus = 30;

        public int CurrentCharge { get; private set; }

        /// <summary>
        /// Boolean condition C: True if Charge is at 100%.
        /// Used in Rule 1: Vulnerable(S, C) = !S || C.
        /// </summary>
        public bool IsCharged => CurrentCharge >= MaxCharge;

        public ChargeLogic(int initialCharge = MinCharge)
        {
            CurrentCharge = Math.Clamp(initialCharge, MinCharge, MaxCharge);
        }

        public void AddCleanWord() => ModifyCharge(CleanWordBonus);
        public void RegisterTypo() => ModifyCharge(-TypoPenalty);
        public void RegisterCancel() => ModifyCharge(-CancelPenalty);
        public void RegisterPodDock() => ModifyCharge(PodDockBonus);

        public void ModifyCharge(int delta)
        {
            CurrentCharge = Math.Clamp(CurrentCharge + delta, MinCharge, MaxCharge);
        }

        public void ConsumeChargeBurst()
        {
            CurrentCharge = 0;
        }

        public void Reset()
        {
            CurrentCharge = 0;
        }
    }

    /// <summary>
    /// Runtime component tracking player ship charge (0..100).
    /// Raises OnChargeChanged event per AGENTS.md.
    /// </summary>
    public class ChargeMeter : MonoBehaviour
    {
        public static ChargeMeter Instance { get; private set; }

        private readonly ChargeLogic _logic = new ChargeLogic();

        public int CurrentCharge => _logic.CurrentCharge;
        public bool IsCharged => _logic.IsCharged;

        /// <summary>
        /// Global event raised when charge level changes: (currentCharge).
        /// </summary>
        public static event Action<int> OnChargeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            TypingInput.OnLetterTyped += HandleLetterTyped;
            EnemyShip.OnShipDestroyed += HandleShipDestroyed;
            EscortPod.OnPodDocked += OnPodDocked;
        }

        private void OnDisable()
        {
            TypingInput.OnLetterTyped -= HandleLetterTyped;
            EnemyShip.OnShipDestroyed -= HandleShipDestroyed;
            EscortPod.OnPodDocked -= OnPodDocked;
        }

        private void HandleShipDestroyed(int points)
        {
            // +10 charge per completed enemy word per AGENTS.md
            OnCleanWordCompleted();
        }

        private void HandleLetterTyped(char c, bool correct)
        {
            if (!correct)
            {
                // -20 charge per typo per AGENTS.md
                _logic.RegisterTypo();
                OnChargeChanged?.Invoke(CurrentCharge);
            }
        }

        /// <summary>
        /// Called when an enemy ship's word is completed with zero typos. (+10 Charge).
        /// </summary>
        public void OnCleanWordCompleted()
        {
            _logic.AddCleanWord();
            OnChargeChanged?.Invoke(CurrentCharge);
        }

        /// <summary>
        /// Called when player cancels lock via Backspace. (-10 Charge).
        /// </summary>
        public void OnLockCancelled()
        {
            _logic.RegisterCancel();
            OnChargeChanged?.Invoke(CurrentCharge);
        }

        /// <summary>
        /// Called when an escort pod safely docks at base. (+30 Charge).
        /// </summary>
        public void OnPodDocked()
        {
            _logic.RegisterPodDock();
            OnChargeChanged?.Invoke(CurrentCharge);
        }

        /// <summary>
        /// Consumes full charge for a Charge Burst.
        /// </summary>
        public void ConsumeCharge()
        {
            _logic.ConsumeChargeBurst();
            OnChargeChanged?.Invoke(CurrentCharge);
        }
    }
}
