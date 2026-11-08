using System;
using TMPro;
using UnityEngine;
using TypeStrike.Core;
using TypeStrike.Waves;

namespace TypeStrike.UI
{
    /// <summary>
    /// Event-driven Heads-Up Display (HUD) controller.
    /// Strictly adheres to AGENTS.md: updates exclusively via C# events,
    /// avoiding per-frame Update polling and allocations.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("UI Text Elements (TextMeshPro)")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text hullText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text chargeText;

        #region Pure Formatting Helpers (Testable without scene objects)

        public static string FormatScore(int score) =>
            $"SCORE: {Math.Max(0, score):D5}";

        public static string FormatCombo(int combo) =>
            combo > 1 ? $"COMBO x{combo}" : string.Empty;

        public static string FormatHull(int current, int max) =>
            $"HULL: {Math.Max(0, current)}/{max}";

        public static string FormatWave(int waveNumber) =>
            $"WAVE {Math.Max(1, waveNumber)}";

        public static string FormatStats(float wpm, float accuracy) =>
            $"WPM: {Mathf.RoundToInt(Math.Max(0, wpm))} | ACC: {Mathf.RoundToInt(Mathf.Clamp(accuracy, 0f, 100f))}%";

        public static string FormatCharge(int charge, bool isCharged) =>
            isCharged ? "CHARGE: [READY] (SPACE)" : $"CHARGE: {Mathf.Clamp(charge, 0, 100)}%";

        #endregion

        private void OnEnable()
        {
            // Subscribe to game loop and metric events
            ScoreTracker.OnScoreChanged += HandleScoreChanged;
            ScoreTracker.OnComboChanged += HandleComboChanged;
            ScoreTracker.OnStatsChanged += HandleStatsChanged;
            GameManager.OnHullChanged += HandleHullChanged;
            WaveDirector.OnWaveStarted += HandleWaveStarted;
        }

        private void OnDisable()
        {
            // Always unsubscribe in OnDisable to prevent dangling references across scene loads
            ScoreTracker.OnScoreChanged -= HandleScoreChanged;
            ScoreTracker.OnComboChanged -= HandleComboChanged;
            ScoreTracker.OnStatsChanged -= HandleStatsChanged;
            GameManager.OnHullChanged -= HandleHullChanged;
            WaveDirector.OnWaveStarted -= HandleWaveStarted;
        }

        private void Start()
        {
            // Initialize display on startup
            int initialScore = ScoreTracker.Instance != null ? ScoreTracker.Instance.Score : 0;
            int initialCombo = ScoreTracker.Instance != null ? ScoreTracker.Instance.ComboMultiplier : 1;
            int initialHull = GameManager.Instance != null ? GameManager.Instance.CurrentHull : 8;
            int initialWave = WaveDirector.Instance != null && WaveDirector.Instance.CurrentWave != null
                ? WaveDirector.Instance.CurrentWave.WaveNumber
                : 1;

            HandleScoreChanged(initialScore);
            HandleComboChanged(initialCombo);
            HandleHullChanged(initialHull);
            HandleWaveStarted(initialWave);
            HandleStatsChanged(0f, 100f);
            HandleChargeChanged(0, false);
        }

        private void HandleScoreChanged(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = FormatScore(score);
            }
        }

        private void HandleComboChanged(int combo)
        {
            if (comboText != null)
            {
                comboText.text = FormatCombo(combo);
            }
        }

        private void HandleHullChanged(int currentHull)
        {
            int maxHull = GameManager.Instance != null ? GameManager.Instance.MaxHull : 8;
            if (hullText != null)
            {
                hullText.text = FormatHull(currentHull, maxHull);
            }
        }

        private void HandleWaveStarted(int waveNumber)
        {
            if (waveText != null)
            {
                waveText.text = FormatWave(waveNumber);
            }
        }

        private void HandleStatsChanged(float wpm, float accuracy)
        {
            if (statsText != null)
            {
                statsText.text = FormatStats(wpm, accuracy);
            }
        }

        /// <summary>
        /// Updates the charge meter text placeholder (ready for Sprint 3 ChargeMeter).
        /// </summary>
        public void HandleChargeChanged(int charge, bool isCharged)
        {
            if (chargeText != null)
            {
                chargeText.text = FormatCharge(charge, isCharged);
            }
        }
    }
}
