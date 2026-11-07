using NUnit.Framework;
using TypeStrike.Core;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class ScoreCalculatorTests
    {
        [Test]
        public void InitialState_DefaultValuesAreCorrect()
        {
            var calc = new ScoreCalculator();

            Assert.AreEqual(0, calc.Score);
            Assert.AreEqual(1, calc.ComboMultiplier);
            Assert.AreEqual(0, calc.CleanWordsStreak);
            Assert.AreEqual(0, calc.CorrectLettersCount);
            Assert.AreEqual(0, calc.TypoCount);
            Assert.AreEqual(100.0f, calc.AccuracyPercentage);
            Assert.AreEqual(0.0f, calc.WPM);
        }

        [Test]
        public void RegisterLetterTyped_Correct_AddsTenTimesComboMultiplier()
        {
            var calc = new ScoreCalculator();

            calc.RegisterLetterTyped('a', correct: true);
            Assert.AreEqual(10, calc.Score);
            Assert.AreEqual(1, calc.CorrectLettersCount);

            calc.RegisterLetterTyped('b', correct: true);
            Assert.AreEqual(20, calc.Score);
            Assert.AreEqual(2, calc.CorrectLettersCount);
        }

        [Test]
        public void AddBonusPoints_AddsPointsDirectlyToScore()
        {
            var calc = new ScoreCalculator();

            calc.AddBonusPoints(50); // Scout bonus
            Assert.AreEqual(50, calc.Score);

            calc.AddBonusPoints(150); // Tank bonus
            Assert.AreEqual(200, calc.Score);

            // Negative points ignored
            calc.AddBonusPoints(-10);
            Assert.AreEqual(200, calc.Score);
        }

        [Test]
        public void CleanWordCompleted_IncreasesStreakAndAdvancesComboEveryFiveWords()
        {
            var calc = new ScoreCalculator();

            // Complete 4 clean words -> combo stays x1
            for (int i = 0; i < 4; i++)
            {
                calc.RegisterLetterTyped('x', correct: true);
                calc.RegisterWordCompleted();
            }
            Assert.AreEqual(4, calc.CleanWordsStreak);
            Assert.AreEqual(1, calc.ComboMultiplier);

            // 5th clean word -> combo becomes x2
            calc.RegisterLetterTyped('x', correct: true);
            calc.RegisterWordCompleted();
            Assert.AreEqual(5, calc.CleanWordsStreak);
            Assert.AreEqual(2, calc.ComboMultiplier);

            // 10th clean word -> combo becomes x3
            for (int i = 0; i < 5; i++)
            {
                calc.RegisterLetterTyped('x', correct: true);
                calc.RegisterWordCompleted();
            }
            Assert.AreEqual(10, calc.CleanWordsStreak);
            Assert.AreEqual(3, calc.ComboMultiplier);
        }

        [Test]
        public void ComboMultiplier_ClampsAtMaxFive()
        {
            var calc = new ScoreCalculator();

            // Complete 25 clean words -> maxes out at x5
            for (int i = 0; i < 25; i++)
            {
                calc.RegisterLetterTyped('x', correct: true);
                calc.RegisterWordCompleted();
            }

            Assert.AreEqual(25, calc.CleanWordsStreak);
            Assert.AreEqual(5, calc.ComboMultiplier);

            // 26th clean word remains clamped at x5
            calc.RegisterLetterTyped('x', correct: true);
            calc.RegisterWordCompleted();
            Assert.AreEqual(26, calc.CleanWordsStreak);
            Assert.AreEqual(5, calc.ComboMultiplier);
        }

        [Test]
        public void RegisterLetterTyped_Typo_ResetsComboToOneAndClearsStreak()
        {
            var calc = new ScoreCalculator();

            // Build streak to 10 (combo x3)
            for (int i = 0; i < 10; i++)
            {
                calc.RegisterLetterTyped('x', correct: true);
                calc.RegisterWordCompleted();
            }
            Assert.AreEqual(3, calc.ComboMultiplier);

            // Type a mistake
            calc.RegisterLetterTyped('z', correct: false);

            Assert.AreEqual(1, calc.ComboMultiplier);
            Assert.AreEqual(0, calc.CleanWordsStreak);
            Assert.AreEqual(1, calc.TypoCount);
        }

        [Test]
        public void WordWithTypo_ThenCompleted_DoesNotIncreaseCleanWordStreak()
        {
            var calc = new ScoreCalculator();

            // Start typing a word, but make a typo
            calc.RegisterLetterTyped('c', correct: true);
            calc.RegisterLetterTyped('x', correct: false); // Typo
            calc.RegisterLetterTyped('t', correct: true);

            // Word completed
            calc.RegisterWordCompleted();

            // Streak must NOT increment because this word had a typo
            Assert.AreEqual(0, calc.CleanWordsStreak);
            Assert.AreEqual(1, calc.ComboMultiplier);

            // Next clean word should increment streak to 1
            calc.RegisterLetterTyped('d', correct: true);
            calc.RegisterLetterTyped('o', correct: true);
            calc.RegisterLetterTyped('g', correct: true);
            calc.RegisterWordCompleted();

            Assert.AreEqual(1, calc.CleanWordsStreak);
            Assert.AreEqual(1, calc.ComboMultiplier);
        }

        [Test]
        public void RegisterShotAbsorbed_DropsComboByOneStep_ClampedAtOne()
        {
            var calc = new ScoreCalculator();

            // Build combo to x3 (streak 10)
            for (int i = 0; i < 10; i++)
            {
                calc.RegisterLetterTyped('x', correct: true);
                calc.RegisterWordCompleted();
            }
            Assert.AreEqual(3, calc.ComboMultiplier);

            // Shield absorbs shot: drops one step to x2
            calc.RegisterShotAbsorbed();
            Assert.AreEqual(2, calc.ComboMultiplier);
            Assert.AreEqual(5, calc.CleanWordsStreak);

            // Another absorbed hit: drops to x1
            calc.RegisterShotAbsorbed();
            Assert.AreEqual(1, calc.ComboMultiplier);
            Assert.AreEqual(0, calc.CleanWordsStreak);

            // Clamped at x1
            calc.RegisterShotAbsorbed();
            Assert.AreEqual(1, calc.ComboMultiplier);
            Assert.AreEqual(0, calc.CleanWordsStreak);
        }

        [Test]
        public void RegisterAllyDestroyed_ResetsComboToOneAndClearsStreak()
        {
            var calc = new ScoreCalculator();

            // Build combo to x2
            for (int i = 0; i < 5; i++)
            {
                calc.RegisterLetterTyped('x', correct: true);
                calc.RegisterWordCompleted();
            }
            Assert.AreEqual(2, calc.ComboMultiplier);

            // Destroying escort pod resets combo
            calc.RegisterAllyDestroyed();
            Assert.AreEqual(1, calc.ComboMultiplier);
            Assert.AreEqual(0, calc.CleanWordsStreak);
        }

        [Test]
        public void Accuracy_CalculatesPercentageCorrectly()
        {
            var calc = new ScoreCalculator();

            // 18 correct, 2 typos = 18/20 = 90%
            for (int i = 0; i < 18; i++)
            {
                calc.RegisterLetterTyped('a', correct: true);
            }
            calc.RegisterLetterTyped('b', correct: false);
            calc.RegisterLetterTyped('c', correct: false);

            Assert.AreEqual(20, calc.TotalLettersTyped);
            Assert.AreEqual(90.0f, calc.AccuracyPercentage, 0.001f);
        }

        [Test]
        public void WPM_CalculatesWordsPerMinuteCorrectly()
        {
            var calc = new ScoreCalculator();

            // 50 characters = 10 words (standard 5 chars / word)
            for (int i = 0; i < 50; i++)
            {
                calc.RegisterLetterTyped('a', correct: true);
            }

            // In 60 seconds -> 10 WPM
            calc.AdvanceTime(60.0f);
            Assert.AreEqual(10.0f, calc.WPM, 0.001f);

            // In another 60 seconds (total 120s) -> 5 WPM
            calc.AdvanceTime(60.0f);
            Assert.AreEqual(5.0f, calc.WPM, 0.001f);
        }
    }
}

