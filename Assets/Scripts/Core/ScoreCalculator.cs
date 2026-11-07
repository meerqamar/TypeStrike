using System;

namespace TypeStrike.Core
{
    /// <summary>
    /// Pure C# calculator for player score, combo multiplier (x1..x5),
    /// clean word streak, typing accuracy, and Words Per Minute (WPM).
    /// Contains zero UnityEngine dependencies so it can be 100% unit tested in EditMode.
    /// Acts as the single source of truth for all typing metrics.
    /// </summary>
    public class ScoreCalculator
    {
        public const int BaseLetterScore = 10;
        public const int MaxComboMultiplier = 5;
        public const int CleanWordsPerComboStep = 5;

        public int Score { get; private set; }
        public int ComboMultiplier { get; private set; } = 1;
        public int CleanWordsStreak { get; private set; }

        public int CorrectLettersCount { get; private set; }
        public int TypoCount { get; private set; }
        public int TotalLettersTyped => CorrectLettersCount + TypoCount;

        public float AccuracyPercentage =>
            TotalLettersTyped == 0 ? 100.0f : ((float)CorrectLettersCount / TotalLettersTyped) * 100.0f;

        public float ElapsedTimeSeconds { get; private set; }

        public float WPM =>
            ElapsedTimeSeconds > 0.0f
                ? ((CorrectLettersCount / 5.0f) / (ElapsedTimeSeconds / 60.0f))
                : 0.0f;

        // Tracks whether the word currently being typed incurred any typos
        private bool _currentWordHadTypo;

        public ScoreCalculator()
        {
            Reset();
        }

        /// <summary>
        /// Registers each letter keystroke.
        /// Correct letters award 10 points * current combo multiplier.
        /// Typos reset combo to x1, clear clean word streak, and flag the word as tainted.
        /// </summary>
        public void RegisterLetterTyped(char letter, bool correct)
        {
            if (correct)
            {
                CorrectLettersCount++;
                Score += BaseLetterScore * ComboMultiplier;
            }
            else
            {
                TypoCount++;
                _currentWordHadTypo = true;
                ComboMultiplier = 1;
                CleanWordsStreak = 0;
            }
        }

        /// <summary>
        /// Called when an enemy ship's word is completed.
        /// Increases clean word streak and combo only if the word had zero typos.
        /// </summary>
        public void RegisterWordCompleted()
        {
            if (!_currentWordHadTypo)
            {
                CleanWordsStreak++;
                ComboMultiplier = Math.Min(MaxComboMultiplier, 1 + (CleanWordsStreak / CleanWordsPerComboStep));
            }

            // Reset typo flag for the next word session
            _currentWordHadTypo = false;
        }

        /// <summary>
        /// Rule: Absorbed hit drops combo multiplier by one step (min x1).
        /// Realigns clean word streak to the floor of the new multiplier.
        /// </summary>
        public void RegisterShotAbsorbed()
        {
            ComboMultiplier = Math.Max(1, ComboMultiplier - 1);
            CleanWordsStreak = (ComboMultiplier - 1) * CleanWordsPerComboStep;
        }

        /// <summary>
        /// Rule: Destroying an escort pod resets combo multiplier to x1 and clears streak.
        /// </summary>
        public void RegisterAllyDestroyed()
        {
            ComboMultiplier = 1;
            CleanWordsStreak = 0;
        }

        /// <summary>
        /// Adds fixed bonus points directly to score (Scout 50, Raider 60, Cruiser 100, Tank 150, WaveClear 100).
        /// </summary>
        public void AddBonusPoints(int points)
        {
            if (points > 0)
            {
                Score += points;
            }
        }

        /// <summary>
        /// Advances gameplay elapsed time for WPM calculation.
        /// </summary>
        public void AdvanceTime(float deltaTime)
        {
            if (deltaTime > 0.0f)
            {
                ElapsedTimeSeconds += deltaTime;
            }
        }

        /// <summary>
        /// Resets all score, combo, streak, counts, and timing metrics to initial defaults.
        /// </summary>
        public void Reset()
        {
            Score = 0;
            ComboMultiplier = 1;
            CleanWordsStreak = 0;
            CorrectLettersCount = 0;
            TypoCount = 0;
            ElapsedTimeSeconds = 0.0f;
            _currentWordHadTypo = false;
        }
    }
}

