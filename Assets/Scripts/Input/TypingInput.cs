using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TypeStrike.Core;
using TypeStrike.Enemies;
using TypeStrike.Logic;

namespace TypeStrike.Input
{
    /// <summary>
    /// Core typing input controller. Listens to keyboard input, evaluates enemy eligibility
    /// via RuleEvaluator.Eligible, locks onto the lowest matching ship, advances word progress,
    /// and raises the OnLetterTyped event.
    /// Implements ITypingTarget so commands operate strictly on the interface.
    /// </summary>
    public class TypingInput : MonoBehaviour, ITypingTarget
    {
        /// <summary>
        /// Raised whenever a letter is typed. Parameters: (char letter, bool correct).
        /// IMPORTANT: Any subscriber must unsubscribe in OnDisable to prevent memory leaks
        /// and stale references across scene reloads and Play mode restarts.
        /// </summary>
        public static event Action<char, bool> OnLetterTyped;

        private readonly InputHandler _inputHandler = new InputHandler();

        private TypingSession _session;
        private EnemyShip _lockedShip;

        public EnemyShip LockedShip => _lockedShip;
        public TypingSession CurrentSession => _session;
        public bool HasActiveLock => _lockedShip != null && _lockedShip.IsAlive;

        private void OnEnable()
        {
            if (Keyboard.current != null)
            {
                Keyboard.current.onTextInput += OnTextInputReceived;
            }
        }

        private void OnDisable()
        {
            if (Keyboard.current != null)
            {
                Keyboard.current.onTextInput -= OnTextInputReceived;
            }
        }

        private void Update()
        {
            // F1 toggles the Boolean Protocol Help overlay via ShowHelpCommand (available anytime)
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                _inputHandler.ExecuteCommand(new ShowHelpCommand());
            }

            // In-game commands only execute while in Playing state
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameFlowState.Playing)
            {
                return;
            }

            // Backspace cancels active lock-on via CancelLockCommand (detected in Update, not in onTextInput)
            if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                _inputHandler.ExecuteCommand(new CancelLockCommand(this));
            }

            // Space triggers Charge Burst via ChargeBurstCommand (requires 100% Charge)
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                _inputHandler.ExecuteCommand(new ChargeBurstCommand());
            }
        }

        private void OnTextInputReceived(char c)
        {
            // Only forward alphabetic characters; ignore spaces, Enter, Tab, numbers, and punctuation
            if (!char.IsLetter(c))
                return;

            // Do not process typing or record typos outside active Playing state (e.g. on Welcome screen or Pause)
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameFlowState.Playing)
                return;

            _inputHandler.ExecuteCommand(new TypeLetterCommand(this, c));
        }

        /// <summary>
        /// ITypingTarget implementation for letter typing.
        /// </summary>
        public void HandleLetter(char c)
        {
            char inputChar = char.ToLowerInvariant(c);

            // Phase 1: Not currently locked on any ship
            if (!HasActiveLock)
            {
                EnemyShip candidate = FindLowestEligibleShip(inputChar);

                if (candidate != null)
                {
                    // Order: session.Reset(ship.Word) -> session.TypeLetter(c) -> ship.OnLocked() -> OnLetterTyped -> OnLetterMatched
                    if (_session == null)
                    {
                        _session = new TypingSession(candidate.Word);
                    }
                    else
                    {
                        _session.Reset(candidate.Word);
                    }

                    var result = _session.TypeLetter(c);
                    candidate.OnLocked();
                    _lockedShip = candidate;

                    OnLetterTyped?.Invoke(c, true);
                    _lockedShip.OnLetterMatched(_session.TypedCount);

                    if (result == TypingResult.Completed)
                    {
                        var finishedShip = _lockedShip;
                        _lockedShip = null;
                        finishedShip.OnWordCompleted();
                    }
                }
                else
                {
                    // Untargeted typo when no matching ship is found on screen
                    OnLetterTyped?.Invoke(c, false);
                }
                return;
            }

            // Phase 2: Actively locked on a ship
            if (!_lockedShip.IsAlive)
            {
                HandleCancel();
                return;
            }

            var typingResult = _session.TypeLetter(c);

            switch (typingResult)
            {
                case TypingResult.Correct:
                    OnLetterTyped?.Invoke(c, true);
                    _lockedShip.OnLetterMatched(_session.TypedCount);
                    break;

                case TypingResult.Typo:
                    OnLetterTyped?.Invoke(c, false);
                    break;

                case TypingResult.Completed:
                    OnLetterTyped?.Invoke(c, true);
                    _lockedShip.OnLetterMatched(_session.TypedCount);
                    var completedShip = _lockedShip;
                    _lockedShip = null;
                    completedShip.OnWordCompleted();
                    break;
            }
        }

        /// <summary>
        /// ITypingTarget implementation for cancelling lock-on.
        /// </summary>
        public void HandleCancel()
        {
            if (_lockedShip == null)
                return;

            _session?.Cancel();
            _lockedShip.OnLetterMatched(0);
            _lockedShip.OnUnlocked();
            _lockedShip = null;

            // -10 Charge penalty on manual cancel per AGENTS.md
            TypeStrike.Player.ChargeMeter.Instance?.OnLockCancelled();
        }

        /// <summary>
        /// Finds the lowest alive and on-screen enemy ship whose first letter matches inputChar.
        /// Evaluates eligibility using RuleEvaluator.Eligible.
        /// </summary>
        private EnemyShip FindLowestEligibleShip(char firstLetter)
        {
            EnemyShip lowestShip = null;
            float lowestY = float.MaxValue;
            var ships = EnemyShip.ActiveShips;

            for (int i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship == null)
                    continue;

                bool matchesFirst = ship.FirstLetter == firstLetter;
                bool isEligible = RuleEvaluator.Eligible(ship.IsAlive, ship.IsOnScreen, matchesFirst);

                if (isEligible)
                {
                    float y = ship.transform.position.y;
                    if (y < lowestY)
                    {
                        lowestY = y;
                        lowestShip = ship;
                    }
                }
            }

            return lowestShip;
        }
    }
}
