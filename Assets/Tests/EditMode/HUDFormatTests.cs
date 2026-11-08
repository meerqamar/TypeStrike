using NUnit.Framework;
using TypeStrike.UI;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class HUDFormatTests
    {
        [Test]
        public void FormatScore_FormatsWithLeadingZeros()
        {
            Assert.AreEqual("SCORE: 00000", HUDController.FormatScore(0));
            Assert.AreEqual("SCORE: 00050", HUDController.FormatScore(50));
            Assert.AreEqual("SCORE: 01250", HUDController.FormatScore(1250));
            Assert.AreEqual("SCORE: 00000", HUDController.FormatScore(-20)); // Clamped at 0
        }

        [Test]
        public void FormatCombo_DisplaysOnlyWhenGreaterThanOne()
        {
            Assert.AreEqual(string.Empty, HUDController.FormatCombo(1), "Base x1 combo should not clutter HUD.");
            Assert.AreEqual(string.Empty, HUDController.FormatCombo(0));
            Assert.AreEqual("COMBO x2", HUDController.FormatCombo(2));
            Assert.AreEqual("COMBO x5", HUDController.FormatCombo(5));
        }

        [Test]
        public void FormatHull_FormatsCurrentOverMax()
        {
            Assert.AreEqual("HULL: 8/8", HUDController.FormatHull(8, 8));
            Assert.AreEqual("HULL: 5/8", HUDController.FormatHull(5, 8));
            Assert.AreEqual("HULL: 0/8", HUDController.FormatHull(0, 8));
            Assert.AreEqual("HULL: 0/8", HUDController.FormatHull(-1, 8)); // Clamped at 0
        }

        [Test]
        public void FormatWave_DisplaysWaveNumber()
        {
            Assert.AreEqual("WAVE 1", HUDController.FormatWave(1));
            Assert.AreEqual("WAVE 2", HUDController.FormatWave(2));
            Assert.AreEqual("WAVE 1", HUDController.FormatWave(0)); // Min 1
        }

        [Test]
        public void FormatStats_RoundsWpmAndAccuracy()
        {
            Assert.AreEqual("WPM: 42 | ACC: 96%", HUDController.FormatStats(42.4f, 95.8f));
            Assert.AreEqual("WPM: 0 | ACC: 100%", HUDController.FormatStats(0f, 100f));
            Assert.AreEqual("WPM: 0 | ACC: 0%", HUDController.FormatStats(-5f, -10f)); // Clamped
        }

        [Test]
        public void FormatCharge_HandlesChargingAndReadyState()
        {
            Assert.AreEqual("CHARGE: 0%", HUDController.FormatCharge(0, false));
            Assert.AreEqual("CHARGE: 50%", HUDController.FormatCharge(50, false));
            Assert.AreEqual("CHARGE: [READY] (SPACE)", HUDController.FormatCharge(100, true));
        }
    }
}

