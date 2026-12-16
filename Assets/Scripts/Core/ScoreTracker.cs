using System;
using UnityEngine;
using TypeStrike.Input;
using TypeStrike.Enemies;

namespace TypeStrike.Core
{
    /// <summary>
    /// MonoBehaviour component that adapts game events to ScoreCalculator.
    /// Acts as a thin bridge: contains no duplicated letter/streak counting logic.
    /// Forwards TypingInput and EnemyShip events directly to ScoreCalculator.
    /// Exposes events for HUDController to observe.
    /// </summary>
    public class ScoreTracker : MonoBehaviour
    {
        public static ScoreTracker Instance { get; private set; }

        private readonly ScoreCalculator _calculator = new ScoreCalculator();

        // Active typing burst window: WPM clock only ticks while player is actively typing a word,
        // pausing immediately after word completion or > 1.2s idle so spawn gaps never drag down WPM.
        private const float ActiveTypingWindowSeconds = 1.2f;
        private const float FirstKeystrokeFloorSeconds = 0.15f;
        private float _activeTypingTimer;

        // Exposed metrics
        public int Score => _calculator.Score;
        public int ComboMultiplier => _calculator.ComboMultiplier;
        public int CleanWordsStreak => _calculator.CleanWordsStreak;
        public float Accuracy => _calculator.AccuracyPercentage;
        public float WPM => _calculator.WPM;
        public int CorrectLettersCount => _calculator.CorrectLettersCount;
        public int TypoCount => _calculator.TypoCount;

        // Events for UI/HUD observation
        public static event Action<int> OnScoreChanged;
        public static event Action<int> OnComboChanged;
        public static event Action<float, float> OnStatsChanged; // (wpm, accuracy)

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
            // Subscribe to static game events per AGENTS.md
            TypingInput.OnLetterTyped += HandleLetterTyped;
            EnemyShip.OnShipDestroyed += HandleShipDestroyed;
            GameManager.OnGameOver += HandleGameOver;
            ShieldedCruiser.OnShotAbsorbed += HandleShotAbsorbed;
            EscortPod.OnAllyDestroyed += HandleAllyDestroyed;
            EscortPod.OnPodDocked += HandlePodDocked;
            OvermindBoss.OnBossPhaseChanged += HandleBossPhaseChanged;
        }

        private void OnDisable()
        {
            // Always unsubscribe from static events in OnDisable
            TypingInput.OnLetterTyped -= HandleLetterTyped;
            EnemyShip.OnShipDestroyed -= HandleShipDestroyed;
            GameManager.OnGameOver -= HandleGameOver;
            ShieldedCruiser.OnShotAbsorbed -= HandleShotAbsorbed;
            EscortPod.OnAllyDestroyed -= HandleAllyDestroyed;
            EscortPod.OnPodDocked -= HandlePodDocked;
            OvermindBoss.OnBossPhaseChanged -= HandleBossPhaseChanged;
        }

        private void Update()
        {
            // Advance WPM clock ONLY while the player is actively typing a word.
            // Pauses automatically between words, between spawns, and while green Escort Pods drift by.
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Playing
                && _activeTypingTimer > 0f)
            {
                float dt = Time.deltaTime;
                _activeTypingTimer = Mathf.Max(0f, _activeTypingTimer - dt);
                _calculator.AdvanceTime(dt);
                OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
            }
        }

        private void HandleLetterTyped(char c, bool correct)
        {
            // Seed a tiny time floor on the very first keystroke so WPM starts smoothly instead of spiking
            if (_calculator.ElapsedTimeSeconds <= 0f)
            {
                _calculator.AdvanceTime(FirstKeystrokeFloorSeconds);
            }
            _activeTypingTimer = ActiveTypingWindowSeconds;

            _calculator.RegisterLetterTyped(c, correct);

            OnScoreChanged?.Invoke(_calculator.Score);
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
            OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
        }

        private void HandleShipDestroyed(int bonusPoints)
        {
            // Pause WPM clock immediately once the word/ship is finished so waiting for the next target doesn't penalize WPM
            _activeTypingTimer = 0f;

            // When an enemy is destroyed, its word was completed and kill bonus is awarded
            _calculator.RegisterWordCompleted();
            _calculator.AddBonusPoints(bonusPoints);

            OnScoreChanged?.Invoke(_calculator.Score);
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
        }

        private void HandleGameOver()
        {
            // Broadcast final stats
            OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
        }

        private void HandleShotAbsorbed()
        {
            _calculator.RegisterShotAbsorbed();
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
        }

        private void HandleAllyDestroyed()
        {
            _calculator.RegisterAllyDestroyed();
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
        }

        private void HandlePodDocked()
        {
            AddBonusPoints(EscortPod.DockBonusPoints);
        }

        private void HandleBossPhaseChanged(int phase)
        {
            AddBonusPoints(BossLogic.PhaseScoreBonus);
        }

        /// <summary>
        /// Adds fixed bonus points directly to the score and notifies observers.
        /// </summary>
        public void AddBonusPoints(int points)
        {
            _calculator.AddBonusPoints(points);
            OnScoreChanged?.Invoke(_calculator.Score);
        }

        /// <summary>
        /// Resets the tracker for a new game run.
        /// </summary>
        public void ResetScore()
        {
            _activeTypingTimer = 0f;
            _calculator.Reset();
            OnScoreChanged?.Invoke(_calculator.Score);
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
            OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
        }
    }
}
