using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TypeStrike.Enemies;
using TypeStrike.Waves;

namespace TypeStrike.Core
{
    /// <summary>
    /// Central runtime singleton that coordinates the game flow, base hull integrity,
    /// and high-level game states.
    /// Acts as a thin wrapper: state transition logic lives in GameFlowStateMachine,
    /// and hull arithmetic lives in HullTracker.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Configuration")]
        [Tooltip("Duration of the wave break in seconds before the next wave begins.")]
        [SerializeField] private float waveBreakDuration = 4.0f;

        // Pure C# controllers
        private readonly HullTracker _hullTracker = new HullTracker();
        private GameFlowStateMachine _stateMachine;

        // State instances holding Enter/Exit lifecycle hooks
        private readonly IGameState _menuState = new MenuState();
        private readonly IGameState _playingState = new PlayingState();
        private readonly IGameState _waveBreakState = new WaveBreakState();
        private readonly IGameState _pausedState = new PausedState();
        private readonly IGameState _wonState = new WonState();
        private readonly IGameState _gameOverState = new GameOverState();

        private IGameState _currentStateObj;
        private float _waveBreakTimer;

        // Global events per AGENTS.md
        public static event Action OnGameOver;
        public static event Action OnGameWon;
        public static event Action<int> OnHullChanged;

        public GameFlowState CurrentState => _stateMachine != null ? _stateMachine.CurrentState : GameFlowState.Menu;
        public int CurrentHull => _hullTracker.CurrentHull;
        public int MaxHull => HullTracker.MaxHull;
        public bool IsDepleted => _hullTracker.IsDepleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _stateMachine = new GameFlowStateMachine(_hullTracker, GameFlowState.Menu);
            _currentStateObj = _menuState;
            _currentStateObj.Enter();
        }

        private void OnEnable()
        {
            // CRITICAL: Subscribers to static events must unsubscribe in OnDisable to prevent
            // memory leaks and dangling handlers across scene loads.
            EnemyShip.OnReachedBase += OnEnemyReachedBase;
            _hullTracker.OnHullChanged += HandleHullChanged;
            EscortPod.OnAllyDestroyed += HandleAllyDestroyed;
        }

        private void OnDisable()
        {
            // Always unsubscribe from static events in OnDisable
            EnemyShip.OnReachedBase -= OnEnemyReachedBase;
            _hullTracker.OnHullChanged -= HandleHullChanged;
            EscortPod.OnAllyDestroyed -= HandleAllyDestroyed;

            // Safeguard: Ensure Time.timeScale is restored if object is disabled while paused
            if (_stateMachine != null && _stateMachine.CurrentState == GameFlowState.Paused)
            {
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            // Game begins in Menu state; ScreenController displays the Welcome Screen.
            // StartGame() is called when the player presses Enter or Space to launch the mission.
        }

        private void Update()
        {
            // Esc toggles Pause / Resume per AGENTS.md special keys
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (CurrentState == GameFlowState.Playing)
                {
                    PauseGame();
                }
                else if (CurrentState == GameFlowState.Paused)
                {
                    ResumeGame();
                }
            }

            // Manage 4-second wave break countdown
            if (CurrentState == GameFlowState.WaveBreak)
            {
                _waveBreakTimer += Time.deltaTime;
                if (_waveBreakTimer >= waveBreakDuration)
                {
                    _waveBreakTimer = 0f;
                    FinishBreak();
                }
            }
        }

        /// <summary>
        /// Handles base line breaches from enemy ships.
        /// </summary>
        private void OnEnemyReachedBase(int damage)
        {
            bool lethal = _hullTracker.TakeDamage(damage);
            Debug.Log($"[GameManager] Base Breach! Hull: {CurrentHull}/{MaxHull}");
            if (lethal)
            {
                HandleHullDepleted();
            }
        }

        /// <summary>
        /// Handles friendly fire penalties when player destroys an EscortPod (Rule 3).
        /// </summary>
        private void HandleAllyDestroyed()
        {
            bool lethal = _hullTracker.TakeDamage(1);
            Debug.Log($"[GameManager] Ally Destroyed! Friendly fire penalty: -1 Hull. Current Hull: {CurrentHull}/{MaxHull}");
            if (lethal)
            {
                HandleHullDepleted();
            }
        }

        private void HandleHullChanged(int newHull)
        {
            OnHullChanged?.Invoke(newHull);
        }

        /// <summary>
        /// Starts the game run from the Menu.
        /// </summary>
        public bool StartGame()
        {
            var prevState = CurrentState;
            if (_stateMachine.StartGame())
            {
                TransitionTo(prevState, CurrentState);
                Debug.Log("[GameManager] Game Started -> Playing");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Pauses the game, freezing simulation time.
        /// </summary>
        public bool PauseGame()
        {
            var prevState = CurrentState;
            if (_stateMachine.Pause())
            {
                TransitionTo(prevState, CurrentState);
                Debug.Log("[GameManager] Paused (Time.timeScale = 0)");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Resumes gameplay from the Paused state.
        /// </summary>
        public bool ResumeGame()
        {
            var prevState = CurrentState;
            if (_stateMachine.Resume())
            {
                TransitionTo(prevState, CurrentState);
                Debug.Log("[GameManager] Resumed (Time.timeScale = 1)");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Called when an active wave is cleared.
        /// </summary>
        public bool OnWaveCleared(bool wavesRemain)
        {
            var prevState = CurrentState;
            if (_stateMachine.WaveCleared(wavesRemain))
            {
                _waveBreakTimer = 0f;
                TransitionTo(prevState, CurrentState);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Concludes the wave break timer and starts the next wave.
        /// </summary>
        public bool FinishBreak()
        {
            var prevState = CurrentState;
            if (_stateMachine.BreakFinished())
            {
                TransitionTo(prevState, CurrentState);

                // Automatically kick off the next wave in WaveDirector
                if (WaveDirector.Instance != null)
                {
                    WaveDirector.Instance.StartWave(WaveDirector.Instance.CurrentWaveIndex);
                }

                return true;
            }
            return false;
        }

        /// <summary>
        /// Called when hull is fully depleted to transition to GameOver.
        /// </summary>
        public bool HandleHullDepleted()
        {
            var prevState = CurrentState;
            if (_stateMachine.HullDepleted())
            {
                TransitionTo(prevState, CurrentState);
                Debug.Log("[GameManager] GAME OVER! Hull depleted.");
                OnGameOver?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Called when the OvermindBoss is defeated to transition to Won.
        /// </summary>
        public bool HandleGameWon()
        {
            var prevState = CurrentState;
            if (_stateMachine.GameWon())
            {
                TransitionTo(prevState, CurrentState);
                Debug.Log("[GameManager] VICTORY! Boss defeated -> Won");
                OnGameWon?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Arcade retry / play again. Resets hull to 8 and transitions directly to Playing.
        /// </summary>
        public bool RestartGame()
        {
            var prevState = CurrentState;
            if (_stateMachine.Restart())
            {
                TransitionTo(prevState, CurrentState);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Manages state transitions, invoking Exit/Enter hooks and controlling Time.timeScale.
        /// </summary>
        private void TransitionTo(GameFlowState fromState, GameFlowState toState)
        {
            if (fromState == toState)
                return;

            // Leaving Paused state (via Resume or HullDepleted -> GameOver): restore simulation time
            if (fromState == GameFlowState.Paused)
            {
                Time.timeScale = 1f;
            }

            // Leaving WaveBreak state: reset timer so stale break time never carries over
            if (fromState == GameFlowState.WaveBreak)
            {
                _waveBreakTimer = 0f;
            }

            _currentStateObj?.Exit();
            _currentStateObj = GetStateObject(toState);

            // Entering Paused state: halt simulation time
            if (toState == GameFlowState.Paused)
            {
                Time.timeScale = 0f;
            }

            _currentStateObj?.Enter();
        }

        private IGameState GetStateObject(GameFlowState state)
        {
            switch (state)
            {
                case GameFlowState.Menu: return _menuState;
                case GameFlowState.Playing: return _playingState;
                case GameFlowState.WaveBreak: return _waveBreakState;
                case GameFlowState.Paused: return _pausedState;
                case GameFlowState.Won: return _wonState;
                case GameFlowState.GameOver: return _gameOverState;
                default: return _menuState;
            }
        }
    }
}
