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
            // Accumulate gameplay time for WPM calculation only during active play when enemies are actually on screen
            // Freezes WPM timer when screen is empty between spawns and between waves, preventing unfair WPM decay!
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Playing
                && EnemyShip.ActiveShips != null && EnemyShip.ActiveShips.Count > 0)
            {
                _calculator.AdvanceTime(Time.deltaTime);
                OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
            }
        }

        private void HandleLetterTyped(char c, bool correct)
        {
            _calculator.RegisterLetterTyped(c, correct);

            OnScoreChanged?.Invoke(_calculator.Score);
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
            OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
        }

        private void HandleShipDestroyed(int bonusPoints)
        {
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
            _calculator.Reset();
            OnScoreChanged?.Invoke(_calculator.Score);
            OnComboChanged?.Invoke(_calculator.ComboMultiplier);
            OnStatsChanged?.Invoke(_calculator.WPM, _calculator.AccuracyPercentage);
        }
    }
}
