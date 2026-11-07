using NUnit.Framework;
using UnityEngine;
using TypeStrike.Player;

namespace TypeStrike.Tests
{
    public class PlayerShipTests
    {
        [Test]
        public void CalculateAngleToTarget_TargetDirectlyAbove_ReturnsZeroDegrees()
        {
            Vector2 playerPos = new Vector2(0f, -4f);
            Vector2 targetPos = new Vector2(0f, 2f);

            float angle = PlayerShip.CalculateAngleToTarget(playerPos, targetPos);

            Assert.AreEqual(0f, angle, 0.01f, "Target straight above player must produce 0 degrees (upward facing).");
        }

        [Test]
        public void CalculateAngleToTarget_TargetDirectlyRight_ReturnsMinusNinetyDegrees()
        {
            Vector2 playerPos = new Vector2(0f, 0f);
            Vector2 targetPos = new Vector2(5f, 0f);

            float angle = PlayerShip.CalculateAngleToTarget(playerPos, targetPos);

            Assert.AreEqual(-90f, angle, 0.01f, "Target to the right must produce -90 degrees.");
        }

        [Test]
        public void CalculateAngleToTarget_TargetDirectlyLeft_ReturnsPlusNinetyDegrees()
        {
            Vector2 playerPos = new Vector2(0f, 0f);
            Vector2 targetPos = new Vector2(-5f, 0f);

            float angle = PlayerShip.CalculateAngleToTarget(playerPos, targetPos);

            Assert.AreEqual(90f, angle, 0.01f, "Target to the left must produce 90 degrees.");
        }

        [Test]
        public void CalculateAngleToTarget_TargetUpRightDiagonal_ReturnsMinusFortyFiveDegrees()
        {
            Vector2 playerPos = new Vector2(0f, 0f);
            Vector2 targetPos = new Vector2(3f, 3f);

            float angle = PlayerShip.CalculateAngleToTarget(playerPos, targetPos);

            Assert.AreEqual(-45f, angle, 0.01f, "Target at 45 deg right diagonal must produce -45 degrees.");
        }

        [Test]
        public void CalculateAngleToTarget_TargetUpLeftDiagonal_ReturnsPlusFortyFiveDegrees()
        {
            Vector2 playerPos = new Vector2(0f, 0f);
            Vector2 targetPos = new Vector2(-3f, 3f);

            float angle = PlayerShip.CalculateAngleToTarget(playerPos, targetPos);

            Assert.AreEqual(45f, angle, 0.01f, "Target at 45 deg left diagonal must produce +45 degrees.");
        }

        [Test]
        public void CalculateAngleToTarget_IdenticalPositions_ReturnsZeroFallback()
        {
            Vector2 playerPos = new Vector2(2f, 2f);
            Vector2 targetPos = new Vector2(2f, 2f);

            float angle = PlayerShip.CalculateAngleToTarget(playerPos, targetPos);

            Assert.AreEqual(0f, angle, 0.01f, "Identical position must fall back safely to 0 degrees.");
        }

        [TestCase(270f, -90f)]
        [TestCase(-270f, 90f)]
        [TestCase(180f, 180f)]
        [TestCase(-180f, 180f)]
        [TestCase(0f, 0f)]
        public void NormalizeAngle_BringsAngleIntoExpectedRange(float input, float expected)
        {
            float normalized = PlayerShip.NormalizeAngle(input);
            Assert.AreEqual(expected, normalized, 0.01f);
        }
    }
}

