using NUnit.Framework;
using TypeStrike.Enemies;
using TypeStrike.UI;

namespace TypeStrike.Tests
{
    public class EnemyShipTests
    {
        [Test]
        public void Scout_HasCorrectBaseDamageAndScoreValue()
        {
            Assert.AreEqual(1, Scout.DefaultBaseDamage, "Scout base damage must be 1.");
            Assert.AreEqual(50, Scout.DefaultScoreValue, "Scout score bonus must be 50.");
        }

        [Test]
        public void Raider_HasCorrectBaseDamageAndScoreValue()
        {
            Assert.AreEqual(1, Raider.DefaultBaseDamage, "Raider base damage must be 1.");
            Assert.AreEqual(60, Raider.DefaultScoreValue, "Raider score bonus must be 60.");
        }

        [Test]
        public void Tank_HasCorrectBaseDamageAndScoreValue()
        {
            Assert.AreEqual(2, Tank.DefaultBaseDamage, "Tank base damage must be 2.");
            Assert.AreEqual(150, Tank.DefaultScoreValue, "Tank score bonus must be 150.");
        }

        [TestCase("Laser", 'l')]
        [TestCase("RADAR", 'r')]
        [TestCase("a", 'a')]
        [TestCase("", '\0')]
        [TestCase(null, '\0')]
        public void EnemyShip_DeriveFirstLetter_CalculatesCorrectly(string word, char expected)
        {
            char first = EnemyShip.DeriveFirstLetter(word);
            Assert.AreEqual(expected, first);
        }

        [Test]
        public void WordDisplay_BuildProgressMarkup_FormatsRichTextCorrectly()
        {
            string markup = WordDisplay.BuildProgressMarkup("scout", 2, "00FF00", "FFFFFF");

            Assert.AreEqual("<color=#00FF00>sc</color><color=#FFFFFF>out</color>", markup);
        }

        [Test]
        public void WordDisplay_BuildProgressMarkup_EmptyWord_ReturnsEmptyString()
        {
            string markupNull = WordDisplay.BuildProgressMarkup(null, 0, "00FF00", "FFFFFF");
            string markupEmpty = WordDisplay.BuildProgressMarkup(string.Empty, 0, "00FF00", "FFFFFF");

            Assert.AreEqual(string.Empty, markupNull);
            Assert.AreEqual(string.Empty, markupEmpty);
        }

        [Test]
        public void WordDisplay_BuildProgressMarkup_ZeroOrFullProgress_ClampsCorrectly()
        {
            string zeroMarkup = WordDisplay.BuildProgressMarkup("ace", 0, "00FF00", "FFFFFF");
            Assert.AreEqual("<color=#00FF00></color><color=#FFFFFF>ace</color>", zeroMarkup);

            string fullMarkup = WordDisplay.BuildProgressMarkup("ace", 3, "00FF00", "FFFFFF");
            Assert.AreEqual("<color=#00FF00>ace</color><color=#FFFFFF></color>", fullMarkup);

            string overClamped = WordDisplay.BuildProgressMarkup("ace", 10, "00FF00", "FFFFFF");
            Assert.AreEqual("<color=#00FF00>ace</color><color=#FFFFFF></color>", overClamped);
        }
    }
}
