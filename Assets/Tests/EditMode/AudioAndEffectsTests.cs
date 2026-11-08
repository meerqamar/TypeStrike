using NUnit.Framework;
using UnityEngine;
using TypeStrike.Audio;
using TypeStrike.Effects;
using TypeStrike.Enemies;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class AudioAndEffectsTests
    {
        // ---------------------------------------------------------------------
        // AudioFeedbackMap Tests
        // ---------------------------------------------------------------------

        [Test]
        public void AudioFeedbackMap_GetLetterCue_DistinguishesCorrectAndTypo()
        {
            Assert.AreEqual(SoundCue.LetterCorrect, AudioFeedbackMap.GetLetterCue(true));
            Assert.AreEqual(SoundCue.LetterTypo, AudioFeedbackMap.GetLetterCue(false));
        }

        [TestCase(0, ExpectedResult = SoundCue.None)]
        [TestCase(50, ExpectedResult = SoundCue.None)]
        [TestCase(99, ExpectedResult = SoundCue.None)]
        [TestCase(100, ExpectedResult = SoundCue.ChargeFullHum)]
        public SoundCue AudioFeedbackMap_GetChargeCue_TriggersOnlyAtMaxCharge(int charge)
        {
            return AudioFeedbackMap.GetChargeCue(charge);
        }

        [Test]
        public void AudioFeedbackMap_GetBossPhaseCue_DistinguishesTransitionAndVictory()
        {
            Assert.AreEqual(SoundCue.BossPhaseTransition, AudioFeedbackMap.GetBossPhaseCue((int)BossPhase.Phase2));
            Assert.AreEqual(SoundCue.VictoryFanfare, AudioFeedbackMap.GetBossPhaseCue((int)BossPhase.Defeated));
        }

        // ---------------------------------------------------------------------
        // ScreenShakeLogic Tests
        // ---------------------------------------------------------------------

        [TestCase(0, ExpectedResult = 0f)]
        [TestCase(1, ExpectedResult = 0.15f)]
        [TestCase(2, ExpectedResult = 0.30f)]
        [TestCase(10, ExpectedResult = 0.50f)] // Clamped to 0.5 max
        public float ScreenShakeLogic_CalculateShakeMagnitude_ScalesAndClamps(int damage)
        {
            return ScreenShakeLogic.CalculateShakeMagnitude(damage);
        }

        [Test]
        public void ScreenShakeLogic_IsShakeActive_EvaluatesTimer()
        {
            Assert.IsTrue(ScreenShakeLogic.IsShakeActive(elapsed: 0.1f, duration: 0.25f));
            Assert.IsFalse(ScreenShakeLogic.IsShakeActive(elapsed: 0.25f, duration: 0.25f));
            Assert.IsFalse(ScreenShakeLogic.IsShakeActive(elapsed: 0.3f, duration: 0.25f));
        }

        [Test]
        public void ScreenShakeLogic_CalculateOffset_AppliesMagnitudeToUnitVector()
        {
            Vector3 offset = ScreenShakeLogic.CalculateOffset(magnitude: 0.4f, unitX: 1.0f, unitY: -0.5f);

            Assert.AreEqual(0.4f, offset.x, 0.001f);
            Assert.AreEqual(-0.2f, offset.y, 0.001f);
            Assert.AreEqual(0.0f, offset.z, 0.001f);
        }
    }
}

